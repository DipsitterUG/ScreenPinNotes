using System.Net.Http;
using System.IO;
using System.Text.Json;
using ScreenPinNotes.Services;

namespace ScreenPinNotes.Tests;

public class UpdateTests
{
    private sealed class FakeClient : IUpdateClient
    {
        public bool Installed = true;
        public string? Current = "1.0.0";
        public string? Pending;
        public string? Latest;
        public Exception? CheckError;
        public int Checks, Downloads, Applies;
        public bool? LastRestart;

        public bool IsInstalled => Installed;
        public string? CurrentVersion => Installed ? Current : null;
        public string? PendingVersion => Pending;
        public Task<string?> CheckAsync(CancellationToken ct)
        {
            Checks++;
            if (CheckError != null) throw CheckError;
            return Task.FromResult(Latest);
        }
        public Task DownloadAsync(CancellationToken ct) { Downloads++; return Task.CompletedTask; }
        public void ScheduleApplyAfterExit(bool restart) { Applies++; LastRestart = restart; }
    }

    private static UpdateService Service(FakeClient c, List<string>? log = null)
        => new(c, (op, _) => log?.Add(op));

    [Fact]
    public async Task NotInstalled_DoesNothing()
    {
        var c = new FakeClient { Installed = false, Latest = "2.0.0" };
        var s = Service(c);
        Assert.Equal(UpdateCheckStatus.NotInstalled, (await s.CheckNowAsync()).Status);
        s.StartBackground();
        Assert.Equal(0, c.Checks);
        Assert.False(s.TryScheduleApply(false));
    }

    [Fact]
    public async Task NewerVersion_IsDownloadedAndReady()
    {
        var c = new FakeClient { Latest = "1.1.0" };
        var s = Service(c);
        string? raised = null;
        s.UpdateReady += v => raised = v;

        var r = await s.CheckNowAsync();
        Assert.Equal(new UpdateCheckResult(UpdateCheckStatus.Ready, "1.1.0"), r);
        Assert.Equal("1.1.0", s.ReadyVersion);
        Assert.Equal("1.1.0", raised);
        Assert.Equal(1, c.Downloads);

        // The same update is not downloaded again.
        await s.CheckNowAsync();
        Assert.Equal(1, c.Downloads);
    }

    [Fact]
    public async Task NoNewerVersion_IsUpToDate()
    {
        var s = Service(new FakeClient());
        Assert.Equal(UpdateCheckStatus.UpToDate, (await s.CheckNowAsync()).Status);
        Assert.Null(s.ReadyVersion);
    }

    [Fact]
    public async Task AlreadyDownloadedUpdate_CountsAsReady()
    {
        var s = Service(new FakeClient { Pending = "1.2.0" });
        var r = await s.CheckNowAsync();
        Assert.Equal(new UpdateCheckResult(UpdateCheckStatus.Ready, "1.2.0"), r);
    }

    [Fact]
    public async Task Errors_AreLoggedAndSwallowed()
    {
        var log = new List<string>();
        var s = Service(new FakeClient { CheckError = new HttpRequestException("rate limit") }, log);
        Assert.Equal(UpdateCheckStatus.Failed, (await s.CheckNowAsync()).Status);
        Assert.Single(log);
    }

    [Fact]
    public async Task ScheduleApply_NeedsReadyUpdate_AndIsIdempotent()
    {
        var c = new FakeClient { Latest = "1.1.0" };
        var s = Service(c);
        Assert.False(s.TryScheduleApply(true));
        await s.CheckNowAsync();
        Assert.True(s.TryScheduleApply(true));
        Assert.True(s.TryScheduleApply(false));
        Assert.Equal(1, c.Applies);
        Assert.True(c.LastRestart);
    }

