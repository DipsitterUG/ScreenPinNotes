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

using System.Reflection;

namespace ScreenPinNotes.Services;

/// <summary>The version shown to the user and reported to CI.</summary>
public static class AppVersion
{
    /// <summary>
    /// Version of the running assembly. The release pipeline passes -p:Version=X.Y.Z, which ends up
    /// in AssemblyInformationalVersion (possibly with a "+commit" suffix that is dropped here).
    /// </summary>
    public static string FromAssembly()
    {
        var asm = typeof(AppVersion).Assembly;
        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return Normalize(info, asm.GetName().Version);
    }

    public static string Normalize(string? informationalVersion, Version? assemblyVersion)
    {
        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            var plus = informationalVersion.IndexOf('+');
            var trimmed = (plus >= 0 ? informationalVersion[..plus] : informationalVersion).Trim();
            if (trimmed.Length > 0) return trimmed;
        }
        return assemblyVersion == null
            ? ""
            : $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{Math.Max(assemblyVersion.Build, 0)}";
    }

    /// <summary>The installed (Velopack) version when installed, otherwise the assembly's.</summary>
    public static string Resolve(string? installedVersion)
        => string.IsNullOrWhiteSpace(installedVersion) ? FromAssembly() : installedVersion;
}
