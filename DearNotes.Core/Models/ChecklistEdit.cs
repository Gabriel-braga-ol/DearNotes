using System.Collections.Generic;

namespace DearNotes.Models
{
    /// <summary>
    /// Alterações de uma operação da checklist, em ordem crescente e sem
    /// sobreposição, e a posição do cursor depois delas. Sem posição, a
    /// seleção atual é mantida e apenas deslocada pelas alterações.
    /// </summary>
    public sealed record ChecklistEdit(IReadOnlyList<TextEdit> Edits, int? CaretIndex = null);
}
