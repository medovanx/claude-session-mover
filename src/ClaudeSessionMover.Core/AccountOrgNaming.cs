namespace ClaudeSessionMover.Core;

/// <summary>
/// Default, human-friendly names for account/org folders when the person hasn't
/// renamed one yet in an <see cref="AccountLabelStore"/> — "Account 1", "Account 2 – Org 2",
/// stable across runs because it's ordered by the folder names themselves, never raw GUIDs.
/// </summary>
public static class AccountOrgNaming
{
    public static IReadOnlyDictionary<AccountOrg, string> DefaultNames(IReadOnlyList<AccountOrg> accountOrgs)
    {
        var result = new Dictionary<AccountOrg, string>();

        var accountIds = accountOrgs.Select(a => a.AccountId).Distinct().OrderBy(id => id, StringComparer.Ordinal).ToList();
        var accountIndex = accountIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i + 1);

        foreach (var group in accountOrgs.GroupBy(a => a.AccountId))
        {
            var accountName = $"Account {accountIndex[group.Key]}";
            var orgs = group.OrderBy(a => a.OrgId, StringComparer.Ordinal).ToList();

            if (orgs.Count == 1)
            {
                result[orgs[0]] = accountName;
            }
            else
            {
                for (int i = 0; i < orgs.Count; i++)
                    result[orgs[i]] = $"{accountName} – Org {i + 1}";
            }
        }

        return result;
    }

    /// <summary>
    /// A better default than "Account N": the project folder its sessions work in most often,
    /// e.g. "MTA Conquer" for an account whose sessions mostly sit in "Q:\MTA Conquer". Returns
    /// null when there's nothing to go on (no sessions, or every one has an empty cwd).
    /// </summary>
    public static string? SuggestNameFromSessions(IReadOnlyList<SessionEntry> sessions)
    {
        var withFolder = sessions
            .Where(s => !string.IsNullOrWhiteSpace(s.Cwd))
            .Select(s => (Leaf: LeafName(s.Cwd), s.LastActivity))
            .Where(x => !string.IsNullOrEmpty(x.Leaf))
            .ToList();

        if (withFolder.Count == 0)
            return null;

        return withFolder
            .GroupBy(x => x.Leaf, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Max(x => x.LastActivity ?? DateTimeOffset.MinValue))
            .First()
            .Key;
    }

    static string LeafName(string path)
    {
        var trimmed = path.TrimEnd('\\', '/');
        var leaf = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(leaf) ? trimmed : leaf;
    }
}
