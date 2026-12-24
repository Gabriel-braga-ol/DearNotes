using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Família de uma opção de fonte das Configurações, para escrever o nome
    /// e a prévia de cada opção na própria fonte.
    /// </summary>
    public sealed class FontOptionFamilyConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is NoteFontOption font
                ? NoteFontResources.CreateFamily(font)
                : DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException(
                "A família é derivada da opção de fonte.");
        }
    }
}
