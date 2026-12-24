using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Escolhe o maior tamanho de um ícone. O Image do WPF desenha sempre o
    /// primeiro quadro do arquivo, que pode ser o de 16 px e ficaria borrado
    /// ao ser ampliado em telas com escala de DPI.
    /// </summary>
    public sealed class LargestIconFrameConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is BitmapFrame { Decoder: { } decoder }
                ? decoder.Frames.MaxBy(frame => frame.PixelWidth)
                : value;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException(
                "O tamanho escolhido é derivado do ícone completo.");
        }
    }
}
