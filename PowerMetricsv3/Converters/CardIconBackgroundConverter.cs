using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace PowerMetricsv3.Converters
{
    // MultiValueConverter: [0]=BorderBrush (Brush), [1]=IsMouseOver (bool)
    public class CardIconBackgroundConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            Brush borderBrush = values.Length > 0 ? values[0] as Brush : null;
            bool isHover = false;
            if (values.Length > 1 && values[1] is bool b)
                isHover = b;

            // Default calm background
            Color calm = (Color)ColorConverter.ConvertFromString("#141E1B2E");

            if (borderBrush is SolidColorBrush sb)
            {
                Color c = sb.Color;
                // When hovered, use a darker translucent variant of the border color
                if (isHover)
                {
                    // reduce alpha for a subtle colored background
                    return new SolidColorBrush(Color.FromArgb(0x22, c.R, c.G, c.B));
                }

                // calm state: very light translucent tint when border is colored, otherwise default calm
                // if border is near transparent (alpha small) use calm
                if (sb.Color.A < 0x20)
                    return new SolidColorBrush(calm);

                return new SolidColorBrush(Color.FromArgb(0x12, c.R, c.G, c.B));
            }

            return new SolidColorBrush(calm);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
