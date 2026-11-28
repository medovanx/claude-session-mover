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
}
