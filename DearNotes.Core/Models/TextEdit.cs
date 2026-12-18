namespace DearNotes.Models
{
    /// <summary>
    /// Substituição de um trecho do texto: remove <see cref="Length"/>
    /// caracteres a partir de <see cref="Start"/> e insere <see cref="Replacement"/>.
    /// </summary>
    public readonly record struct TextEdit(int Start, int Length, string Replacement)
    {
        public int End => Start + Length;

        public int Delta => Replacement.Length - Length;
    }
}
