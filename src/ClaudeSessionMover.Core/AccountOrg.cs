namespace ClaudeSessionMover.Core;

/// <summary>
/// One account/org folder under a claude-code-sessions root, e.g.
/// "&lt;root&gt;\&lt;accountGuid&gt;\&lt;orgGuid&gt;\". The desktop app's sidebar only shows the
/// sessions sitting under whichever account/org folder matches the current sign-in.
/// </summary>
public sealed record AccountOrg(string AccountId, string OrgId, string Path)
{
    public string Label => $"{Short(AccountId)} / {Short(OrgId)}";

    static string Short(string guid) => guid.Length >= 8 ? guid[..8] : guid;
}
