using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using DearNotes.Models;

namespace DearNotes.Services
{
    /// <summary>
    /// Coleção compartilhada de notas e ponto único de autosave usado pelos
    /// ViewModels, sem expor a infraestrutura de gravação.
    /// </summary>
    public interface INotesRepository
    {
        ObservableCollection<Note> Notes { get; }

        string? LoadWarningMessage { get; }

        event Action<string>? SaveFailed;

        event Action<Note, string?>? NoteChanged;

        Note CreateNote();

        bool RemoveNote(Note note);

        /// <summary>
        /// Mescla as notas de um backup às atuais, sem remover nenhuma.
        /// </summary>
        void MergeNotes(IReadOnlyList<Note> backupNotes);

        void SavePendingChanges();

        Task<bool> FlushAsync();

        void StopAutoSave();
    }
}
