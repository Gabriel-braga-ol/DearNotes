using System;

namespace DearNotes.Models
{
    /// <summary>
    /// Regras da senha escolhida ao exportar um backup.
    /// </summary>
    public static class BackupPasswordRules
    {
        public const int MinimumLength = 8;

        /// <returns>A mensagem do problema, ou null se a senha for aceita.</returns>
        public static string? Validate(string password, string confirmation)
        {
            ArgumentNullException.ThrowIfNull(password);
            ArgumentNullException.ThrowIfNull(confirmation);

            if (string.IsNullOrWhiteSpace(password) || password.Length < MinimumLength)
            {
                return $"Use uma senha com pelo menos {MinimumLength} caracteres.";
            }

            return string.Equals(password, confirmation, StringComparison.Ordinal)
                ? null
                : "As senhas não são iguais.";
        }
    }
}
