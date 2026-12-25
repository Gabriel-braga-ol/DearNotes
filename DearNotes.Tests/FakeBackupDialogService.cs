using System.Collections.Generic;
using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class FakeBackupDialogService : IBackupDialogService
    {
        public string? ExportPath { get; set; }

        public string? RestorePath { get; set; }

        public string? NewPassword { get; set; }

        /// <summary>
        /// Senhas digitadas em sequência; ao acabar, o usuário cancela.
        /// </summary>
        public Queue<string> ExistingPasswords { get; } = new();

        public string? AskExportPath(string suggestedFileName)
        {
            return ExportPath;
        }

        public string? AskRestorePath()
        {
            return RestorePath;
        }

        public string? AskNewPassword()
        {
            return NewPassword;
        }

        public string? AskExistingPassword()
        {
            return ExistingPasswords.TryDequeue(out string? password) ? password : null;
        }
    }
}
