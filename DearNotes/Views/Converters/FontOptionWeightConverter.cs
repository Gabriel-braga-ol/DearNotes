using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Peso de uma opção de fonte das Configurações: SemiBold nas fontes de
    /// título comuns e Normal nas manuscritas, como na aplicação do tema.
    /// </summary>
    public sealed class FontOptionWeightConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is NoteFontOption font
                ? NoteFontResources.CreateWeight(font)
                : DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException(
                "O peso é derivado da opção de fonte.");
        }
    }
}
