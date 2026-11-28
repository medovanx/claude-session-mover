using ClaudeSessionMover.Core;

namespace ClaudeSessionMover.Core.Tests;

public class SessionRepositoryTests : IDisposable
{
    readonly string _root;

    public SessionRepositoryTests()
    {
        _root = Directory.CreateTempSubdirectory("csm-tests-").FullName;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    AccountOrg MakeAccountOrg(string account, string org)
    {
        var path = Path.Combine(_root, account, org);
        Directory.CreateDirectory(path);
        return new AccountOrg(account, org, path);
    }

    static void WriteSession(AccountOrg ao, string sessionId, string title, bool archived = false, long lastActivityMs = 1_700_000_000_000)
    {
        var json = $$"""
        {
          "sessionId": "local_{{sessionId}}",
          "cliSessionId": "{{sessionId}}",
          "cwd": "C:\\Projects\\Demo",
          "title": "{{title}}",
          "model": "claude-opus-5-5",
          "isArchived": {{(archived ? "true" : "false")}},
          "createdAt": 1700000000000,
          "lastActivityAt": {{lastActivityMs}}
        }
        """;
        File.WriteAllText(Path.Combine(ao.Path, $"local_{sessionId}.json"), json);
    }

    [Fact]
    public void Lists_account_orgs_found_on_disk()
    {
        MakeAccountOrg("acct-a", "org-1");
        MakeAccountOrg("acct-b", "org-2");

        var repo = new SessionRepository(_root);
        var found = repo.ListAccountOrgs();

        Assert.Equal(2, found.Count);
        Assert.Contains(found, a => a is { AccountId: "acct-a", OrgId: "org-1" });
        Assert.Contains(found, a => a is { AccountId: "acct-b", OrgId: "org-2" });
    }

    [Fact]
    public void Lists_sessions_newest_first()
    {
        var ao = MakeAccountOrg("acct-a", "org-1");
        WriteSession(ao, "11111111-1111-1111-1111-111111111111", "Older", lastActivityMs: 1_700_000_000_000);
        WriteSession(ao, "22222222-2222-2222-2222-222222222222", "Newer", lastActivityMs: 1_800_000_000_000);

        var repo = new SessionRepository(_root);
        var sessions = repo.ListSessions(ao);

        Assert.Equal(2, sessions.Count);
        Assert.Equal("Newer", sessions[0].Title);
        Assert.Equal("Older", sessions[1].Title);
    }

    [Fact]
    public void Finds_a_session_by_id_across_every_account_org()
    {
        var a = MakeAccountOrg("acct-a", "org-1");
        var b = MakeAccountOrg("acct-b", "org-2");
        WriteSession(a, "33333333-3333-3333-3333-333333333333", "Target session");

        var repo = new SessionRepository(_root);
        var matches = repo.FindSession("33333333-3333-3333-3333-333333333333");

        var match = Assert.Single(matches);
        Assert.Equal(a.AccountId, match.AccountOrg.AccountId);
        Assert.Equal("Target session", match.Session.Title);

        var noMatches = repo.FindSession("44444444-4444-4444-4444-444444444444");
        Assert.Empty(noMatches);
        _ = b; // just to establish a second, unrelated account/org exists
    }

    [Fact]
    public void Copies_a_session_into_another_account_org_without_touching_the_source()
    {
        var source = MakeAccountOrg("acct-a", "org-1");
        var dest = MakeAccountOrg("acct-b", "org-2");
        WriteSession(source, "55555555-5555-5555-5555-555555555555", "Movable session");

        var repo = new SessionRepository(_root);
        var session = repo.ListSessions(source)[0];

        var outcome = repo.CopySession(session, dest);

        Assert.Equal(CopyOutcome.Copied, outcome);
        Assert.True(File.Exists(Path.Combine(dest.Path, session.FileName)));
        Assert.True(File.Exists(session.FilePath), "the source file must still exist");
    }

    [Fact]
    public void Refuses_to_overwrite_an_existing_destination_session_unless_asked()
    {
        var source = MakeAccountOrg("acct-a", "org-1");
        var dest = MakeAccountOrg("acct-b", "org-2");
        WriteSession(source, "66666666-6666-6666-6666-666666666666", "Session v1");
        WriteSession(dest, "66666666-6666-6666-6666-666666666666", "Already there");

        var repo = new SessionRepository(_root);
        var session = repo.ListSessions(source)[0];

        var blocked = repo.CopySession(session, dest);
        Assert.Equal(CopyOutcome.AlreadyExists, blocked);

        var forced = repo.CopySession(session, dest, overwrite: true);
        Assert.Equal(CopyOutcome.Copied, forced);
    }

    [Fact]
    public void Deletes_an_empty_account_org_and_its_now_empty_parent()
    {
        var ao = MakeAccountOrg("acct-a", "org-1");
        var repo = new SessionRepository(_root);

        var outcome = repo.DeleteEmptyAccountOrg(ao);

        Assert.Equal(DeleteOutcome.Deleted, outcome);
        Assert.False(Directory.Exists(ao.Path));
        Assert.False(Directory.Exists(Path.Combine(_root, "acct-a")), "the account folder should go too once its last org is gone");
    }

    [Fact]
    public void Keeps_the_account_folder_when_a_sibling_org_still_exists()
    {
        var keep = MakeAccountOrg("acct-a", "org-keep");
        var remove = MakeAccountOrg("acct-a", "org-remove");
        var repo = new SessionRepository(_root);

        repo.DeleteEmptyAccountOrg(remove);

        Assert.True(Directory.Exists(Path.Combine(_root, "acct-a")));
        Assert.True(Directory.Exists(keep.Path));
    }

    [Fact]
    public void Refuses_to_delete_an_account_org_that_still_has_sessions()
    {
        var ao = MakeAccountOrg("acct-a", "org-1");
        WriteSession(ao, "77777777-7777-7777-7777-777777777777", "Still here");
        var repo = new SessionRepository(_root);

        var outcome = repo.DeleteEmptyAccountOrg(ao);

        Assert.Equal(DeleteOutcome.NotEmpty, outcome);
        Assert.True(Directory.Exists(ao.Path));
    }

    [Fact]
    public void Deletes_a_session_and_leaves_a_tombstone_like_claude_desktop_does()
    {
        var ao = MakeAccountOrg("acct-a", "org-1");
        WriteSession(ao, "88888888-8888-8888-8888-888888888888", "Goodbye");
        var repo = new SessionRepository(_root);
        var session = repo.ListSessions(ao)[0];

        var deleted = repo.DeleteSession(ao, session);

        Assert.True(deleted);
        Assert.False(File.Exists(session.FilePath));
        var tombstone = Path.Combine(ao.Path, "deleted_88888888-8888-8888-8888-888888888888");
        Assert.True(File.Exists(tombstone));
        Assert.True(long.Parse(File.ReadAllText(tombstone)) > 0);
    }

    [Fact]
    public void Deleting_a_session_twice_reports_the_second_attempt_as_already_gone()
    {
        var ao = MakeAccountOrg("acct-a", "org-1");
        WriteSession(ao, "99999999-9999-9999-9999-999999999999", "Once");
        var repo = new SessionRepository(_root);
        var session = repo.ListSessions(ao)[0];

        Assert.True(repo.DeleteSession(ao, session));
        Assert.False(repo.DeleteSession(ao, session));
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(999, "999 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(2560, "2.5 KB")]
    [InlineData(1024 * 1024, "1 MB")]
    [InlineData(5_242_880, "5 MB")]
    public void Formats_a_sessions_size_for_display(long bytes, string expected)
    {
        var entry = new SessionEntry(FilePath: "", FileName: "", CliSessionId: "x", Title: "", Cwd: "",
            Model: null, IsArchived: false, LastActivity: null, SizeBytes: bytes);

        Assert.Equal(expected, entry.FormattedSize);
    }
}
