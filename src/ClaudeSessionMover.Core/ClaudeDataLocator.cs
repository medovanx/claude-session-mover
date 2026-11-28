namespace ClaudeSessionMover.Core;

/// <summary>Finds the claude-code-sessions folder(s) the Claude desktop app writes to.</summary>
public static class ClaudeDataLocator
{
    /// <summary>
    /// Claude Desktop keeps one data folder per install under %LocalAppData%\Claude-Data\&lt;profile&gt;\.
    /// Most machines have exactly one profile; this returns every "claude-code-sessions" folder found,
    /// so a machine with more than one install (or a portable copy) still works.
    /// </summary>
    public static IReadOnlyList<string> FindSessionRoots(string? localAppData = null)
    {
        localAppData ??= Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var claudeData = Path.Combine(localAppData, "Claude-Data");
        if (!Directory.Exists(claudeData))
            return [];

        var roots = new List<string>();
        foreach (var profileDir in Directory.EnumerateDirectories(claudeData))
        {
            var sessionsDir = Path.Combine(profileDir, "claude-code-sessions");
            if (Directory.Exists(sessionsDir))
                roots.Add(sessionsDir);
        }
        return roots;
    }
}
