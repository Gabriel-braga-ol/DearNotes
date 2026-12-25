using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using DearNotes.ViewModels;

namespace DearNotes.Tests
{
    public sealed class UpdateViewModelTests
    {
        private readonly FakeAppUpdater updater = new();

        private readonly List<Exception> loggedErrors = [];

        private readonly UpdateViewModel viewModel;

        public UpdateViewModelTests()
        {
            viewModel = new UpdateViewModel(
                updater,
                (_, exception) => loggedErrors.Add(exception));
        }

        [Fact]
        public async Task DownloadLatestAsync_WhenThereIsNewVersion_OffersRestart()
        {
            var changes = new List<string?>();
            viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
            updater.LatestVersion = "1.2.0";

            await viewModel.DownloadLatestAsync();

            Assert.True(viewModel.IsUpdateReady);
            Assert.Contains("1.2.0", viewModel.RestartText, StringComparison.Ordinal);
            Assert.Contains(nameof(UpdateViewModel.IsUpdateReady), changes);
            Assert.Contains(nameof(UpdateViewModel.RestartText), changes);
        }

        [Fact]
        public async Task DownloadLatestAsync_WhenUpToDate_AppliesNothingOnExit()
        {
            await viewModel.DownloadLatestAsync();
            viewModel.ApplyOnExit();

            Assert.False(viewModel.IsUpdateReady);
            Assert.Empty(updater.AppliedWithRestart);
        }

        [Fact]
        public async Task DownloadLatestAsync_WhenDownloadFails_LogsAndKeepsCurrentVersion()
        {
            updater.DownloadFailure = new HttpRequestException("sem rede");

            await viewModel.DownloadLatestAsync();
            viewModel.ApplyOnExit();

            Assert.Same(updater.DownloadFailure, Assert.Single(loggedErrors));
            Assert.False(viewModel.IsUpdateReady);
            Assert.Empty(updater.AppliedWithRestart);
        }

        [Fact]
        public async Task ApplyOnExit_WhenUserJustCloses_UpdatesWithoutReopening()
        {
            await DownloadNewVersionAsync();

            viewModel.ApplyOnExit();

            Assert.False(Assert.Single(updater.AppliedWithRestart));
        }

        [Fact]
        public async Task RestartCommand_WhenUpdateIsReady_ClosesAndReopens()
        {
            int requests = 0;
            viewModel.RestartRequested += () => requests++;
            await DownloadNewVersionAsync();

            viewModel.RestartCommand.Execute(null);
            viewModel.ApplyOnExit();

            Assert.Equal(1, requests);
            Assert.True(Assert.Single(updater.AppliedWithRestart));
        }

        [Fact]
        public async Task CancelRestart_WhenClosingIsCanceled_DoesNotReopenLater()
        {
            await DownloadNewVersionAsync();
            viewModel.RestartCommand.Execute(null);

            viewModel.CancelRestart();
            viewModel.ApplyOnExit();

            Assert.False(Assert.Single(updater.AppliedWithRestart));
        }

        [Fact]
        public async Task ApplyOnExit_WhenUpdaterFails_LogsInsteadOfThrowing()
        {
            updater.ApplyFailure = new IOException("Update.exe ausente");
            await DownloadNewVersionAsync();

            viewModel.ApplyOnExit();

            Assert.Same(updater.ApplyFailure, Assert.Single(loggedErrors));
        }

        private Task DownloadNewVersionAsync()
        {
            updater.LatestVersion = "1.2.0";

            return viewModel.DownloadLatestAsync();
        }
    }
}
