using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Input;
using DearNotes.Models;
using DearNotes.Services;

namespace DearNotes.ViewModels
{
    /// <summary>
    /// Exporta as notas para um backup protegido por senha e mescla um backup
    /// às notas atuais.
    /// </summary>
    public sealed class BackupViewModel : INotifyPropertyChanged
    {
        private const string ExportTitle = "Exportar backup";

        private const string RestoreTitle = "Restaurar backup";

        private readonly INotesRepository repository;

        private readonly INotesBackupStore backupStore;

        private readonly IBackupDialogService backupDialogs;

        private readonly IDialogService dialogService;

        private readonly Action<string, Exception> logError;

        private readonly RelayCommand exportCommand;

        private readonly RelayCommand restoreCommand;

        private bool isBusy;

        public BackupViewModel(
            INotesRepository repository,
            INotesBackupStore backupStore,
            IBackupDialogService backupDialogs,
            IDialogService dialogService,
            Action<string, Exception> logError)
        {
            this.repository = repository;
            this.backupStore = backupStore;
            this.backupDialogs = backupDialogs;
            this.dialogService = dialogService;
            this.logError = logError;

            exportCommand = new RelayCommand(
                async () => await ExportAsync(),
                () => !IsBusy);
            restoreCommand = new RelayCommand(
                async () => await RestoreAsync(),
                () => !IsBusy);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public ICommand ExportCommand => exportCommand;

        public ICommand RestoreCommand => restoreCommand;

        public bool IsBusy
        {
            get => isBusy;
            private set
            {
                if (isBusy == value) return;

                isBusy = value;
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(IsBusy)));

                exportCommand.RaiseCanExecuteChanged();
                restoreCommand.RaiseCanExecuteChanged();
            }
        }

        public async Task ExportAsync()
        {
            if (repository.Notes.Count == 0)
            {
                dialogService.ShowInformation(
                    "Ainda não há notas para exportar.",
                    ExportTitle);
                return;
            }

            string? filePath = backupDialogs.AskExportPath(CreateSuggestedFileName());

            if (filePath is null) return;

            // Sem a extensão própria, seria possível escolher notes.json e
            // destruir o arquivo de notas do aplicativo.
            if (!HasBackupExtension(filePath))
            {
                dialogService.ShowWarning(
                    $"O nome do backup precisa terminar em {NotesBackupStore.FileExtension}.",
                    ExportTitle);
                return;
            }

            string? password = backupDialogs.AskNewPassword();

            if (password is null) return;

            await WriteBackupAsync(filePath, password);
        }

        public async Task RestoreAsync()
        {
            string? filePath = backupDialogs.AskRestorePath();

            if (filePath is null) return;

            IReadOnlyList<Note>? backupNotes = await ReadBackupAsync(filePath);

            if (backupNotes is null) return;

            MergeAfterConfirmation(backupNotes);
        }

        private async Task WriteBackupAsync(string filePath, string password)
        {
            List<Note> snapshot = repository.Notes
                .Select(note => note.CreateSnapshot())
                .ToList();

            try
            {
                await RunBusyAsync(() =>
                {
                    backupStore.Export(filePath, snapshot, password);
                    return true;
                });
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is CryptographicException)
            {
                logError("Falha ao exportar o backup", ex);
                dialogService.ShowError(
                    "Não foi possível exportar o backup.\n\n" +
                    "Detalhes: " + ex.Message,
                    ExportTitle);
                return;
            }

            dialogService.ShowInformation(
                $"Backup criado com {DescribeNotes(snapshot.Count)}.\n\n" +
                "Guarde a senha: sem ela, o backup não pode ser aberto.",
                ExportTitle);
        }

        private async Task<IReadOnlyList<Note>?> ReadBackupAsync(string filePath)
        {
            while (backupDialogs.AskExistingPassword() is string password)
            {
                try
                {
                    return await RunBusyAsync(
                        () => backupStore.Read(filePath, password));
                }
                catch (CryptographicException)
                {
                    // Erro esperado de digitação: a senha é pedida de novo.
                    dialogService.ShowWarning(
                        "A senha está incorreta ou o arquivo foi alterado.",
                        RestoreTitle);
                }
                catch (Exception ex) when (
                    ex is IOException ||
                    ex is UnauthorizedAccessException ||
                    ex is InvalidDataException)
                {
                    logError("Falha ao ler o backup", ex);
                    dialogService.ShowError(
                        "Não foi possível ler o backup. Suas notas não foram alteradas.\n\n" +
                        "Detalhes: " + ex.Message,
                        RestoreTitle);
                    return null;
                }
            }

            return null;
        }

        private void MergeAfterConfirmation(IReadOnlyList<Note> backupNotes)
        {
            NotesMergePlan preview = NotesMergePlan.Create(repository.Notes, backupNotes);

            if (!preview.HasChanges)
            {
                dialogService.ShowInformation(
                    "Suas notas já estão em dia com este backup.",
                    RestoreTitle);
                return;
            }

            bool confirmed = dialogService.Confirm(
                "Restaurar este backup?\n\n" +
                $"Notas adicionadas: {preview.AddedCount}\n" +
                $"Notas trocadas pela versão mais recente do backup: {preview.UpdatedCount}\n\n" +
                "As outras notas continuam como estão.",
                RestoreTitle);

            if (!confirmed) return;

            // O repositório recalcula a mesclagem: o Desk pode ter editado uma
            // nota enquanto a confirmação estava aberta.
            repository.MergeNotes(backupNotes);
            repository.SavePendingChanges();

            dialogService.ShowInformation("Backup restaurado.", RestoreTitle);
        }

        private async Task<T> RunBusyAsync<T>(Func<T> work)
        {
            IsBusy = true;

            try
            {
                return await Task.Run(work);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static bool HasBackupExtension(string filePath)
        {
            return string.Equals(
                Path.GetExtension(filePath),
                NotesBackupStore.FileExtension,
                StringComparison.OrdinalIgnoreCase);
        }

        private static string CreateSuggestedFileName()
        {
            string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            return $"DearNotes {date}{NotesBackupStore.FileExtension}";
        }

        private static string DescribeNotes(int count)
        {
            return count == 1 ? "1 nota" : $"{count} notas";
        }
    }
}
