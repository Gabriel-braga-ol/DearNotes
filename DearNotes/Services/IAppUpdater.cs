using System.Threading.Tasks;

namespace DearNotes.Services
{
    /// <summary>
    /// Busca e aplica versões novas do aplicativo instalado.
    /// </summary>
    public interface IAppUpdater
    {
        /// <summary>
        /// Baixa a versão mais recente e devolve o número dela, ou null
        /// quando não há versão nova ou o aplicativo não foi instalado.
        /// </summary>
        Task<string?> DownloadLatestAsync();

        /// <summary>
        /// Agenda a troca dos arquivos para depois que este processo terminar.
        /// </summary>
        void ApplyAfterExit(bool restart);
    }
}
