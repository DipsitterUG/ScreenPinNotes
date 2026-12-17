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

namespace ScreenPinNotes;

/// <summary>
/// Command-line arguments the app understands itself (everything else is ignored;
/// Velopack's own --veloapp-* hooks are consumed by VelopackApp.Run before this runs).
///
///   --version-file <path>
///       Headless. Writes the current version (e.g. "0.2.18", plain text, one line) to
///       the file and exits with code 0. Used by CI to check which version is installed.
///
///   --selftest-update <resultFile.json>
///       Headless, opens no window and does not touch the single-instance mutex.
///       Checks the real update feed, downloads any update and schedules it to be
///       applied WITHOUT restarting (the Velopack updater applies it right after this
///       process exits). Writes JSON
///       { "installed", "currentVersion", "foundVersion", "downloaded", "applied", "error" }
///       to the file. Exit codes: 0 ok (also when there is no newer version),
///       1 error (see "error"), 2 not installed (dev run / portable zip),
///       3 bad arguments.
///
/// Both options also accept the --name=value form.
/// </summary>
public sealed record CommandLineOptions(string? VersionFile, string? SelfTestUpdateFile, string? Error)
{
    public const string VersionFileOption = "--version-file";
    public const string SelfTestUpdateOption = "--selftest-update";

    /// <summary>True when the app must run without UI (and without the single-instance logic).</summary>
    public bool IsHeadless => Error != null || VersionFile != null || SelfTestUpdateFile != null;

    public static CommandLineOptions Parse(IReadOnlyList<string> args)
    {
        string? versionFile = null, selfTest = null, error = null;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            var eq = arg.IndexOf('=');
            var name = eq > 0 ? arg[..eq] : arg;
            if (!name.Equals(VersionFileOption, StringComparison.OrdinalIgnoreCase) &&
                !name.Equals(SelfTestUpdateOption, StringComparison.OrdinalIgnoreCase))
                continue;

            string? value = null;
            if (eq > 0) value = arg[(eq + 1)..];
            else if (i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal)) value = args[++i];

            if (string.IsNullOrWhiteSpace(value))
            {
                error = $"{name} needs a file path";
                continue;
            }
            if (name.Equals(VersionFileOption, StringComparison.OrdinalIgnoreCase)) versionFile = value;
            else selfTest = value;
        }
        return new CommandLineOptions(versionFile, selfTest, error);
    }
}
