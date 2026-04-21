using System;
using System.Globalization;
using System.Windows.Data;

namespace PowerMetricsv3.Converters
{
    public class WidthToColumnsConverter : IValueConverter
    {
        // Converts available width to number of columns for the grid
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double width)
            {
                // breakpoints (including Padding/margins): adjust as needed
                if (width < 700) return 1;
                if (width < 1100) return 2;
                // For desktop / fullscreen use up to 3 columns (3x2 for six cards)
                return 3;
            }
            return 3;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
