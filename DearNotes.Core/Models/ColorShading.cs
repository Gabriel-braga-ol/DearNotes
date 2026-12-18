using System;
using System.Globalization;

namespace DearNotes.Models
{
    /// <summary>
    /// Escurece cores no formato #RRGGBB reduzindo a luminosidade e a
    /// saturação (HSL) e mantendo a matiz, para que o tom continue
    /// reconhecível sem ficar mais vivo que a cor original.
    /// </summary>
    public static class ColorShading
    {
        private const int HexColorLength = 7;
        private const double MaxChannel = 255.0;
        private const double HueSectors = 6.0;

        public static bool TryDarken(
            string? color,
            double lightnessReduction,
            double saturationReduction,
            out string darkerColor)
        {
            darkerColor = string.Empty;

            if (!TryParse(color, out double red, out double green, out double blue))
            {
                return false;
            }

            (double hue, double saturation, double lightness) = ToHsl(red, green, blue);
            (red, green, blue) = FromHsl(
                hue,
                Reduce(saturation, saturationReduction),
                Reduce(lightness, lightnessReduction));

            darkerColor = Format(red, green, blue);
            return true;
        }

        private static double Reduce(double value, double reduction)
        {
            return value * (1 - Math.Clamp(reduction, 0, 1));
        }

        private static bool TryParse(string? color, out double red, out double green, out double blue)
        {
            red = green = blue = 0;

            if (color is null ||
                color.Length != HexColorLength ||
                color[0] != '#' ||
                !int.TryParse(color.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value))
            {
                return false;
            }

            red = ((value >> 16) & 0xFF) / MaxChannel;
            green = ((value >> 8) & 0xFF) / MaxChannel;
            blue = (value & 0xFF) / MaxChannel;
            return true;
        }

        private static (double Hue, double Saturation, double Lightness) ToHsl(double red, double green, double blue)
        {
            double max = Math.Max(red, Math.Max(green, blue));
            double min = Math.Min(red, Math.Min(green, blue));
            double chroma = max - min;
            double lightness = (max + min) / 2;

            if (chroma == 0)
            {
                return (0, 0, lightness);
            }

            double saturation = chroma / (1 - Math.Abs((2 * lightness) - 1));
            double hue = max == red
                ? ((green - blue) / chroma) % HueSectors
                : max == green
                    ? ((blue - red) / chroma) + 2
                    : ((red - green) / chroma) + 4;

            return ((hue + HueSectors) % HueSectors, saturation, lightness);
        }

        private static (double Red, double Green, double Blue) FromHsl(double hue, double saturation, double lightness)
        {
            double chroma = (1 - Math.Abs((2 * lightness) - 1)) * saturation;
            double secondary = chroma * (1 - Math.Abs((hue % 2) - 1));
            double offset = lightness - (chroma / 2);

            (double red, double green, double blue) = (int)hue switch
            {
                0 => (chroma, secondary, 0.0),
                1 => (secondary, chroma, 0.0),
                2 => (0.0, chroma, secondary),
                3 => (0.0, secondary, chroma),
                4 => (secondary, 0.0, chroma),
                _ => (chroma, 0.0, secondary)
            };

            return (red + offset, green + offset, blue + offset);
        }

        private static string Format(double red, double green, double blue)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"#{ToByte(red):X2}{ToByte(green):X2}{ToByte(blue):X2}");
        }

        private static int ToByte(double channel)
        {
            return (int)Math.Round(Math.Clamp(channel, 0, 1) * MaxChannel);
        }
    }
}
