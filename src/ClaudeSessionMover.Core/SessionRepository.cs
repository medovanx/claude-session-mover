using System.Text.Json;

namespace ClaudeSessionMover.Core;

/// <summary>Reads and copies session pointer files under one claude-code-sessions root.</summary>
public sealed class SessionRepository(string sessionsRoot)
{
    public string Root { get; } = sessionsRoot;

    public IReadOnlyList<AccountOrg> ListAccountOrgs()
    {
        var result = new List<AccountOrg>();
        if (!Directory.Exists(Root))
            return result;

        foreach (var accountDir in Directory.EnumerateDirectories(Root))
        {
            var accountId = Path.GetFileName(accountDir);
            foreach (var orgDir in Directory.EnumerateDirectories(accountDir))
            {
                result.Add(new AccountOrg(accountId, Path.GetFileName(orgDir), orgDir));
            }
        }
        return result;
    }

    public IReadOnlyList<SessionEntry> ListSessions(AccountOrg accountOrg)
    {
        var result = new List<SessionEntry>();
        if (!Directory.Exists(accountOrg.Path))
            return result;

        foreach (var file in Directory.EnumerateFiles(accountOrg.Path, $"{SessionEntry.FilePrefix}*.json"))
        {
            if (TryReadSession(file, out var entry))
                result.Add(entry);
        }
        return [.. result.OrderByDescending(s => s.LastActivity)];
    }

    /// <summary>Finds every account/org that already has a session with this cliSessionId (bare guid, with or without the "local_" prefix).</summary>
    public IReadOnlyList<(AccountOrg AccountOrg, SessionEntry Session)> FindSession(string sessionIdOrFileStem, IReadOnlyList<AccountOrg>? accountOrgs = null)
    {
        var stem = NormalizeStem(sessionIdOrFileStem);
        var fileName = $"{SessionEntry.FilePrefix}{stem}.json";
        var matches = new List<(AccountOrg, SessionEntry)>();

        foreach (var ao in accountOrgs ?? ListAccountOrgs())
        {
            var path = Path.Combine(ao.Path, fileName);
            if (File.Exists(path) && TryReadSession(path, out var entry))
                matches.Add((ao, entry));
        }
        return matches;
    }

    /// <summary>Deletes an account/org folder that has no sessions left in it, and its parent account folder too if that was its last org.</summary>
    public DeleteOutcome DeleteEmptyAccountOrg(AccountOrg accountOrg)
    {
        if (!Directory.Exists(accountOrg.Path))
            return DeleteOutcome.NotFound;

        if (ListSessions(accountOrg).Count > 0)
            return DeleteOutcome.NotEmpty;

        Directory.Delete(accountOrg.Path, recursive: true);

        var accountDir = Path.GetDirectoryName(accountOrg.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (accountDir is not null && Directory.Exists(accountDir) && Directory.GetDirectories(accountDir).Length == 0)
            Directory.Delete(accountDir, recursive: true);

        return DeleteOutcome.Deleted;
    }

    /// <summary>
    /// Deletes a session the same way Claude Desktop itself does: remove its local_&lt;id&gt;.json
    /// pointer and leave a "deleted_&lt;id&gt;" tombstone (just a millisecond timestamp) in its place,
    /// so a running Desktop app recognizes it as a real deletion rather than a missing file.
    /// </summary>
    public bool DeleteSession(AccountOrg accountOrg, SessionEntry session)
    {
        if (!File.Exists(session.FilePath))
            return false;

        File.Delete(session.FilePath);

        var tombstone = Path.Combine(accountOrg.Path, $"deleted_{session.CliSessionId}");
        File.WriteAllText(tombstone, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString());
        return true;
    }

    /// <summary>Copies a session's pointer file into another account/org folder. Never touches the source.</summary>
    public CopyOutcome CopySession(SessionEntry session, AccountOrg destination, bool overwrite = false)
    {
        if (!Directory.Exists(destination.Path))
            return CopyOutcome.DestinationMissing;

        var destFile = Path.Combine(destination.Path, session.FileName);
        if (File.Exists(destFile) && !overwrite)
            return CopyOutcome.AlreadyExists;

        File.Copy(session.FilePath, destFile, overwrite: true);
        return CopyOutcome.Copied;
    }

    static string NormalizeStem(string s)
    {
        s = s.Trim();
        if (s.StartsWith(SessionEntry.FilePrefix, StringComparison.OrdinalIgnoreCase))
            s = s[SessionEntry.FilePrefix.Length..];
        if (s.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            s = s[..^5];
        return s;
    }

    static bool TryReadSession(string path, out SessionEntry entry)
    {
        entry = null!;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
            var root = doc.RootElement;

            string cliSessionId = GetString(root, "cliSessionId") ?? Path.GetFileNameWithoutExtension(path);
            string title = GetString(root, "title") ?? "(untitled)";
            string cwd = GetString(root, "cwd") ?? "";
            string? model = GetString(root, "model");
            bool archived = root.TryGetProperty("isArchived", out var a) && a.ValueKind == JsonValueKind.True;
            DateTimeOffset? lastActivity = GetUnixMs(root, "lastActivityAt") ?? GetUnixMs(root, "createdAt");

            entry = new SessionEntry(
                FilePath: path,
                FileName: Path.GetFileName(path),
                CliSessionId: cliSessionId,
                Title: title,
                Cwd: cwd,
                Model: model,
                IsArchived: archived,
                LastActivity: lastActivity,
                SizeBytes: new FileInfo(path).Length);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    static string? GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static DateTimeOffset? GetUnixMs(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var ms)
            ? DateTimeOffset.FromUnixTimeMilliseconds(ms)
            : null;
}

public enum CopyOutcome
{
    Copied,
    AlreadyExists,
    DestinationMissing,
}

public enum DeleteOutcome
{
    Deleted,
    NotEmpty,
    NotFound,
}
