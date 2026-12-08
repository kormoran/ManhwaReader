using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ManhwaReader.App;

/// <summary>Icona dell'applicazione inclusa come risorsa nell'assembly.</summary>
internal static class AppIcon
{
    private static ImageSource? _window;
    private static bool _loaded;

    public static ImageSource? Window
    {
        get
        {
            if (_loaded) return _window;
            _loaded = true;

            try
            {
                var image = new BitmapImage(new Uri("pack://application:,,,/ManhwaReader.ico"));
                image.Freeze();
                _window = image;
            }
            catch
            {
                _window = null;
            }

            return _window;
        }
    }
}
