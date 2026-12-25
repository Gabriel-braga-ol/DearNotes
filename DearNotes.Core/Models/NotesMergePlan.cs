using System;
using System.Collections.Generic;
using System.Linq;

namespace DearNotes.Models
{
    /// <summary>
    /// O que muda nas notas atuais ao receber as de um backup. A mesclagem é
    /// pelo Id: notas ausentes são adicionadas e, nas repetidas, vale a versão
    /// mais recente. Nenhuma nota atual é removida.
    /// </summary>
    public sealed class NotesMergePlan
    {
        private readonly List<(Note Current, Note Newer)> updates = new();

        private readonly List<Note> additions = new();

        private NotesMergePlan()
        {
        }

        public int AddedCount => additions.Count;

        public int UpdatedCount => updates.Count;

        public bool HasChanges => AddedCount > 0 || UpdatedCount > 0;

        public static NotesMergePlan Create(
            IEnumerable<Note> currentNotes,
            IEnumerable<Note> backupNotes)
        {
            ArgumentNullException.ThrowIfNull(currentNotes);
            ArgumentNullException.ThrowIfNull(backupNotes);

            var plan = new NotesMergePlan();

            Dictionary<Guid, Note> currentById = currentNotes
                .GroupBy(note => note.Id)
                .ToDictionary(group => group.Key, group => group.First());

            foreach (IGrouping<Guid, Note> versions in backupNotes.GroupBy(note => note.Id))
            {
                Note newest = versions.OrderByDescending(note => note.UpdatedAt).First();

                if (!currentById.TryGetValue(newest.Id, out Note? current))
                {
                    plan.additions.Add(newest);
                }
                else if (newest.UpdatedAt > current.UpdatedAt)
                {
                    plan.updates.Add((current, newest));
                }
            }

            return plan;
        }

        public void ApplyTo(ICollection<Note> notes)
        {
            ArgumentNullException.ThrowIfNull(notes);

            foreach ((Note current, Note newer) in updates)
            {
                current.RestoreFrom(newer);
            }

            foreach (Note note in additions)
            {
                notes.Add(note);
            }
        }
    }
}
