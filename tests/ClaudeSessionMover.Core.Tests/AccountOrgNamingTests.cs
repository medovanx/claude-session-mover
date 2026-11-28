using ClaudeSessionMover.Core;

namespace ClaudeSessionMover.Core.Tests;

public class AccountOrgNamingTests
{
    [Fact]
    public void Single_org_account_gets_just_an_account_name()
    {
        var a = new AccountOrg("zzz-account", "org-1", @"C:\a");
        var names = AccountOrgNaming.DefaultNames([a]);

        Assert.Equal("Account 1", names[a]);
    }

    [Fact]
    public void Account_with_several_orgs_numbers_them()
    {
        var a1 = new AccountOrg("aaa-account", "org-b", @"C:\a1");
        var a2 = new AccountOrg("aaa-account", "org-a", @"C:\a2");

        var names = AccountOrgNaming.DefaultNames([a1, a2]);

        Assert.Equal("Account 1 \u2013 Org 2", names[a1]);
        Assert.Equal("Account 1 \u2013 Org 1", names[a2]);
    }

    [Fact]
    public void Accounts_are_numbered_in_a_stable_order_regardless_of_input_order()
    {
        var early = new AccountOrg("aaa-account", "org-1", @"C:\a");
        var late = new AccountOrg("zzz-account", "org-1", @"C:\z");

        var namesA = AccountOrgNaming.DefaultNames([late, early]);
        var namesB = AccountOrgNaming.DefaultNames([early, late]);

        Assert.Equal("Account 1", namesA[early]);
        Assert.Equal("Account 2", namesA[late]);
        Assert.Equal(namesA[early], namesB[early]);
        Assert.Equal(namesA[late], namesB[late]);
    }

    static SessionEntry Session(string cwd, long? lastActivityMs = null) =>
        new(FilePath: "", FileName: "", CliSessionId: Guid.NewGuid().ToString(), Title: "", Cwd: cwd,
            Model: null, IsArchived: false,
            LastActivity: lastActivityMs is { } ms ? DateTimeOffset.FromUnixTimeMilliseconds(ms) : null,
            SizeBytes: 0);

    [Fact]
    public void Suggests_the_most_common_project_folder()
    {
        var sessions = new[]
        {
            Session(@"Q:\MTA Conquer"),
            Session(@"Q:\MTA Conquer"),
            Session(@"C:\Users\mo\Desktop"),
        };

        Assert.Equal("MTA Conquer", AccountOrgNaming.SuggestNameFromSessions(sessions));
    }

    [Fact]
    public void Breaks_a_tie_by_whichever_folder_was_used_more_recently()
    {
        var sessions = new[]
        {
            Session(@"Q:\Old Project", lastActivityMs: 1_000),
            Session(@"Q:\New Project", lastActivityMs: 2_000),
        };

        Assert.Equal("New Project", AccountOrgNaming.SuggestNameFromSessions(sessions));
    }

    [Fact]
    public void Returns_null_when_no_session_has_a_usable_folder()
    {
        Assert.Null(AccountOrgNaming.SuggestNameFromSessions([Session("")]));
        Assert.Null(AccountOrgNaming.SuggestNameFromSessions([]));
    }
}
