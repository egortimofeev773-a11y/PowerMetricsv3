using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;

namespace PowerMetricsv3.Views
{
    public partial class MessengerPage : Page
    {
        private string _currentLogin = "";
        private string? _selectedPartner;
        private readonly DispatcherTimer _refreshTimer;
        private readonly CultureInfo _ruCulture = new("ru-RU");

        private static readonly Brush OutgoingBg = CreateOutgoingGradient();
        private static readonly Brush IncomingBg = new SolidColorBrush(Color.FromArgb(0xFF, 0x25, 0x22, 0x38));
        private static readonly Brush GrayText = new SolidColorBrush(Color.FromArgb(0xFF, 0x9C, 0xA3, 0xAF));
        private static readonly Brush DimText = new SolidColorBrush(Color.FromArgb(0xFF, 0x8B, 0x8F, 0xA6));
        private static readonly Brush AccentBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x59, 0x0D, 0xF2));
        private static readonly Brush HoverBg = new SolidColorBrush(Color.FromArgb(0x1A, 0x59, 0x0D, 0xF2));
        private static readonly Brush SelectedBg = new SolidColorBrush(Color.FromArgb(0x30, 0x59, 0x0D, 0xF2));
        private static readonly Brush SeparatorBrush = new SolidColorBrush(Color.FromArgb(0xFF, 0x35, 0x2F, 0x48));
        private static readonly Brush FileBg = new SolidColorBrush(Color.FromArgb(0xFF, 0x2A, 0x26, 0x40));

        private static readonly string[] Emojis = new[]
        {
            "😀","😁","😂","🤣","😊","😍","🥰","😘","😎","🤩",
            "😏","😒","😔","😢","😭","😤","🤬","😱","🥳","🤔",
            "🤗","🤫","🤭","😴","🥱","😷","🤒","👍","👎","👏",
            "🙌","🤝","✌️","🤞","💪","❤️","🔥","⭐","🎉","🎊",
            "💯","✅","❌","⚡","🚀","💡","📎","📁","📊","📈",
            "🏠","💼","🎯","🔒","🔑","⏰","📌","✏️","🗂️","💬"
        };

        private static Brush CreateOutgoingGradient()
        {
            var brush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xFF, 0x59, 0x0D, 0xF2), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xFF, 0x7C, 0x3A, 0xED), 0.5));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xFF, 0x93, 0x53, 0xFF), 1));
            brush.Freeze();
            return brush;
        }

        private static readonly string FilesDir = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "MessengerFiles");

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tiff", ".tif"
        };

        private static bool IsImageFile(string filePath)
        {
            var ext = Path.GetExtension(filePath);
            return !string.IsNullOrEmpty(ext) && ImageExtensions.Contains(ext);
        }

        public MessengerPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;

            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _refreshTimer.Tick += (_, _) => RefreshAll();
            Unloaded += (_, _) => _refreshTimer.Stop();

            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape && ImageLightbox.Visibility == Visibility.Visible)
                {
                    CloseImageLightbox();
                    e.Handled = true;
                }
            };
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var mainWindow = Window.GetWindow(this) as MainWindow;
            _currentLogin = mainWindow?.CurrentLogin ?? "";
            if (string.IsNullOrEmpty(_currentLogin)) return;

            if (!Directory.Exists(FilesDir))
                Directory.CreateDirectory(FilesDir);

            PopulateEmojiPanel();
            RefreshConversations();
            _refreshTimer.Start();
        }

        private void PopulateEmojiPanel()
        {
            EmojiPanel.Children.Clear();
            foreach (var emoji in Emojis)
            {
                var btn = new Button
                {
                    Content = new TextBlock { Text = emoji, FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center },
                    Width = 38,
                    Height = 38,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Padding = new Thickness(0),
                    Margin = new Thickness(1)
                };
                btn.Click += (_, _) =>
                {
                    int caretIndex = MessageInput.CaretIndex;
                    MessageInput.Text = MessageInput.Text.Insert(caretIndex, emoji);
                    MessageInput.CaretIndex = caretIndex + emoji.Length;
                    EmojiPopup.IsOpen = false;
                    MessageInput.Focus();
                };
                EmojiPanel.Children.Add(btn);
            }
        }

        // ── Conversations ────────────────────────────────

        private void RefreshAll()
        {
            RefreshConversations();
            if (_selectedPartner != null)
            {
                LoadMessages(_selectedPartner, scrollToBottom: false);
                UpdateOnlineStatus(_selectedPartner);
            }
        }

        private string _searchFilter = "";

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchFilter = SearchBox.Text.Trim().ToLowerInvariant();
            RefreshConversations();
        }

        private void RefreshConversations()
        {
            if (string.IsNullOrEmpty(_currentLogin)) return;

            var conversations = Database.GetConversations(_currentLogin);
            ConversationsPanel.Children.Clear();

            if (!string.IsNullOrEmpty(_searchFilter))
            {
                conversations = conversations
                    .Where(c => c.FullName.ToLowerInvariant().Contains(_searchFilter)
                             || c.Login.ToLowerInvariant().Contains(_searchFilter))
                    .ToList();
            }

            foreach (var conv in conversations)
            {
                var card = CreateConversationCard(conv.Login, conv.FullName, conv.LastMessage,
                    conv.LastTime, conv.Unread);
                ConversationsPanel.Children.Add(card);
            }
        }

        private Border CreateConversationCard(string login, string fullName,
            string lastMessage, DateTime lastTime, int unread)
        {
            bool isSelected = login == _selectedPartner;

            var card = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(4, 2, 4, 2),
                Background = isSelected ? SelectedBg : Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            card.MouseLeftButtonUp += (_, _) => SelectConversation(login);
            card.MouseEnter += (_, _) => { if (login != _selectedPartner) card.Background = HoverBg; };
            card.MouseLeave += (_, _) => { if (login != _selectedPartner) card.Background = Brushes.Transparent; };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Avatar with image support
            var avatarBorder = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x35, 0x2F, 0x48)),
                VerticalAlignment = VerticalAlignment.Center,
                ClipToBounds = true
            };

            var avatarGrid = new Grid();
            var avatarText = new TextBlock
            {
                Text = fullName.Length > 0 ? fullName[..1].ToUpper() : "?",
                Foreground = AccentBrush,
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            avatarGrid.Children.Add(avatarText);

            // Try to load avatar image
            var avatarPath = Database.GetUserAvatar(login);
            if (avatarPath != null && File.Exists(avatarPath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(avatarPath, UriKind.Absolute);
                    bitmap.DecodePixelWidth = 84;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    var avatarEllipse = new System.Windows.Shapes.Ellipse
                    {
                        Width = 40,
                        Height = 40,
                        Fill = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill }
                    };
                    avatarGrid.Children.Add(avatarEllipse);
                }
                catch { }
            }

            avatarBorder.Child = avatarGrid;
            Grid.SetColumn(avatarBorder, 0);
            grid.Children.Add(avatarBorder);

            // Text block
            var textPanel = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            textPanel.Children.Add(new TextBlock
            {
                Text = fullName,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            string preview = lastMessage.Length > 40 ? lastMessage[..40] + "…" : lastMessage;
            textPanel.Children.Add(new TextBlock
            {
                Text = preview,
                Foreground = unread > 0 ? Brushes.White : DimText,
                FontSize = 12,
                FontWeight = unread > 0 ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(textPanel, 1);
            grid.Children.Add(textPanel);

            // Right: time + unread badge
            var rightPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            string timeStr = lastTime.Date == DateTime.Today ? lastTime.ToString("HH:mm")
                           : lastTime.Year == DateTime.Now.Year ? lastTime.ToString("dd MMM", _ruCulture)
                           : lastTime.ToString("dd.MM.yy");
            rightPanel.Children.Add(new TextBlock
            {
                Text = timeStr,
                Foreground = DimText,
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Right
            });

            if (unread > 0)
            {
                var badge = new Border
                {
                    Background = AccentBrush,
                    CornerRadius = new CornerRadius(9),
                    MinWidth = 18,
                    Height = 18,
                    Padding = new Thickness(5, 0, 5, 0),
                    Margin = new Thickness(0, 4, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                badge.Child = new TextBlock
                {
                    Text = unread.ToString(),
                    Foreground = Brushes.White,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                rightPanel.Children.Add(badge);
            }

            Grid.SetColumn(rightPanel, 2);
            grid.Children.Add(rightPanel);

            card.Child = grid;
            return card;
        }

        private void SelectConversation(string partnerLogin)
        {
            _selectedPartner = partnerLogin;

            EmptyChatPanel.Visibility = Visibility.Collapsed;
            ActiveChatPanel.Visibility = Visibility.Visible;
            ContactInfoPanel.Visibility = Visibility.Visible;

            // Mark as read
            Database.MarkMessagesAsRead(partnerLogin, _currentLogin);

            // Header
            var info = Database.GetUserInfo(partnerLogin);
            string name = info?.FullName ?? partnerLogin;
            ChatHeaderName.Text = name;
            ChatHeaderAvatar.Text = name.Length > 0 ? name[..1].ToUpper() : "?";

            // Load header avatar
            LoadAvatarImage(partnerLogin, ChatHeaderAvatarBrush, ChatHeaderAvatarImage, ChatHeaderAvatar);

            // Contact info panel
            ContactAvatar.Text = name.Length > 0 ? name[..1].ToUpper() : "?";
            ContactName.Text = name;
            ContactRole.Text = info?.Role switch
            {
                "Administrator" => "АДМИНИСТРАТОР",
                "Analyst" => "АНАЛИТИК",
                "Manager" => "МЕНЕДЖЕР",
                _ => info?.Position?.ToUpper() ?? ""
            };

            // Load contact avatar
            LoadAvatarImage(partnerLogin, ContactAvatarBrush, ContactAvatarImage, ContactAvatar);

            // Update online status
            UpdateOnlineStatus(partnerLogin);

            LoadMessages(partnerLogin, scrollToBottom: true);
            UpdateContactStats(partnerLogin);
            RefreshConversations();

            MessageInput.Focus();
        }

        private void LoadAvatarImage(string login, ImageBrush brush,
            System.Windows.Shapes.Ellipse ellipse, TextBlock fallbackText)
        {
            var avatarPath = Database.GetUserAvatar(login);
            if (avatarPath != null && File.Exists(avatarPath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(avatarPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();

                    brush.ImageSource = bitmap;
                    ellipse.Visibility = Visibility.Visible;
                    fallbackText.Visibility = Visibility.Collapsed;
                    return;
                }
                catch { }
            }
            ellipse.Visibility = Visibility.Collapsed;
            fallbackText.Visibility = Visibility.Visible;
        }

        private void UpdateOnlineStatus(string partnerLogin)
        {
            var lastSeen = Database.GetLastSeen(partnerLogin);
            bool isOnline = lastSeen.HasValue && (DateTime.Now - lastSeen.Value).TotalMinutes < 2;

            if (isOnline)
            {
                ChatStatusDot.Fill = new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81));
                ChatStatusText.Text = "В сети";
                ChatStatusText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81));

                ContactStatusDot.Fill = new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81));
                ContactStatusText.Text = "В сети";
                ContactStatusText.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81));
            }
            else
            {
                string statusText;
                if (lastSeen.HasValue)
                {
                    var diff = DateTime.Now - lastSeen.Value;
                    if (diff.TotalMinutes < 60)
                        statusText = $"был(а) {(int)diff.TotalMinutes} мин. назад";
                    else if (lastSeen.Value.Date == DateTime.Today)
                        statusText = $"был(а) в {lastSeen.Value:HH:mm}";
                    else if (lastSeen.Value.Date == DateTime.Today.AddDays(-1))
                        statusText = $"был(а) вчера в {lastSeen.Value:HH:mm}";
                    else
                        statusText = $"был(а) {lastSeen.Value.ToString("dd.MM.yy")} в {lastSeen.Value:HH:mm}";
                }
                else
                {
                    statusText = "не в сети";
                }

                var offlineColor = new SolidColorBrush(Color.FromArgb(0xFF, 0x8B, 0x8F, 0xA6));
                ChatStatusDot.Fill = offlineColor;
                ChatStatusText.Text = statusText;
                ChatStatusText.Foreground = offlineColor;

                ContactStatusDot.Fill = offlineColor;
                ContactStatusText.Text = statusText;
                ContactStatusText.Foreground = offlineColor;
            }
        }

        private void UpdateContactStats(string partnerLogin)
        {
            var messages = Database.GetMessages(_currentLogin, partnerLogin);
            ContactMessageCount.Text = messages.Count.ToString();
            if (messages.Count > 0)
                ContactFirstMessage.Text = messages[0].Timestamp.ToString("dd MMMM yyyy", _ruCulture);
            else
                ContactFirstMessage.Text = "—";
        }

        // ── Messages ─────────────────────────────────────

        private int _lastMessageId;

        private void LoadMessages(string partnerLogin, bool scrollToBottom)
        {
            var messages = Database.GetMessages(_currentLogin, partnerLogin);

            if (messages.Count > 0 && messages[^1].Id == _lastMessageId && !scrollToBottom)
                return;

            _lastMessageId = messages.Count > 0 ? messages[^1].Id : 0;

            MessagesPanel.Children.Clear();

            DateTime? lastDate = null;
            foreach (var msg in messages)
            {
                // Date separator
                if (lastDate == null || msg.Timestamp.Date != lastDate.Value.Date)
                {
                    MessagesPanel.Children.Add(CreateDateSeparator(msg.Timestamp));
                    lastDate = msg.Timestamp.Date;
                }

                bool isOwn = msg.FromLogin == _currentLogin;

                if (!string.IsNullOrEmpty(msg.FilePath) && File.Exists(msg.FilePath))
                {
                    if (IsImageFile(msg.FilePath))
                        MessagesPanel.Children.Add(CreateImageBubble(msg.Id, msg.FilePath, msg.Text, msg.Timestamp, isOwn, msg.IsRead));
                    else
                        MessagesPanel.Children.Add(CreateFileBubble(msg.Id, msg.FilePath, msg.Text, msg.Timestamp, isOwn, msg.IsRead));
                }
                else
                    MessagesPanel.Children.Add(CreateMessageBubble(msg.Id, msg.Text, msg.Timestamp, isOwn, msg.IsRead));
            }

            if (scrollToBottom)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    MessagesScroll.ScrollToEnd();
                });
            }
        }

        private static UIElement CreateDateSeparator(DateTime date)
        {
            string text = date.Date == DateTime.Today ? "СЕГОДНЯ"
                        : date.Date == DateTime.Today.AddDays(-1) ? "ВЧЕРА"
                        : date.ToString("dd MMMM yyyy", new CultureInfo("ru-RU")).ToUpper();

            var badge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x60, 0x25, 0x22, 0x38)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 4, 14, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 8)
            };
            badge.Child = new TextBlock
            {
                Text = text,
                Foreground = GrayText,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold
            };
            return badge;
        }

        private UIElement CreateMessageBubble(int messageId, string text, DateTime time, bool isOwn, bool isRead)
        {
            var bubble = new Border
            {
                Background = isOwn ? OutgoingBg : IncomingBg,
                CornerRadius = isOwn
                    ? new CornerRadius(14, 14, 4, 14)
                    : new CornerRadius(14, 14, 14, 4),
                Padding = new Thickness(14, 10, 14, 10),
                MaxWidth = 420,
                Margin = new Thickness(8, 3, 8, 3),
                HorizontalAlignment = isOwn ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            if (!isOwn)
            {
                bubble.BorderBrush = SeparatorBrush;
                bubble.BorderThickness = new Thickness(1);
            }

            bubble.ContextMenu = CreateBubbleContextMenu(messageId, text, isOwn, hasFile: false);

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = Brushes.White,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            });

            // Time + read status
            var timePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 4, 0, 0)
            };
            timePanel.Children.Add(new TextBlock
            {
                Text = time.ToString("HH:mm"),
                Foreground = isOwn
                    ? new SolidColorBrush(Color.FromArgb(0xBB, 0xFF, 0xFF, 0xFF))
                    : DimText,
                FontSize = 10
            });

            if (isOwn)
            {
                timePanel.Children.Add(new PackIcon
                {
                    Kind = isRead ? PackIconKind.CheckAll : PackIconKind.Check,
                    Width = 14,
                    Height = 14,
                    Foreground = isRead
                        ? new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81))
                        : new SolidColorBrush(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF)),
                    Margin = new Thickness(4, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            stack.Children.Add(timePanel);
            bubble.Child = stack;
            return bubble;
        }

        private UIElement CreateImageBubble(int messageId, string filePath, string text, DateTime time, bool isOwn, bool isRead)
        {
            var bubble = new Border
            {
                CornerRadius = isOwn
                    ? new CornerRadius(14, 14, 4, 14)
                    : new CornerRadius(14, 14, 14, 4),
                Padding = new Thickness(4),
                MaxWidth = 340,
                Margin = new Thickness(8, 3, 8, 3),
                HorizontalAlignment = isOwn ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Background = isOwn ? OutgoingBg : IncomingBg
            };

            if (!isOwn)
            {
                bubble.BorderBrush = SeparatorBrush;
                bubble.BorderThickness = new Thickness(1);
            }

            bubble.ContextMenu = CreateBubbleContextMenu(messageId, text, isOwn, hasFile: true);

            var stack = new StackPanel();

            // Load image
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
                bitmap.DecodePixelWidth = 640;
                bitmap.EndInit();
                bitmap.Freeze();

                var imageContainer = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    ClipToBounds = true,
                    Cursor = Cursors.Hand,
                    MaxHeight = 300
                };

                var image = new Image
                {
                    Source = bitmap,
                    Stretch = Stretch.Uniform,
                    MaxWidth = 330,
                    MaxHeight = 300
                };

                imageContainer.Child = image;
                imageContainer.MouseLeftButtonUp += (_, _) => ShowImageLightbox(filePath);

                // Hover effect
                imageContainer.MouseEnter += (_, _) => imageContainer.Opacity = 0.85;
                imageContainer.MouseLeave += (_, _) => imageContainer.Opacity = 1.0;

                stack.Children.Add(imageContainer);
            }
            catch
            {
                // Fallback: show as regular file if image can't be loaded
                stack.Children.Add(new TextBlock
                {
                    Text = $"\ud83d\uddbc\ufe0f {Path.GetFileName(filePath)}",
                    Foreground = Brushes.White,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            // Optional caption text
            if (!string.IsNullOrEmpty(text) && !text.StartsWith("\ud83d\udcce"))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = text,
                    Foreground = Brushes.White,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(8, 6, 8, 0)
                });
            }

            // Time + read status
            var timePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(4, 4, 6, 2)
            };
            timePanel.Children.Add(new TextBlock
            {
                Text = time.ToString("HH:mm"),
                Foreground = isOwn
                    ? new SolidColorBrush(Color.FromArgb(0xBB, 0xFF, 0xFF, 0xFF))
                    : DimText,
                FontSize = 10
            });

            if (isOwn)
            {
                timePanel.Children.Add(new PackIcon
                {
                    Kind = isRead ? PackIconKind.CheckAll : PackIconKind.Check,
                    Width = 14,
                    Height = 14,
                    Foreground = isRead
                        ? new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81))
                        : new SolidColorBrush(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF)),
                    Margin = new Thickness(4, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            stack.Children.Add(timePanel);
            bubble.Child = stack;
            return bubble;
        }

        private UIElement CreateFileBubble(int messageId, string filePath, string text, DateTime time, bool isOwn, bool isRead)
        {
            var bubble = new Border
            {
                Background = isOwn ? OutgoingBg : IncomingBg,
                CornerRadius = isOwn
                    ? new CornerRadius(14, 14, 4, 14)
                    : new CornerRadius(14, 14, 14, 4),
                Padding = new Thickness(14, 10, 14, 10),
                MaxWidth = 420,
                Margin = new Thickness(8, 3, 8, 3),
                HorizontalAlignment = isOwn ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            if (!isOwn)
            {
                bubble.BorderBrush = SeparatorBrush;
                bubble.BorderThickness = new Thickness(1);
            }

            bubble.ContextMenu = CreateBubbleContextMenu(messageId, text, isOwn, hasFile: true);

            var stack = new StackPanel();

            // File card
            var fileCard = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x30, 0x00, 0x00, 0x00)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 0, 4)
            };
            fileCard.MouseLeftButtonUp += (_, _) =>
            {
                try
                {
                    if (File.Exists(filePath))
                        Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                }
                catch { }
            };

            var fileGrid = new Grid();
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition());
            fileGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var fileIcon = new PackIcon
            {
                Kind = PackIconKind.FileDocumentOutline,
                Width = 24,
                Height = 24,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            Grid.SetColumn(fileIcon, 0);
            fileGrid.Children.Add(fileIcon);

            var fileName = Path.GetFileName(filePath);
            var extension = Path.GetExtension(filePath).ToUpperInvariant().TrimStart('.');
            var fileInfo = new FileInfo(filePath);
            string sizeStr = fileInfo.Exists
                ? (fileInfo.Length < 1024 ? $"{fileInfo.Length} Б"
                : fileInfo.Length < 1024 * 1024 ? $"{fileInfo.Length / 1024.0:F1} КБ"
                : $"{fileInfo.Length / (1024.0 * 1024.0):F1} МБ")
                : "";

            var nameStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            nameStack.Children.Add(new TextBlock
            {
                Text = fileName,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 240
            });
            nameStack.Children.Add(new TextBlock
            {
                Text = $"{extension} · {sizeStr}",
                Foreground = new SolidColorBrush(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF)),
                FontSize = 10,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(nameStack, 1);
            fileGrid.Children.Add(nameStack);

            var downloadIcon = new PackIcon
            {
                Kind = PackIconKind.Download,
                Width = 18,
                Height = 18,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(downloadIcon, 2);
            fileGrid.Children.Add(downloadIcon);

            fileCard.Child = fileGrid;
            stack.Children.Add(fileCard);

            // Optional text message
            if (!string.IsNullOrEmpty(text) && !text.StartsWith("📎"))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = text,
                    Foreground = Brushes.White,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }

            // Time + read status
            var timePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 4, 0, 0)
            };
            timePanel.Children.Add(new TextBlock
            {
                Text = time.ToString("HH:mm"),
                Foreground = isOwn
                    ? new SolidColorBrush(Color.FromArgb(0xBB, 0xFF, 0xFF, 0xFF))
                    : DimText,
                FontSize = 10
            });

            if (isOwn)
            {
                timePanel.Children.Add(new PackIcon
                {
                    Kind = isRead ? PackIconKind.CheckAll : PackIconKind.Check,
                    Width = 14,
                    Height = 14,
                    Foreground = isRead
                        ? new SolidColorBrush(Color.FromArgb(0xFF, 0x10, 0xB9, 0x81))
                        : new SolidColorBrush(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF)),
                    Margin = new Thickness(4, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            stack.Children.Add(timePanel);
            bubble.Child = stack;
            return bubble;
        }

        // ── Context Menu ─────────────────────────────────

        private ContextMenu CreateBubbleContextMenu(int messageId, string text, bool isOwn, bool hasFile)
        {
            var menu = new ContextMenu
            {
                Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x1E, 0x1B, 0x2E)),
                BorderBrush = SeparatorBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4),
                HasDropShadow = true
            };

            // Copy
            var copyItem = new MenuItem
            {
                Header = "📋  Копировать",
                Foreground = Brushes.White,
                FontSize = 13
            };
            copyItem.Click += (_, _) =>
            {
                try { Clipboard.SetText(text); } catch { }
            };
            menu.Items.Add(copyItem);

            if (isOwn)
            {
                // Edit (only for text messages)
                if (!hasFile)
                {
                    var editItem = new MenuItem
                    {
                        Header = "✏️  Редактировать",
                        Foreground = Brushes.White,
                        FontSize = 13
                    };
                    editItem.Click += (_, _) => EditMessage(messageId, text);
                    menu.Items.Add(editItem);
                }

                menu.Items.Add(new Separator
                {
                    Background = SeparatorBrush,
                    Margin = new Thickness(4, 2, 4, 2)
                });

                // Delete
                var deleteItem = new MenuItem
                {
                    Header = "🗑  Удалить",
                    Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xEF, 0x44, 0x44)),
                    FontSize = 13
                };
                deleteItem.Click += (_, _) => DeleteMessage(messageId);
                menu.Items.Add(deleteItem);
            }

            return menu;
        }

        private void EditMessage(int messageId, string currentText)
        {
            var dialog = new Window
            {
                Title = "Редактирование сообщения",
                Width = 400,
                Height = 220,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize
            };

            var outerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x18, 0x15, 0x28)),
                CornerRadius = new CornerRadius(16),
                BorderBrush = SeparatorBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(24)
            };

            var stack = new StackPanel();

            stack.Children.Add(new TextBlock
            {
                Text = "Редактировать сообщение",
                Foreground = Brushes.White,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 16)
            });

            var inputBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x25, 0x22, 0x38)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8, 12, 8)
            };

            var editBox = new TextBox
            {
                Text = currentText,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = false,
                MaxHeight = 60,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            inputBorder.Child = editBox;
            stack.Children.Add(inputBorder);

            var buttonsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0)
            };

            var cancelBtn = new Button
            {
                Content = "Отмена",
                Width = 90,
                Height = 36,
                FontSize = 13,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x35, 0x2F, 0x48)),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            cancelBtn.Click += (_, _) => dialog.DialogResult = false;
            buttonsPanel.Children.Add(cancelBtn);

            var saveBtn = new Button
            {
                Content = "Сохранить",
                Width = 100,
                Height = 36,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Background = AccentBrush,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            saveBtn.Click += (_, _) => dialog.DialogResult = true;
            buttonsPanel.Children.Add(saveBtn);

            stack.Children.Add(buttonsPanel);
            outerBorder.Child = stack;
            dialog.Content = outerBorder;

            editBox.SelectAll();
            editBox.Focus();

            if (dialog.ShowDialog() == true)
            {
                var newText = editBox.Text.Trim();
                if (!string.IsNullOrEmpty(newText) && newText != currentText)
                {
                    Database.UpdateMessageText(messageId, newText);
                    _lastMessageId = 0;
                    if (_selectedPartner != null)
                    {
                        LoadMessages(_selectedPartner, scrollToBottom: false);
                        RefreshConversations();
                    }
                }
            }
        }

        private void DeleteMessage(int messageId)
        {
            var result = MessageBox.Show(
                "Удалить это сообщение?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Database.DeleteMessage(messageId);
                _lastMessageId = 0;
                if (_selectedPartner != null)
                {
                    LoadMessages(_selectedPartner, scrollToBottom: false);
                    UpdateContactStats(_selectedPartner);
                    RefreshConversations();
                }
            }
        }

        // ── Avatar Click ─────────────────────────────────

        private void AvatarBorder_Click(object sender, MouseButtonEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedPartner)) return;

            var avatarPath = Database.GetUserAvatar(_selectedPartner);
            if (avatarPath != null && File.Exists(avatarPath))
                ShowImageLightbox(avatarPath);
        }

        // ── Image Lightbox ──────────────────────────────

        private string? _lightboxFilePath;

        private void ShowImageLightbox(string filePath)
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();

                LightboxImage.Source = bitmap;
                LightboxFileName.Text = Path.GetFileName(filePath);
                _lightboxFilePath = filePath;
                ImageLightbox.Visibility = Visibility.Visible;
            }
            catch { }
        }

        private void CloseImageLightbox()
        {
            ImageLightbox.Visibility = Visibility.Collapsed;
            LightboxImage.Source = null;
            _lightboxFilePath = null;
        }

        private void LightboxBackdrop_Click(object sender, MouseButtonEventArgs e)
        {
            CloseImageLightbox();
        }

        private void LightboxClose_Click(object sender, RoutedEventArgs e)
        {
            CloseImageLightbox();
        }

        private void LightboxOpenExternal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_lightboxFilePath != null && File.Exists(_lightboxFilePath))
                    Process.Start(new ProcessStartInfo(_lightboxFilePath) { UseShellExecute = true });
            }
            catch { }
        }

        // ── Send Message ─────────────────────────────────

        private void SendMessage_Click(object sender, RoutedEventArgs e) => SendCurrentMessage();

        private void MessageInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
            {
                e.Handled = true;
                SendCurrentMessage();
            }
        }

        private void SendCurrentMessage()
        {
            if (string.IsNullOrEmpty(_selectedPartner) || string.IsNullOrEmpty(_currentLogin))
                return;

            string text = MessageInput.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            Database.SendMessage(_currentLogin, _selectedPartner, text);
            MessageInput.Text = "";

            LoadMessages(_selectedPartner, scrollToBottom: true);
            UpdateContactStats(_selectedPartner);
            RefreshConversations();
        }

        // ── File Attachment ──────────────────────────────

        private void AttachFile_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedPartner) || string.IsNullOrEmpty(_currentLogin))
                return;

            var openDialog = new OpenFileDialog
            {
                Title = "Прикрепить файл",
                Filter = "Все файлы (*.*)|*.*|Документы (*.pdf;*.docx;*.xlsx)|*.pdf;*.docx;*.xlsx|Изображения (*.png;*.jpg;*.jpeg;*.gif)|*.png;*.jpg;*.jpeg;*.gif",
                Multiselect = false
            };

            if (openDialog.ShowDialog() != true)
                return;

            var sourceFile = openDialog.FileName;
            var fileName = Path.GetFileName(sourceFile);
            var destFile = Path.Combine(FilesDir, $"{DateTime.Now:yyyyMMdd_HHmmss}_{fileName}");

            try
            {
                File.Copy(sourceFile, destFile, overwrite: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка копирования файла: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string text = $"📎 {fileName}";
            Database.SendMessage(_currentLogin, _selectedPartner, text, destFile);

            LoadMessages(_selectedPartner, scrollToBottom: true);
            UpdateContactStats(_selectedPartner);
            RefreshConversations();
        }

        // ── Emoji ────────────────────────────────────────

        private void EmojiButton_Click(object sender, RoutedEventArgs e)
        {
            EmojiPopup.PlacementTarget = EmojiButton;
            EmojiPopup.IsOpen = !EmojiPopup.IsOpen;
        }

        // ── New Message (pick user) ──────────────────────

        private void NewMessage_Click(object sender, RoutedEventArgs e)
        {
            var allUsers = Database.GetAllUsers()
                .Where(u => u.Login != _currentLogin && u.IsActive)
                .ToList();

            if (allUsers.Count == 0)
            {
                MessageBox.Show("Нет доступных пользователей.", "Сообщение");
                return;
            }

            // Show a simple user picker dialog
            var picker = new Window
            {
                Title = "Выбор собеседника",
                Width = 340,
                Height = 420,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize
            };

            var outerBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xF0, 0x18, 0x15, 0x28)),
                CornerRadius = new CornerRadius(16),
                BorderBrush = SeparatorBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0)
            };

            var mainStack = new StackPanel { Margin = new Thickness(20, 18, 20, 18) };

            // Header with close button
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition());
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.Children.Add(new TextBlock
            {
                Text = "Новое сообщение",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            var closeBtn = new Button
            {
                Content = new PackIcon { Kind = PackIconKind.Close, Width = 18, Height = 18, Foreground = GrayText },
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Padding = new Thickness(4)
            };
            closeBtn.Click += (_, _) => picker.Close();
            Grid.SetColumn(closeBtn, 1);
            headerGrid.Children.Add(closeBtn);
            mainStack.Children.Add(headerGrid);

            mainStack.Children.Add(new TextBlock
            {
                Text = "Выберите сотрудника для начала диалога",
                Foreground = DimText,
                FontSize = 12,
                Margin = new Thickness(0, 6, 0, 14)
            });

            var scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 300
            };
            var listPanel = new StackPanel();

            foreach (var user in allUsers)
            {
                var row = new Border
                {
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 2, 0, 2),
                    Cursor = Cursors.Hand,
                    Background = Brushes.Transparent
                };
                row.MouseEnter += (_, _) => row.Background = HoverBg;
                row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;

                var login = user.Login;
                row.MouseLeftButtonUp += (_, _) =>
                {
                    picker.Close();
                    SelectConversation(login);
                };

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition());

                var avBorder = new Border
                {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(18),
                    Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x35, 0x2F, 0x48)),
                    VerticalAlignment = VerticalAlignment.Center,
                    ClipToBounds = true
                };

                var avGrid = new Grid();
                var avText = new TextBlock
                {
                    Text = user.FullName.Length > 0 ? user.FullName[..1].ToUpper() : "?",
                    Foreground = AccentBrush,
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                avGrid.Children.Add(avText);

                var avPath = Database.GetUserAvatar(user.Login);
                if (avPath != null && File.Exists(avPath))
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(avPath, UriKind.Absolute);
                        bmp.DecodePixelWidth = 72;
                        bmp.EndInit();
                        bmp.Freeze();

                        avGrid.Children.Add(new System.Windows.Shapes.Ellipse
                        {
                            Width = 34,
                            Height = 34,
                            Fill = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill }
                        });
                    }
                    catch { }
                }

                avBorder.Child = avGrid;
                Grid.SetColumn(avBorder, 0);
                rowGrid.Children.Add(avBorder);

                var tp = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                tp.Children.Add(new TextBlock
                {
                    Text = user.FullName,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13
                });
                string roleLabel = user.Role switch
                {
                    "Administrator" => "Администратор",
                    "Analyst" => "Аналитик",
                    "Manager" => "Менеджер",
                    _ => user.Position
                };
                tp.Children.Add(new TextBlock
                {
                    Text = roleLabel,
                    Foreground = DimText,
                    FontSize = 11,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                Grid.SetColumn(tp, 1);
                rowGrid.Children.Add(tp);

                row.Child = rowGrid;
                listPanel.Children.Add(row);
            }

            scrollViewer.Content = listPanel;
            mainStack.Children.Add(scrollViewer);
            outerBorder.Child = mainStack;
            picker.Content = outerBorder;
            picker.ShowDialog();
        }
    }
}
