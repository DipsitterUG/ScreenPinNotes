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

namespace ScreenPinNotes.Services;

public enum UpdateCheckStatus { NotInstalled, UpToDate, Ready, Failed }

public sealed record UpdateCheckResult(UpdateCheckStatus Status, string? Version = null);

/// <summary>When the background update check runs.</summary>
public static class UpdateSchedule
{
    /// <summary>First check shortly after startup, so it never competes with loading the notes.</summary>
    public static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(45);

    /// <summary>Anonymous GitHub API calls are limited to 60 per hour per IP; 6 h is far below that.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    /// <summary>Time to wait before the next background check (also after a failed one).</summary>
    public static TimeSpan NextDelay(DateTimeOffset? lastAttempt, DateTimeOffset now)
    {
        if (lastAttempt is not { } last) return InitialDelay;
        var due = last + Interval - now;
        return due < TimeSpan.Zero ? TimeSpan.Zero : due > Interval ? Interval : due;
    }
}

/// <summary>
/// Looks for updates in the background and downloads them silently. A downloaded update is
/// applied by Velopack at the next start (or when the app is exited / restarted from the tray).
/// Nothing here may block or crash the UI: every failure is logged and otherwise ignored.
/// </summary>
public sealed class UpdateService : IDisposable
{
    private readonly IUpdateClient _client;
    private readonly Action<string, Exception> _report;
    private readonly Func<DateTimeOffset> _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _cts = new();
    private string? _readyVersion;
    private bool _applyScheduled;
    private bool _started;

    public UpdateService(IUpdateClient client, Action<string, Exception>? report = null,
        Func<DateTimeOffset>? clock = null, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _client = client;
        _report = report ?? ErrorReporter.ReportNonFatal;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _delay = delay ?? Task.Delay;
    }

    public static UpdateService CreateDefault() => new(new VelopackUpdateClient());

    public bool IsInstalled
    {
        get
        {
            try { return _client.IsInstalled; }
            catch (Exception ex) { _report("Update: IsInstalled", ex); return false; }
        }
    }

    public string? CurrentVersion
    {
        get
        {
            try { return _client.CurrentVersion; }
            catch (Exception ex) { _report("Update: CurrentVersion", ex); return null; }
        }
    }

    /// <summary>Version of a downloaded update waiting for a restart, or null.</summary>
    public string? ReadyVersion => Volatile.Read(ref _readyVersion);

    /// <summary>Raised (on a worker thread) when an update became ready.</summary>
    public event Action<string>? UpdateReady;

    /// <summary>Starts the periodic background check. Does nothing unless installed.</summary>
    public void StartBackground()
    {
        if (_started || !IsInstalled) return;
        _started = true;
        var ct = _cts.Token;
        _ = Task.Run(async () =>
        {
            DateTimeOffset? last = null;
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await _delay(UpdateSchedule.NextDelay(last, _clock()), ct).ConfigureAwait(false);
                    last = _clock();
                    await CheckNowAsync(ct).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) { /* shutting down */ }
            catch (Exception ex) { _report("Update: background loop", ex); }
        }, ct);
    }

    /// <summary>Checks now; downloads a newer version if there is one. Never throws.</summary>
    public async Task<UpdateCheckResult> CheckNowAsync(CancellationToken ct = default)
    {
        try
        {
            if (!IsInstalled) return new(UpdateCheckStatus.NotInstalled);
            await _gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                var pending = _client.PendingVersion;
                if (pending != null) SetReady(pending);

                var found = await _client.CheckAsync(ct).ConfigureAwait(false);
                if (found == null)
                    return ReadyVersion is { } v ? new(UpdateCheckStatus.Ready, v) : new(UpdateCheckStatus.UpToDate);

                if (found != ReadyVersion)
                {
                    await _client.DownloadAsync(ct).ConfigureAwait(false);
                    SetReady(found);
                }
                return new(UpdateCheckStatus.Ready, found);
            }
            finally { _gate.Release(); }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested || _cts.IsCancellationRequested)
        {
            return new(UpdateCheckStatus.Failed);
        }
        catch (Exception ex)
        {
            // Offline, GitHub rate limit, no release published yet, ...: not the user's problem.
            _report("Update check", ex);
            return new(UpdateCheckStatus.Failed);
        }
    }

    /// <summary>
    /// Arranges for the downloaded update to be applied once this process exits (optionally
    /// starting the app again). Returns false if there is nothing to apply or it failed. The caller
    /// has to shut the app down afterwards. Calling it twice is harmless.
    /// </summary>
    public bool TryScheduleApply(bool restart)
    {
        if (ReadyVersion == null) return false;
        if (_applyScheduled) return true;
        try
        {
            _client.ScheduleApplyAfterExit(restart);
            _applyScheduled = true;
            return true;
        }
        catch (Exception ex)
        {
            _report("Update: apply", ex);
            return false;
        }
    }

    private void SetReady(string version)
    {
        if (Interlocked.Exchange(ref _readyVersion, version) == version) return;
        try { UpdateReady?.Invoke(version); }
        catch (Exception ex) { _report("Update: UpdateReady handler", ex); }
    }

    public void Dispose()
    {
        try { _cts.Cancel(); } catch (ObjectDisposedException) { }
    }
}
