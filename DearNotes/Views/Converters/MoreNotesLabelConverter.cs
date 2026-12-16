using System;
using System.Globalization;
using System.Windows.Data;

namespace DearNotes.Views.Converters
{
    /// <summary>
    /// Texto do bloco de notas restantes do leque: quantas notas fixadas vêm
    /// depois da última carta ou, no fim delas, a volta ao início.
    /// </summary>
    public sealed class MoreNotesLabelConverter : IValueConverter
    {
        public object Convert(
            object? value,
            Type targetType,
            object? parameter,
            CultureInfo culture)
        {
            if (value is not int notesAfterCount || notesAfterCount <= 0)
            {
                return "Voltar ao início";
            }

            return string.Create(culture, $"+{notesAfterCount} mais");
        }

        public object ConvertBack(
            object? value,
            Type targetType,
            object? parameter,
            CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
