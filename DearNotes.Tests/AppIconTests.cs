using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using DearNotes.Views.Converters;

namespace DearNotes.Tests
{
    /// <summary>
    /// Garante que o ícone do aplicativo está embutido como Resource, com
    /// todos os tamanhos, e que o tema o carrega para as janelas.
    /// </summary>
    public sealed class AppIconTests
    {
        private static readonly int[] expectedSizes = [16, 24, 32, 48, 64, 256];

        static AppIconTests()
        {
            // O construtor estático de Application registra o pacote
            // pack://application, usado para localizar os recursos.
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(
                typeof(Application).TypeHandle);
        }

        [Fact]
        public void AppIcon_IsEmbeddedWithAllSizes()
        {
            var iconUri = new Uri("pack://application:,,,/DearNotes;component/Assets/app.ico");

            var resource = Application.GetResourceStream(iconUri);

            Assert.NotNull(resource);

            using var stream = resource.Stream;
            var decoder = new IconBitmapDecoder(
                stream,
                BitmapCreateOptions.None,
                BitmapCacheOption.OnLoad);

            Assert.Equal(expectedSizes, decoder.Frames.Select(frame => frame.PixelWidth).Order());
        }

        [Fact]
        public void ThemeAppIcon_KeepsAllSizesForWindows()
        {
            BitmapFrame icon = LoadThemeIcon();

            Assert.Equal(expectedSizes.Length, icon.Decoder.Frames.Count);
        }

        [Fact]
        public void LargestIconFrameConverter_ThemeIcon_ReturnsLargestSize()
        {
            object? converted = new LargestIconFrameConverter().Convert(
                LoadThemeIcon(),
                typeof(BitmapSource),
                null,
                CultureInfo.InvariantCulture);

            var frame = Assert.IsAssignableFrom<BitmapFrame>(converted);
            Assert.Equal(expectedSizes.Max(), frame.PixelWidth);
        }

        private static BitmapFrame LoadThemeIcon()
        {
            var theme = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/DearNotes;component/Themes/Theme.xaml"),
            };

            return Assert.IsAssignableFrom<BitmapFrame>(theme["AppIcon"]);
        }
    }
}
