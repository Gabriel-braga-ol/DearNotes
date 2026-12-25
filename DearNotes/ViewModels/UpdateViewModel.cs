using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;
using DearNotes.Services;

namespace DearNotes.ViewModels
{
    /// <summary>
    /// Baixa a versão nova sem interromper o uso e a aplica quando o
    /// aplicativo fecha, reiniciando apenas se o usuário pedir.
    /// </summary>
    public sealed class UpdateViewModel : INotifyPropertyChanged
    {
        private readonly IAppUpdater updater;

        private readonly Action<string, Exception> logError;

        private string? readyVersion;

        private bool restartAfterUpdate;

        public UpdateViewModel(
            IAppUpdater updater,
            Action<string, Exception> logError)
        {
            this.updater = updater;
            this.logError = logError;

            RestartCommand = new RelayCommand(RequestRestart);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        // A View fecha a janela, o que salva as notas; o ViewModel não conhece janelas.
        public event Action? RestartRequested;

        public ICommand RestartCommand { get; }

        public bool IsUpdateReady => readyVersion is not null;

        public string RestartText => $"Reiniciar e atualizar para a {readyVersion}";

        public async Task DownloadLatestAsync()
        {
            try
            {
                // Fora da interface: o Velopack também lê e confere pacotes no disco.
                readyVersion = await Task.Run(updater.DownloadLatestAsync);
            }
            catch (Exception exception)
            {
                // Sem rede ou sem resposta do GitHub, o aplicativo segue na versão atual
                // e tenta de novo na próxima abertura; não há o que o usuário resolver.
                logError("Falha ao buscar atualizações", exception);
                return;
            }

            if (!IsUpdateReady) return;

            Notify(nameof(RestartText));
            Notify(nameof(IsUpdateReady));
        }

        public void CancelRestart()
        {
            restartAfterUpdate = false;
        }

        public void ApplyOnExit()
        {
            if (!IsUpdateReady) return;

            try
            {
                updater.ApplyAfterExit(restartAfterUpdate);
            }
            catch (Exception exception)
            {
                logError("Falha ao aplicar a atualização", exception);
            }
        }

        private void RequestRestart()
        {
            if (!IsUpdateReady) return;

            restartAfterUpdate = true;
            RestartRequested?.Invoke();
        }

        private void Notify(string propertyName)
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}
