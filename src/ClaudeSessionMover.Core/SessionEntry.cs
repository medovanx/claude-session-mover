namespace ClaudeSessionMover.Core;

/// <summary>One local_&lt;guid&gt;.json session pointer file, with the fields the UI needs.</summary>
public sealed record SessionEntry(
    string FilePath,
    string FileName,
    string CliSessionId,
    string Title,
    string Cwd,
    string? Model,
    bool IsArchived,
    DateTimeOffset? LastActivity,
    long SizeBytes)
{
    public static readonly string FilePrefix = "local_";
}
