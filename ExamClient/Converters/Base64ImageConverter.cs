using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ExamClient.Converters
{
    /// <summary>
    /// 将后端返回的 image 字段转换为 WPF 可显示的 BitmapImage。
    /// 支持：data:image/...;base64,XXXX（后端 stuinfo.image 实际格式）、裸 Base64、http(s) URL、本地文件路径。
    /// 空值或转换失败时回退到内置默认头像，确保照片位始终有图（任务 13：确保程序可正常显示照片）。
    /// </summary>
    public class Base64ImageConverter : IValueConverter
    {
        private const string DefaultPackUri = "pack://application:,,,/Assets/default_photo.jpg";

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var s = value as string;
            if (!string.IsNullOrWhiteSpace(s))
            {
                try
                {
                    if (s.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    {
                        var comma = s.IndexOf(',');
                        if (comma >= 0 && comma < s.Length - 1)
                        {
                            return BitmapFromBytes(System.Convert.FromBase64String(s.Substring(comma + 1)));
                        }
                    }
                    if (IsRawBase64(s))
                    {
                        return BitmapFromBytes(System.Convert.FromBase64String(s));
                    }
                    if (s.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        return BitmapFromUri(new Uri(s, UriKind.Absolute));
                    }
                    if (s.StartsWith("pack:", StringComparison.OrdinalIgnoreCase))
                    {
                        return BitmapFromUri(new Uri(s));
                    }
                    if (File.Exists(s))
                    {
                        return BitmapFromUri(new Uri(s, UriKind.Absolute));
                    }
                }
                catch
                {
                    // 任何异常都回退到默认头像，避免绑定抛错导致整页加载失败
                }
            }
            return LoadDefault();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => Binding.DoNothing;

        private static BitmapImage BitmapFromBytes(byte[] bytes)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = new MemoryStream(bytes);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private static BitmapImage BitmapFromUri(Uri uri)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = uri;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }

        private static bool IsRawBase64(string s)
        {
            if (s.Length < 64) return false;
            foreach (var ch in s)
            {
                var ok = (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') ||
                         (ch >= '0' && ch <= '9') || ch == '+' || ch == '/' || ch == '=' || ch == '\n' || ch == '\r';
                if (!ok) return false;
            }
            return true;
        }

        private static BitmapImage LoadDefault()
        {
            try
            {
                return BitmapFromUri(new Uri(DefaultPackUri));
            }
            catch
            {
                return null;
            }
        }
    }
}
