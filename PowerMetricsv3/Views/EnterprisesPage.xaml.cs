using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;

namespace PowerMetricsv3.Views
{
    public partial class EnterprisesPage : Page
    {
        public EnterprisesPage()
        {
            InitializeComponent();
            Loaded += EnterprisesPage_Loaded;
        }

        private void EnterprisesPage_Loaded(object sender, RoutedEventArgs e)
        {
            RenderCompanyCards();
        }

        private void RenderCompanyCards()
        {
            CompanyCardsPanel.Children.Clear();

            var companies = GetEnterpriseData();

            foreach (var c in companies)
            {
                var card = BuildCompanyCard(c);
                CompanyCardsPanel.Children.Add(card);
            }
        }

        private Border BuildCompanyCard(EnterpriseInfo info)
        {
            // ── Outer card ──
            var card = new Border
            {
                Style = (Style)FindResource("GlassPanelStyle"),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 20),
                ClipToBounds = true
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // ── ROW 0: Hero header ──
            var heroBorder = new Border
            {
                Padding = new Thickness(28, 22, 28, 18),
                CornerRadius = new CornerRadius(16, 16, 0, 0)
            };
            heroBorder.Background = new LinearGradientBrush(
                Color.FromArgb(0x30, info.AccentColor.R, info.AccentColor.G, info.AccentColor.B),
                Color.FromArgb(0x08, info.AccentColor.R, info.AccentColor.G, info.AccentColor.B),
                new Point(0, 0), new Point(1, 1));

            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Logo circle
            var logoGrid = new Grid { Width = 62, Height = 62 };
            var logoEllipse = new Ellipse
            {
                Fill = new SolidColorBrush(Color.FromArgb(0x30, info.AccentColor.R, info.AccentColor.G, info.AccentColor.B)),
                Stroke = new SolidColorBrush(Color.FromArgb(0x50, info.AccentColor.R, info.AccentColor.G, info.AccentColor.B)),
                StrokeThickness = 1.5
            };
            var logoIcon = new PackIcon
            {
                Kind = info.IconKind,
                Width = 30, Height = 30,
                Foreground = new SolidColorBrush(info.AccentColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            logoGrid.Children.Add(logoEllipse);
            logoGrid.Children.Add(logoIcon);
            Grid.SetColumn(logoGrid, 0);

            // Company name + type
            var nameStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameTb = new TextBlock
            {
                Text = info.Name,
                FontSize = 22, FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            var typeTb = new TextBlock
            {
                Text = info.Industry,
                FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x9C, 0xBA)),
                Margin = new Thickness(0, 4, 0, 0)
            };
            nameStack.Children.Add(nameTb);
            nameStack.Children.Add(typeTb);
            Grid.SetColumn(nameStack, 2);

            // Status badge
            var statusBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x1A, info.AccentColor.R, info.AccentColor.G, info.AccentColor.B)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 6, 14, 6),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            var statusStack = new StackPanel { Orientation = Orientation.Horizontal };
            var statusDot = new Ellipse
            {
                Width = 8, Height = 8,
                Fill = new SolidColorBrush(info.StatusColor),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            statusDot.Effect = new DropShadowEffect
            {
                Color = info.StatusColor, BlurRadius = 6, ShadowDepth = 0, Opacity = 0.8
            };
            var statusTb = new TextBlock
            {
                Text = info.Status, FontSize = 12, FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(info.StatusColor),
                VerticalAlignment = VerticalAlignment.Center
            };
            statusStack.Children.Add(statusDot);
            statusStack.Children.Add(statusTb);
            statusBorder.Child = statusStack;
            Grid.SetColumn(statusBorder, 3);

            heroGrid.Children.Add(logoGrid);
            heroGrid.Children.Add(nameStack);
            heroGrid.Children.Add(statusBorder);
            heroBorder.Child = heroGrid;
            Grid.SetRow(heroBorder, 0);
            rootGrid.Children.Add(heroBorder);

            // ── ROW 1: Key info chips ──
            var chipsWrap = new WrapPanel
            {
                Margin = new Thickness(28, 4, 28, 14),
                Orientation = Orientation.Horizontal
            };
            chipsWrap.Children.Add(BuildChip(PackIconKind.CalendarRange, $"Основано: {info.Founded} г."));
            chipsWrap.Children.Add(BuildChip(PackIconKind.AccountGroup, $"{info.Employees} сотрудников"));
            chipsWrap.Children.Add(BuildChip(PackIconKind.CurrencyRub, $"Выручка: {info.Revenue}"));
            chipsWrap.Children.Add(BuildChip(PackIconKind.OfficeBuildingMarker, info.LegalForm));
            Grid.SetRow(chipsWrap, 1);
            rootGrid.Children.Add(chipsWrap);

            // ── ROW 2: Details grid ──
            var detailsBorder = new Border
            {
                Margin = new Thickness(28, 0, 28, 0),
                Padding = new Thickness(0)
            };

            var detailsGrid = new Grid();
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left column
            var leftStack = new StackPanel();
            leftStack.Children.Add(BuildSectionTitle("Руководство"));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.AccountTie, "Генеральный директор", info.Director));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.AccountCog, "Финансовый директор", info.CFO));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.AccountHardHat, "Технический директор", info.CTO));

            leftStack.Children.Add(BuildSectionTitle("Контакты", 18));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.Phone, "Телефон", info.Phone));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.Email, "E-mail", info.Email));
            leftStack.Children.Add(BuildInfoRow(PackIconKind.Web, "Сайт", info.Website));

            Grid.SetColumn(leftStack, 0);

            // Right column
            var rightStack = new StackPanel();
            rightStack.Children.Add(BuildSectionTitle("Адрес и реквизиты"));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.MapMarker, "Юридический адрес", info.LegalAddress));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.MapMarkerRadius, "Фактический адрес", info.ActualAddress));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.CardAccountDetails, "ИНН / КПП", info.InnKpp));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.Numeric, "ОГРН", info.Ogrn));

            rightStack.Children.Add(BuildSectionTitle("Банковские реквизиты", 18));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.Bank, "Банк", info.Bank));
            rightStack.Children.Add(BuildInfoRow(PackIconKind.CreditCard, "Расчётный счёт", info.Account));

            Grid.SetColumn(rightStack, 2);

            detailsGrid.Children.Add(leftStack);
            detailsGrid.Children.Add(rightStack);
            detailsBorder.Child = detailsGrid;
            Grid.SetRow(detailsBorder, 2);
            rootGrid.Children.Add(detailsBorder);

            // ── ROW 3: Description block ──
            var descBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x10, 0xFF, 0xFF, 0xFF)),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(28, 18, 28, 24),
                Padding = new Thickness(20, 16, 20, 16)
            };
            var descStack = new StackPanel();
            var descHeader = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var descIcon = new PackIcon
            {
                Kind = PackIconKind.InformationOutline,
                Width = 18, Height = 18,
                Foreground = new SolidColorBrush(info.AccentColor),
                VerticalAlignment = VerticalAlignment.Center
            };
            var descTitle = new TextBlock
            {
                Text = "О предприятии",
                FontSize = 14, FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            descHeader.Children.Add(descIcon);
            descHeader.Children.Add(descTitle);
            var descText = new TextBlock
            {
                Text = info.Description,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(0xD1, 0xD0, 0xD9)),
                LineHeight = 22
            };
            descStack.Children.Add(descHeader);
            descStack.Children.Add(descText);
            descBorder.Child = descStack;
            Grid.SetRow(descBorder, 3);
            rootGrid.Children.Add(descBorder);

            card.Child = rootGrid;
            return card;
        }

        private Border BuildChip(PackIconKind icon, string text)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 5, 12, 5),
                Margin = new Thickness(0, 0, 8, 8)
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new PackIcon
            {
                Kind = icon, Width = 15, Height = 15,
                Foreground = new SolidColorBrush(Color.FromRgb(0xA6, 0x9C, 0xBA)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = text, FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xD1, 0xD0, 0xD9)),
                VerticalAlignment = VerticalAlignment.Center
            });
            border.Child = sp;
            return border;
        }

        private TextBlock BuildSectionTitle(string title, double topMargin = 0)
        {
            return new TextBlock
            {
                Text = title,
                FontSize = 13, FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("PmPrimaryLightBrush"),
                Margin = new Thickness(0, topMargin, 0, 10)
            };
        }

        private Border BuildInfoRow(PackIconKind icon, string label, string value)
        {
            var border = new Border { Margin = new Thickness(0, 0, 0, 10) };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var iconEl = new PackIcon
            {
                Kind = icon, Width = 17, Height = 17,
                Foreground = new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF)),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 0, 0)
            };
            Grid.SetColumn(iconEl, 0);

            var textStack = new StackPanel();
            textStack.Children.Add(new TextBlock
            {
                Text = label, FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF))
            });
            textStack.Children.Add(new TextBlock
            {
                Text = value, FontSize = 13,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(textStack, 2);

            grid.Children.Add(iconEl);
            grid.Children.Add(textStack);
            border.Child = grid;
            return border;
        }

        // ── Enterprise data ──

        private List<EnterpriseInfo> GetEnterpriseData()
        {
            return new List<EnterpriseInfo>
            {
                new()
                {
                    Name = "ООО «ТехноПром»",
                    Industry = "Промышленное производство и машиностроение",
                    LegalForm = "Общество с ограниченной ответственностью",
                    Founded = 2007,
                    Employees = 620,
                    Revenue = "1.85 млрд ₽",
                    Director = "Кузнецов Андрей Викторович",
                    CFO = "Семёнова Ольга Игоревна",
                    CTO = "Павлов Дмитрий Сергеевич",
                    Phone = "+7 (495) 123-45-67",
                    Email = "info@technoprom.ru",
                    Website = "www.technoprom.ru",
                    LegalAddress = "123001, г. Москва, ул. Пресненская наб., д. 12, стр. 3",
                    ActualAddress = "123001, г. Москва, ул. Пресненская наб., д. 12, стр. 3",
                    InnKpp = "7701234567 / 770101001",
                    Ogrn = "1177746012345",
                    Bank = "ПАО «Сбербанк», г. Москва",
                    Account = "40702810938000012345",
                    Status = "Активно",
                    StatusColor = Color.FromRgb(0x10, 0xB9, 0x81),
                    AccentColor = Color.FromRgb(0x59, 0x0D, 0xF2),
                    IconKind = PackIconKind.Factory,
                    Description = "ООО «ТехноПром» — ведущее предприятие в сфере промышленного производства и машиностроения. " +
                        "Компания специализируется на выпуске высокотехнологичного оборудования для энергетической отрасли, " +
                        "нефтегазового комплекса и металлургии. За 17 лет работы предприятие зарекомендовало себя как надёжный " +
                        "поставщик с широкой географией поставок по всей России и в страны СНГ. Производственные мощности " +
                        "расположены в Московской области и включают 4 цеха общей площадью более 15 000 м². Компания имеет " +
                        "сертификаты ISO 9001:2015 и ISO 14001:2015."
                },
                new()
                {
                    Name = "АО «ЭнергоСеть»",
                    Industry = "Электроэнергетика и энергоснабжение",
                    LegalForm = "Акционерное общество",
                    Founded = 2001,
                    Employees = 480,
                    Revenue = "2.34 млрд ₽",
                    Director = "Михайлов Сергей Анатольевич",
                    CFO = "Красильникова Елена Петровна",
                    CTO = "Жуков Алексей Николаевич",
                    Phone = "+7 (812) 987-65-43",
                    Email = "office@energoset.ru",
                    Website = "www.energoset.ru",
                    LegalAddress = "190000, г. Санкт-Петербург, Невский пр., д. 88, лит. А",
                    ActualAddress = "190000, г. Санкт-Петербург, Невский пр., д. 88, лит. А",
                    InnKpp = "7802345678 / 780201001",
                    Ogrn = "1027800123456",
                    Bank = "АО «Альфа-Банк», г. Санкт-Петербург",
                    Account = "40702810501000098765",
                    Status = "Требует внимания",
                    StatusColor = Color.FromRgb(0xD4, 0xAF, 0x37),
                    AccentColor = Color.FromRgb(0xF5, 0x9E, 0x0B),
                    IconKind = PackIconKind.LightningBolt,
                    Description = "АО «ЭнергоСеть» — крупная компания в области электроэнергетики и энергоснабжения. " +
                        "Основана в 2001 году, обслуживает более 200 промышленных объектов в Северо-Западном федеральном округе. " +
                        "Компания осуществляет передачу и распределение электроэнергии, техническое обслуживание электросетевого " +
                        "оборудования, а также проектирование и строительство объектов электросетевой инфраструктуры. " +
                        "В последний период наблюдаются сложности с показателями ликвидности, что связано с масштабной " +
                        "программой модернизации сетей. Компания имеет лицензии Ростехнадзора и входит в реестр СРО."
                },
                new()
                {
                    Name = "ООО «Монолит Строй»",
                    Industry = "Строительство и девелопмент",
                    LegalForm = "Общество с ограниченной ответственностью",
                    Founded = 2012,
                    Employees = 330,
                    Revenue = "1.12 млрд ₽",
                    Director = "Борисов Николай Александрович",
                    CFO = "Тихонова Марина Владимировна",
                    CTO = "Орлов Виктор Геннадьевич",
                    Phone = "+7 (343) 555-33-22",
                    Email = "info@monolit-stroy.ru",
                    Website = "www.monolit-stroy.ru",
                    LegalAddress = "620000, г. Екатеринбург, ул. Малышева, д. 51, оф. 410",
                    ActualAddress = "620014, г. Екатеринбург, ул. Бориса Ельцина, д. 3",
                    InnKpp = "6601234567 / 660101001",
                    Ogrn = "1126600012345",
                    Bank = "ПАО «ВТБ», филиал в г. Екатеринбурге",
                    Account = "40702810700000054321",
                    Status = "Активно",
                    StatusColor = Color.FromRgb(0x10, 0xB9, 0x81),
                    AccentColor = Color.FromRgb(0x06, 0xB6, 0xD4),
                    IconKind = PackIconKind.OfficeBuildingOutline,
                    Description = "ООО «Монолит Строй» — динамично развивающаяся строительная компания, работающая на рынке " +
                        "Уральского региона с 2012 года. Специализируется на возведении жилых комплексов, коммерческой " +
                        "недвижимости и объектов промышленной инфраструктуры. За время работы компанией реализовано более " +
                        "30 проектов общей площадью свыше 250 000 м². Компания демонстрирует высокую рентабельность " +
                        "собственного капитала (ROE), однако показатель автономии требует повышения. Является членом " +
                        "СРО «Строители Урала» и обладает допусками на все виды строительных работ."
                },
                new()
                {
                    Name = "ПАО НК «Роснефть»",
                    Industry = "Нефтегазовая промышленность",
                    LegalForm = "Публичное акционерное общество",
                    Founded = 1993,
                    Employees = 3500,
                    Revenue = "98.7 млрд ₽",
                    Director = "Крисин Игорь Вячеславович",
                    CFO = "Дмитриев Виталий Вениаминович",
                    CTO = "Ильин Валерий Романович",
                    Phone = "+7 (495) 777-44-55",
                    Email = "info@rosneft.ru",
                    Website = "www.rosneft.ru",
                    LegalAddress = "119017, г. Москва, ул. Ленинские Горы, д. 32, стр. 1",
                    ActualAddress = "119017, г. Москва, ул. Ленинские Горы, д. 32, стр. 1",
                    InnKpp = "7701100125 / 770101001",
                    Ogrn = "1027700076160",
                    Bank = "ПАО «Сбербанк России»",
                    Account = "40702810238370000001",
                    Status = "Активно",
                    StatusColor = Color.FromRgb(0x10, 0xB9, 0x81),
                    AccentColor = Color.FromRgb(0xDC, 0x26, 0x26),
                    IconKind = PackIconKind.Fuel,
                    Description = "ПАО НК «Роснефть» — крупнейшая российская нефтяная компания, одна из ведущих компаний " +
                        "в России по объёмам добычи и переработки нефти. Основана в 1993 году. Компания владеет значительными " +
                        "запасами углеводородов, производит и продаёт сырую нефть, нефтепродукты и газ. Имеет развитую сеть АЗС " +
                        "по всей России. Котируется на ПМЭКС, РТС и международных биржах. Компания демонстрирует стабильные " +
                        "финансовые показатели и является флагманом российской нефтегазовой отрасли. Проводит масштабные " +
                        "инвестиционные программы в области разведки, добычи и переработки углеводородов."
                }
            };
        }

        private class EnterpriseInfo
        {
            public string Name { get; set; } = "";
            public string Industry { get; set; } = "";
            public string LegalForm { get; set; } = "";
            public int Founded { get; set; }
            public int Employees { get; set; }
            public string Revenue { get; set; } = "";
            public string Director { get; set; } = "";
            public string CFO { get; set; } = "";
            public string CTO { get; set; } = "";
            public string Phone { get; set; } = "";
            public string Email { get; set; } = "";
            public string Website { get; set; } = "";
            public string LegalAddress { get; set; } = "";
            public string ActualAddress { get; set; } = "";
            public string InnKpp { get; set; } = "";
            public string Ogrn { get; set; } = "";
            public string Bank { get; set; } = "";
            public string Account { get; set; } = "";
            public string Status { get; set; } = "";
            public Color StatusColor { get; set; }
            public Color AccentColor { get; set; }
            public PackIconKind IconKind { get; set; }
            public string Description { get; set; } = "";
        }
    }
}
