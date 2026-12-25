using System;
using System.Security.Cryptography;

namespace DearNotes.Services
{
    /// <summary>
    /// Deriva a chave do backup a partir da senha. Ao contrário da chave do
    /// DPAPI, não depende da conta do Windows, então abre em outro computador.
    /// </summary>
    internal sealed class PasswordKeyProvider : IKeyProvider
    {
        private const int KeySize = 32;

        private readonly string password;

        private readonly byte[] salt;

        private readonly int iterations;

        public PasswordKeyProvider(string password, byte[] salt, int iterations)
        {
            this.password = password;
            this.salt = salt;
            this.iterations = iterations;
        }

        public byte[] GetKey()
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                KeySize);
        }
    }
}
