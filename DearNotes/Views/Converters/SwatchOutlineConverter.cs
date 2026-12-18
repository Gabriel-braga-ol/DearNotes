using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using DearNotes.Models;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Pincel do contorno de destaque de uma amostra do seletor: a própria
    /// cor da amostra, mais escura.
    /// </summary>
    public sealed class SwatchOutlineConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (!ColorShading.TryDarken(
                    value as string,
                    NotePalette.SwatchOutlineLightnessReduction,
                    NotePalette.SwatchOutlineSaturationReduction,
                    out string outlineColor))
            {
                return DependencyProperty.UnsetValue;
            }

            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(outlineColor));
            brush.Freeze();
            return brush;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException(
                "O contorno é derivado da cor da amostra.");
        }
    }
}
