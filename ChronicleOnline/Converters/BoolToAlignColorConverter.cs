using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChronicleOnline.Converters
{
    public class BoolToAlignColorConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool isAligned = value is bool b && b;
            return isAligned ? Colors.Green : Color.FromArgb("#D0D0D0");
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
