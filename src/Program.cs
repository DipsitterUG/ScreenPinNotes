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
using ScreenPinNotes.Services;

namespace ScreenPinNotes;

public static class Program
{
    public const int ExitOk = 0, ExitError = 1, ExitNotInstalled = 2, ExitBadArguments = 3;

    [STAThread]
    public static int Main(string[] args)
    {
        var options = CommandLineOptions.Parse(args);

        // Must run before anything else (WPF included): Velopack uses it to handle its own
        // install/update/uninstall hooks. In the headless modes a downloaded update must NOT be
        // applied at startup, otherwise the process would be replaced before it can report.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(!options.IsHeadless)
            .OnBeforeUninstallFastCallback(_ => RemoveAutostart())
            .Run();

        if (options.Error != null)
        {
            Console.Error.WriteLine(options.Error);
            return ExitBadArguments;
        }
        if (options.VersionFile != null)
            return UpdateSelfTest.WriteVersionFile(options.VersionFile, new VelopackUpdateClient());
        if (options.SelfTestUpdateFile != null)
            return UpdateSelfTest.RunAsync(options.SelfTestUpdateFile,
                    // Optional token only in this headless CI mode, against the GitHub rate limit.
                    new VelopackUpdateClient(Environment.GetEnvironmentVariable("SCREENPINNOTES_GITHUB_TOKEN")))
                .GetAwaiter().GetResult();

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }

    // The "start with Windows" registry value would otherwise outlive an uninstall.
    private static void RemoveAutostart()
    {
        try { StartupService.Unregister(); }
        catch { /* the uninstaller must not fail because of this */ }
    }
}
