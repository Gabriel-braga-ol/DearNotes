using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DearNotes.Services;

namespace DearNotes.Tests
{
    public sealed class FakeAppUpdater : IAppUpdater
    {
        public string? LatestVersion { get; set; }

        public Exception? DownloadFailure { get; set; }

        public Exception? ApplyFailure { get; set; }

        /// <summary>
        /// Cada aplicação pedida, com a escolha de reiniciar ou não.
        /// </summary>
        public List<bool> AppliedWithRestart { get; } = [];

        public Task<string?> DownloadLatestAsync()
        {
            return DownloadFailure is null
                ? Task.FromResult(LatestVersion)
                : Task.FromException<string?>(DownloadFailure);
        }

        public void ApplyAfterExit(bool restart)
        {
            if (ApplyFailure is not null) throw ApplyFailure;

            AppliedWithRestart.Add(restart);
        }
    }
}
