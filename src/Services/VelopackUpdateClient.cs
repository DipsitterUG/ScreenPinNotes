// ScreenPinNotes - a desktop sticky notes app for Windows 11
// Copyright (C) 2026 umineko73
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, version 3 of the License.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using Velopack;
using Velopack.Sources;

namespace ScreenPinNotes.Services;

/// <summary>What the update service needs from the update library; faked in tests.</summary>
public interface IUpdateClient
{
    bool IsInstalled { get; }
    string? CurrentVersion { get; }
    /// <summary>Version of an update that is already downloaded and waits to be applied.</summary>
    string? PendingVersion { get; }
    /// <summary>Returns the newest version if it is newer than the current one, otherwise null.</summary>
    Task<string?> CheckAsync(CancellationToken ct);
    /// <summary>Downloads the update found by the last <see cref="CheckAsync"/>.</summary>
    Task DownloadAsync(CancellationToken ct);
    /// <summary>
    /// Starts the updater, which waits for this process to exit, applies the downloaded update
    /// and optionally starts the app again. The caller must exit afterwards.
    /// </summary>
    void ScheduleApplyAfterExit(bool restart);
}

/// <summary>Velopack with the GitHub Releases of our fork as the feed (public repo, no token).</summary>
public sealed class VelopackUpdateClient : IUpdateClient
{
    public const string RepoUrl = "https://github.com/DipsitterUG/ScreenPinNotes";

    private readonly Lazy<UpdateManager> _manager;

    /// <param name="accessToken">Optional GitHub token. Only the CI self-test passes one (to avoid the
    /// anonymous rate limit on shared runners); normal use stays anonymous.</param>
    public VelopackUpdateClient(string? accessToken = null)
    {
        var token = string.IsNullOrWhiteSpace(accessToken) ? null : accessToken;
        _manager = new(() => new UpdateManager(new GithubSource(RepoUrl, token, false)));
    }
    private UpdateInfo? _found;

    public bool IsInstalled => _manager.Value.IsInstalled;
    public string? CurrentVersion => IsInstalled ? _manager.Value.CurrentVersion?.ToString() : null;
    public string? PendingVersion => IsInstalled ? _manager.Value.UpdatePendingRestart?.Version?.ToString() : null;

    public async Task<string?> CheckAsync(CancellationToken ct)
    {
        _found = await _manager.Value.CheckForUpdatesAsync().ConfigureAwait(false);
        return _found?.TargetFullRelease.Version?.ToString();
    }

    public Task DownloadAsync(CancellationToken ct)
        => _found == null
            ? Task.CompletedTask
            : _manager.Value.DownloadUpdatesAsync(_found, null, ct);

    public void ScheduleApplyAfterExit(bool restart)
    {
        var target = _found?.TargetFullRelease ?? _manager.Value.UpdatePendingRestart;
        _manager.Value.WaitExitThenApplyUpdates(target, silent: true, restart: restart);
    }
}
