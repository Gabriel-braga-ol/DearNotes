using System;
using System.Collections.Generic;
using DearNotes.Models;

namespace DearNotes.Tests
{
    public sealed class NotesMergePlanTests
    {
        private static readonly DateTimeOffset baseDate =
            new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void ApplyTo_WithUnknownNote_AddsItAndKeepsCurrentNotes()
        {
            Note current = CreateNote(Guid.NewGuid(), "Atual", daysAfter: 0);
            Note added = CreateNote(Guid.NewGuid(), "Do backup", daysAfter: 0);
            var notes = new List<Note> { current };

            NotesMergePlan plan = NotesMergePlan.Create(notes, [added]);
            plan.ApplyTo(notes);

            Assert.Equal(1, plan.AddedCount);
            Assert.Equal(0, plan.UpdatedCount);
            Assert.Equal([current, added], notes);
        }

        [Fact]
        public void ApplyTo_WithNewerBackup_UpdatesTheSameObject()
        {
            var id = Guid.NewGuid();
            Note current = CreateNote(id, "Antiga", daysAfter: 0);
            Note newer = CreateNote(id, "Nova", daysAfter: 1);
            var notes = new List<Note> { current };

            NotesMergePlan plan = NotesMergePlan.Create(notes, [newer]);
            plan.ApplyTo(notes);

            Assert.Equal(1, plan.UpdatedCount);
            Assert.Same(current, Assert.Single(notes));
            Assert.Equal("Nova", current.Title);
            Assert.Equal(newer.UpdatedAt, current.UpdatedAt);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Create_WithSameOrOlderBackup_KeepsCurrentNote(int daysAfter)
        {
            var id = Guid.NewGuid();
            Note current = CreateNote(id, "Atual", daysAfter: 0);

            NotesMergePlan plan = NotesMergePlan.Create(
                [current],
                [CreateNote(id, "Do backup", daysAfter)]);

            Assert.False(plan.HasChanges);
        }

        [Fact]
        public void ApplyTo_WithRepeatedIdInBackup_AddsOnlyTheNewest()
        {
            var id = Guid.NewGuid();
            Note newest = CreateNote(id, "Nova", daysAfter: 2);
            var notes = new List<Note>();

            NotesMergePlan
                .Create(notes, [CreateNote(id, "Antiga", daysAfter: 1), newest])
                .ApplyTo(notes);

            Assert.Same(newest, Assert.Single(notes));
        }

        private static Note CreateNote(Guid id, string title, int daysAfter)
        {
            return new Note(
                id,
                title,
                "Texto",
                NotePalette.DefaultColor,
                isPinnedToDesk: false,
                baseDate.AddDays(-30),
                baseDate.AddDays(daysAfter));
        }
    }
}
