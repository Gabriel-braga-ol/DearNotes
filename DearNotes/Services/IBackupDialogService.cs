namespace DearNotes.Services
{
    /// <summary>
    /// Perguntas do backup, sem acoplar ViewModels a janelas. Todas devolvem
    /// null quando o usuário cancela.
    /// </summary>
    public interface IBackupDialogService
    {
        string? AskExportPath(string suggestedFileName);

        string? AskRestorePath();

        string? AskNewPassword();

        string? AskExistingPassword();
    }
}
