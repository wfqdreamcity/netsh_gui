using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace PortProxyManager.Converters;

public class EnabledToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is bool enabled)
        {
            return enabled ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 76, 175, 80))  // 绿色
                          : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 244, 67, 54));  // 红色
        }
        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, 158, 158, 158));  // 灰色
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
