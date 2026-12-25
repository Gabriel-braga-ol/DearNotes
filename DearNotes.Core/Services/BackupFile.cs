namespace DearNotes.Services
{
    // Envelope do backup: traz tudo o que é preciso para abri-lo em outro
    // computador, menos a senha.
    internal sealed class BackupFile
    {
        public const string ProtectionName = "password-aes-gcm";

        public const string KeyDerivationName = "pbkdf2-sha256";

        public const int CurrentFormatVersion = 1;

        public string? Protection { get; set; }

        public int FormatVersion { get; set; }

        public string? KeyDerivation { get; set; }

        public int Iterations { get; set; }

        public string? Salt { get; set; }

        public string? KeyId { get; set; }

        public string? Nonce { get; set; }

        public string? Tag { get; set; }

        public string? Ciphertext { get; set; }
    }
}
