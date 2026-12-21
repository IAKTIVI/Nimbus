using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Nimbus.Core;

namespace Nimbus.Roblox;

/// <summary>The channel the user picked needs a Roblox account with access, or doesn't exist (anymore).</summary>
internal sealed class ChannelUnavailableException(string channel) : Exception($"Roblox doesn't offer channel '{channel}'");

/// <summary>
/// Keeps Roblox on the release channel picked in Nimbus (LIVE by default). Roblox moves some players to test channels
/// and remembers that in the registry, where every Roblox client on the PC (also the one Nimbus installed) picks it up.
/// </summary>
internal static partial class ReleaseChannel
{
    private const string LogIdent = "Channel";
    internal const string DefaultKey = @"Software\ROBLOX Corporation\Environments\RobloxPlayer\Channel";
    private const string ValueName = "www.roblox.com";

    /// <summary>LIVE, the normal release everyone gets.</summary>
    public const string Live = "";

    [GeneratedRegex("^[a-z0-9]{1,100}$")]
    private static partial Regex NameRegex();

    /// <summary>What the user typed as a channel name ("LIVE" and "production" are the same one); null if it can't be one.</summary>
    public static string? Parse(string? text)
    {
        string name = (text ?? "").Trim().ToLowerInvariant();
        if (name is "" or "live" or "production")
            return Live;

        return NameRegex().IsMatch(name) ? name : null;
    }

    /// <summary>Tells Roblox which channel it's on. An empty value is how Roblox itself writes LIVE. Never blocks the launch.</summary>
    public static void Use(string channel, string keyPath = DefaultKey)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            string before = key.GetValue(ValueName) as string ?? "";
            if (before != channel)
                Logger.Info(LogIdent, $"Roblox was set to channel '{Display(before)}', now '{Display(channel)}'");
            key.SetValue(ValueName, channel);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Logger.Warn(LogIdent, $"Couldn't set the channel: {ex.Message}");
        }
    }

    /// <summary>
    /// Roblox's own copy starts with Windows and waits in the tray. A new client would hand its game over to it
    /// and quit, so the game would run on that copy's channel. Clients with a window are never touched, and
    /// neither are ones inside <paramref name="keepFolder"/>.
    /// </summary>
    public static async Task CloseHiddenRobloxAsync(string keepFolder, CancellationToken ct)
    {
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(RobloxDeployment.PlayerExe)))
        {
            using (process)
            {
                try
                {
                    string? exe = process.MainModule?.FileName;
                    if (!ShouldClose(exe, keepFolder, process.MainWindowHandle != 0, DateTime.Now - process.StartTime))
                        continue;

                    process.Kill();
                    await process.WaitForExitAsync(ct).WaitAsync(TimeSpan.FromSeconds(5), ct);
                    Logger.Info(LogIdent, $"Closed another Roblox waiting in the tray ({exe})");
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or TimeoutException)
                {
                    Logger.Warn(LogIdent, $"Couldn't close the Roblox in the tray: {ex.Message}");
                }
            }
        }
    }

    /// <summary>A client that just started may not have its window yet, so young ones are left alone.</summary>
    internal static bool ShouldClose(string? exe, string keepFolder, bool hasWindow, TimeSpan age) =>
        exe is not null && !hasWindow && age > TimeSpan.FromSeconds(30) &&
        !exe.StartsWith(keepFolder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);

    public static string Display(string channel) => channel.Length == 0 ? "LIVE" : channel;
}
