using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PowerMetricsv3.Views
{
    /// <summary>
    /// Логика взаимодействия для FAQPage.xaml
    /// </summary>
    public partial class FAQPage : Page
    {
        private int _currentPage = 0;
        private const int TotalPages = 2;
        private bool _isAnimating = false;

        public FAQPage()
        {
            InitializeComponent();
        }

        private void PrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_isAnimating) return;
            int newPage = (_currentPage - 1 + TotalPages) % TotalPages;
            AnimateCarousel(newPage, forward: false);
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            if (_isAnimating) return;
            int newPage = (_currentPage + 1) % TotalPages;
            AnimateCarousel(newPage, forward: true);
        }

        private void AnimateCarousel(int newPage, bool forward)
        {
            if (newPage == _currentPage) return;
            _isAnimating = true;

            var duration = TimeSpan.FromMilliseconds(300);
            var ease = new CubicEase { EasingMode = EasingMode.EaseInOut };

            var currentGrid = _currentPage == 0 ? CardsPage1 : CardsPage2;
            var newGrid = newPage == 0 ? CardsPage1 : CardsPage2;
            var currentTranslate = _currentPage == 0 ? Page1Translate : Page2Translate;
            var newTranslate = newPage == 0 ? Page1Translate : Page2Translate;

            double offset = CardsViewport.ActualWidth;
            double exitTo = forward ? -offset : offset;
            double enterFrom = forward ? offset : -offset;

            newTranslate.X = enterFrom;
            newGrid.Opacity = 0;
            newGrid.IsHitTestVisible = true;

            var exitAnim = new DoubleAnimation(0, exitTo, new Duration(duration)) { EasingFunction = ease };
            var fadeOut = new DoubleAnimation(1, 0, new Duration(duration)) { EasingFunction = ease };
            var enterAnim = new DoubleAnimation(enterFrom, 0, new Duration(duration)) { EasingFunction = ease };
            var fadeIn = new DoubleAnimation(0, 1, new Duration(duration)) { EasingFunction = ease };

            fadeIn.Completed += (s, a) =>
            {
                currentGrid.IsHitTestVisible = false;
                _currentPage = newPage;
                _isAnimating = false;
            };

            currentTranslate.BeginAnimation(TranslateTransform.XProperty, exitAnim);
            currentGrid.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            newTranslate.BeginAnimation(TranslateTransform.XProperty, enterAnim);
            newGrid.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }
    }
}
