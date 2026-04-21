using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PowerMetricsv3.Converters
{
    public class ProgressValueToWidthConverter : IMultiValueConverter
    {
        // values[0] = value, values[1] = maximum, values[2] = total width
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 3) return 0.0;
            if (!(values[0] is double val) || !(values[1] is double max) || !(values[2] is double total)) return 0.0;
            if (max <= 0) return 0.0;
            var ratio = Math.Max(0.0, Math.Min(1.0, val / max));
            return total * ratio;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
