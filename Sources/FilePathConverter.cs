using System;
using System.Globalization;
using System.Windows.Data;

namespace SherlockHolmes
{
    public class FilePathConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length != 3 || values[0] == null || values[1] == null || values[2] == null)
                return string.Empty;

            string fileName = (string)values[0];
            string fullPath = (string)values[1];
            bool showFullPath = (bool)values[2];

            return showFullPath ? fullPath : fileName;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}