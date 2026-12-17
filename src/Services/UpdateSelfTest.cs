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

using System.IO;
using System.Text;
using System.Text.Json;

namespace ScreenPinNotes.Services;

/// <summary>Headless CI helpers behind --version-file and --selftest-update (see CommandLineOptions).</summary>
public static class UpdateSelfTest
{
    public sealed record Result(
        bool Installed,
        string? CurrentVersion,
        string? FoundVersion,
        bool Downloaded,
        bool Applied,
        string? Error);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static string Serialize(Result result) => JsonSerializer.Serialize(result, JsonOptions);

    public static int WriteVersionFile(string path, IUpdateClient client)
    {
        try
        {
            string? installed = null;
            try { installed = client.CurrentVersion; } catch { /* not installed: fall back */ }
            WriteFile(path, AppVersion.Resolve(installed) + Environment.NewLine);
            return Program.ExitOk;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return Program.ExitError;
        }
    }

    public static async Task<int> RunAsync(string resultFile, IUpdateClient client)
    {
        var installed = false;
        string? current = null, found = null, error = null;
        var downloaded = false;
        var applied = false;
        var exitCode = Program.ExitOk;
        try
        {
            installed = client.IsInstalled;
            current = AppVersion.Resolve(client.CurrentVersion);
            if (!installed)
            {
                error = "Not installed (dev run or portable zip): updates are unavailable.";
                exitCode = Program.ExitNotInstalled;
            }
            else
            {
                found = await client.CheckAsync(CancellationToken.None).ConfigureAwait(false);
                if (found != null)
                {
                    await client.DownloadAsync(CancellationToken.None).ConfigureAwait(false);
                    downloaded = true;
                    // The updater applies the update right after this process exits; no restart.
                    client.ScheduleApplyAfterExit(restart: false);
                    applied = true;
                }
            }
        }
        catch (Exception ex)
        {
            error = ex.Message;
            exitCode = Program.ExitError;
            ErrorReporter.ReportNonFatal("Update selftest", ex);
        }

        try
        {
            WriteFile(resultFile, Serialize(new Result(installed, current, found, downloaded, applied, error)));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return Program.ExitError;
        }
        return exitCode;
    }

    private static void WriteFile(string path, string content)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content, new UTF8Encoding(false));
    }
}
