using DearNotes.Models;

namespace DearNotes.Services
{
    public interface ISettingsStore
    {
        /// <summary>
        /// Lê as configurações; um arquivo ausente, inválido ou com uma fonte
        /// desconhecida resulta nos valores padrão, sem exceção.
        /// </summary>
        AppSettings Load();

        /// <summary>
        /// Grava as configurações; uma falha é registrada e não interrompe o aplicativo.
        /// </summary>
        void Save(AppSettings settings);
    }
}
