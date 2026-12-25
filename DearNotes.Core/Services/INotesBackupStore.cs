using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using DearNotes.Models;

namespace DearNotes.Services
{
    public interface INotesBackupStore
    {
        void Export(string filePath, IReadOnlyList<Note> notes, string password);

        /// <exception cref="CryptographicException">
        /// A senha está incorreta ou o arquivo foi alterado.
        /// </exception>
        /// <exception cref="InvalidDataException">
        /// O arquivo não é um backup suportado.
        /// </exception>
        IReadOnlyList<Note> Read(string filePath, string password);
    }
}