    [Fact]
    public void Schedule_FirstCheckIsShortlyAfterStart_ThenEverySixHours()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Equal(UpdateSchedule.InitialDelay, UpdateSchedule.NextDelay(null, now));
        Assert.Equal(TimeSpan.FromHours(6), UpdateSchedule.NextDelay(now, now));
        Assert.Equal(TimeSpan.FromHours(5), UpdateSchedule.NextDelay(now - TimeSpan.FromHours(1), now));
        Assert.Equal(TimeSpan.Zero, UpdateSchedule.NextDelay(now - TimeSpan.FromHours(7), now));
        // A clock that jumped back never makes us wait longer than one interval.
        Assert.Equal(TimeSpan.FromHours(6), UpdateSchedule.NextDelay(now + TimeSpan.FromDays(1), now));
    }

    [Fact]
    public async Task Background_ChecksAfterDelay_ThenRepeats()
    {
        var c = new FakeClient();
        var delays = new List<TimeSpan>();
        var twoChecks = new TaskCompletionSource();
        var s = new UpdateService(c, null, null, (d, ct) =>
        {
            delays.Add(d);
            if (c.Checks >= 1) twoChecks.TrySetResult();
            return delays.Count > 3 ? Task.Delay(Timeout.Infinite, ct) : Task.CompletedTask;
        });
        s.StartBackground();
        await twoChecks.Task.WaitAsync(TimeSpan.FromSeconds(10));
        s.Dispose();
        Assert.Equal(UpdateSchedule.InitialDelay, delays[0]);
        Assert.True(delays[1] > TimeSpan.FromHours(5));
    }

    [Theory]
    [InlineData(new string[0], null, null, null)]
    [InlineData(new[] { "--version-file", "v.txt" }, "v.txt", null, null)]
    [InlineData(new[] { "--selftest-update=r.json" }, null, "r.json", null)]
    [InlineData(new[] { "x.md", "--SELFTEST-UPDATE", "r.json", "--other" }, null, "r.json", null)]
    public void CommandLine_Parses(string[] args, string? version, string? selftest, string? error)
    {
        var o = CommandLineOptions.Parse(args);
        Assert.Equal(version, o.VersionFile);
        Assert.Equal(selftest, o.SelfTestUpdateFile);
        Assert.Equal(error, o.Error);
        Assert.Equal(version != null || selftest != null, o.IsHeadless);
    }

    [Fact]
    public void CommandLine_MissingValue_IsAnError()
    {
        var o = CommandLineOptions.Parse(["--selftest-update"]);
        Assert.NotNull(o.Error);
        Assert.True(o.IsHeadless);
        Assert.NotNull(CommandLineOptions.Parse(["--version-file", "--selftest-update", "a"]).Error);
    }

    [Theory]
    [InlineData("0.2.18+abc123", "0.2.18")]
    [InlineData("1.0.0-beta.1+x", "1.0.0-beta.1")]
    [InlineData("0.2.18", "0.2.18")]
    [InlineData(null, "0.2.17")]
    public void AppVersion_DropsBuildMetadata(string? informational, string expected)
        => Assert.Equal(expected, AppVersion.Normalize(informational, new Version(0, 2, 17, 0)));

    [Fact]
    public void AppVersion_PrefersInstalledVersion()
    {
        Assert.Equal("3.1.4", AppVersion.Resolve("3.1.4"));
        Assert.Equal(AppVersion.FromAssembly(), AppVersion.Resolve(null));
    }

    private static string Temp() => Path.Combine(Path.GetTempPath(), "spn-update-" + Guid.NewGuid().ToString("N"), "out.json");

    [Fact]
    public async Task SelfTest_UpdateFound_DownloadsAndSchedulesApplyWithoutRestart()
    {
        var c = new FakeClient { Latest = "1.1.0" };
        var file = Temp();
        Assert.Equal(0, await UpdateSelfTest.RunAsync(file, c));
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var r = doc.RootElement;
        Assert.True(r.GetProperty("installed").GetBoolean());
        Assert.Equal("1.0.0", r.GetProperty("currentVersion").GetString());
        Assert.Equal("1.1.0", r.GetProperty("foundVersion").GetString());
        Assert.True(r.GetProperty("downloaded").GetBoolean());
        Assert.True(r.GetProperty("applied").GetBoolean());
        Assert.Equal(JsonValueKind.Null, r.GetProperty("error").ValueKind);
        Assert.False(c.LastRestart);
    }

    [Fact]
    public async Task SelfTest_NoUpdate_IsSuccess()
    {
        var file = Temp();
        Assert.Equal(0, await UpdateSelfTest.RunAsync(file, new FakeClient()));
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("foundVersion").ValueKind);
        Assert.False(doc.RootElement.GetProperty("applied").GetBoolean());
    }

    [Fact]
    public async Task SelfTest_NotInstalled_ExitsWith2()
    {
        var file = Temp();
        Assert.Equal(Program.ExitNotInstalled, await UpdateSelfTest.RunAsync(file, new FakeClient { Installed = false }));
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        Assert.False(doc.RootElement.GetProperty("installed").GetBoolean());
        Assert.NotNull(doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task SelfTest_Error_ExitsNonZeroAndReports()
    {
        var file = Temp();
        var code = await UpdateSelfTest.RunAsync(file, new FakeClient { CheckError = new InvalidOperationException("boom") });
        Assert.Equal(Program.ExitError, code);
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        Assert.Equal("boom", doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public void VersionFile_ContainsInstalledVersion()
    {
        var file = Temp();
        Assert.Equal(0, UpdateSelfTest.WriteVersionFile(file, new FakeClient { Current = "9.8.7" }));
        Assert.Equal("9.8.7", File.ReadAllText(file).Trim());
    }
}
