using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ChronicleOnline.Converters
{
    internal class InvertedBoolConverter:IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    => value is bool b && !b;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b && !b;
    }
}
