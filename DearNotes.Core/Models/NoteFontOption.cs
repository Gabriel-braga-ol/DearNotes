using System;

namespace DearNotes.Models
{
    /// <summary>
    /// Uma fonte embutida que pode ser escolhida para os títulos ou para o
    /// texto das notas: o nome mostrado, a família do arquivo, o peso usado e
    /// a escala aplicada aos tamanhos do texto, já que as fontes manuscritas
    /// têm larguras diferentes.
    /// </summary>
    public sealed record NoteFontOption(
        string DisplayName,
        string FamilyName,
        int Weight,
        double SizeScale)
    {
        private const int SizeDecimals = 2;

        public double ScaleSize(double baseSize)
        {
            return Math.Round(baseSize * SizeScale, SizeDecimals);
        }
    }
}
