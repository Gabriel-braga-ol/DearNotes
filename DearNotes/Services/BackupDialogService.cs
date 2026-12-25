using System.Windows;
using DearNotes.Views;
using Microsoft.Win32;

namespace DearNotes.Services
{
    public sealed class BackupDialogService : IBackupDialogService
    {
        private const string FileFilter =
            "Backup do DearNotes|*" + NotesBackupStore.FileExtension;

        public string? AskExportPath(string suggestedFileName)
        {
            return ShowFileDialog(new SaveFileDialog
            {
                Title = "Exportar backup",
                Filter = FileFilter,
                DefaultExt = NotesBackupStore.FileExtension,
                FileName = suggestedFileName
            });
        }

        public string? AskRestorePath()
        {
            return ShowFileDialog(new OpenFileDialog
            {
                Title = "Restaurar backup",
                Filter = FileFilter
            });
        }

        public string? AskNewPassword()
        {
            return ShowPasswordWindow(isNewPassword: true);
        }

        public string? AskExistingPassword()
        {
            return ShowPasswordWindow(isNewPassword: false);
        }

        private static string? ShowFileDialog(FileDialog dialog)
        {
            Window? owner = DialogOwner.Resolve();

            bool? accepted = owner is null
                ? dialog.ShowDialog()
                : dialog.ShowDialog(owner);

            return accepted == true ? dialog.FileName : null;
        }

        private static string? ShowPasswordWindow(bool isNewPassword)
        {
            var window = new BackupPasswordWindow(isNewPassword)
            {
                Owner = DialogOwner.Resolve()
            };

            return window.ShowDialog() == true ? window.Password : null;
        }
    }
}
