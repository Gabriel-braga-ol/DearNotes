using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace DearNotes.Services
{
    /// <summary>
    /// Atualiza pelo GitHub Releases o aplicativo instalado pelo Setup. O
    /// executável avulso não tem instalação para atualizar e não acessa a rede.
    /// </summary>
    public sealed class VelopackAppUpdater : IAppUpdater
    {
        private const string RepositoryUrlKey = "RepositoryUrl";

        private readonly UpdateManager updateManager = new(
            new GithubSource(GetRepositoryUrl(), accessToken: null, prerelease: false));

        private VelopackAsset? downloadedRelease;

        public async Task<string?> DownloadLatestAsync()
        {
            if (!updateManager.IsInstalled) return null;

            UpdateInfo? update = await updateManager.CheckForUpdatesAsync();

            if (update is null) return null;

            await updateManager.DownloadUpdatesAsync(update);

            downloadedRelease = update.TargetFullRelease;

            return downloadedRelease.Version.ToString();
        }

        public void ApplyAfterExit(bool restart)
        {
            if (downloadedRelease is null) return;

            updateManager.WaitExitThenApplyUpdates(
                downloadedRelease,
                silent: !restart,
                restart: restart);
        }

        private static string GetRepositoryUrl()
        {
            return typeof(VelopackAppUpdater).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .First(attribute => attribute.Key == RepositoryUrlKey)
                .Value
                ?? throw new InvalidOperationException(
                    "O endereço do repositório não foi definido no projeto.");
        }
    }
}
