using System.Windows;
using System.Windows.Controls;
using ClaudeSessionMover.Core;

namespace ClaudeSessionMover;

/// <summary>
/// Copies a Claude Desktop Code-tab session's pointer file from one account/org folder to
/// another, so the session shows up in a different account's sidebar.
/// </summary>
public partial class MainWindow : Window
{
    readonly AccountLabelStore _labelStore = new();
    readonly ContextMenu _tabMenu = new();

    IReadOnlyList<string> _roots = [];
    SessionRepository? _repo;
    IReadOnlyList<AccountOrg> _accountOrgs = [];

    public MainWindow()
    {
        InitializeComponent();

        var renameItem = new MenuItem { Header = "Rename this account/org…" };
        renameItem.Click += (_, _) => RenameSelectedTab();
        var deleteItem = new MenuItem { Header = "Delete this account/org (if empty)…" };
        deleteItem.Click += (_, _) => DeleteSelectedTab();
        _tabMenu.Items.Add(renameItem);
        _tabMenu.Items.Add(deleteItem);

        RootCombo.SelectionChanged += (_, _) => LoadAccountOrgs();
        AccountTabs.SelectionChanged += (_, _) => LoadSessions();
        RefreshButton.Click += (_, _) => { LoadAccountOrgs(); SetStatus("Refreshed."); };
        CopyButton.Click += (_, _) => CopySelectedSessions();
        DeleteSessionButton.Click += (_, _) => DeleteSelectedSessions();

        LoadRoots();
    }

    void LoadRoots()
    {
        _roots = ClaudeDataLocator.FindSessionRoots();
        RootCombo.ItemsSource = _roots;

        if (_roots.Count == 0)
        {
            SetStatus("No Claude Desktop data folder found under %LocalAppData%\\Claude-Data.");
            return;
        }

        RootCombo.SelectedIndex = 0;
    }

    void LoadAccountOrgs()
    {
        var previousSource = (SelectedTabItem()?.Tag as AccountOrgItem)?.AccountOrg;
        var previousDest = (DestCombo.SelectedItem as AccountOrgItem)?.AccountOrg;

        AccountTabs.Items.Clear();
        DestCombo.ItemsSource = null;
        SessionsGrid.ItemsSource = null;

        if (RootCombo.SelectedItem is not string root)
            return;

        _repo = new SessionRepository(root);
        _accountOrgs = _repo.ListAccountOrgs();
        var defaultNames = AccountOrgNaming.DefaultNames(_accountOrgs);
        var destItems = new List<AccountOrgItem>();

        foreach (var ao in _accountOrgs)
        {
            var count = _repo.ListSessions(ao).Count;
            var name = _labelStore.Get(ao) ?? defaultNames[ao];
            var item = new AccountOrgItem(ao, name, count);
            AccountTabs.Items.Add(new TabItem { Header = item.ToString(), Tag = item, ContextMenu = _tabMenu });
            destItems.Add(item);
        }

        DestCombo.ItemsSource = destItems;
        DestCombo.DisplayMemberPath = "";

        SelectTabByAccountOrg(previousSource);
        SelectDestByAccountOrg(destItems, previousDest);
        LoadSessions();

        SetStatus($"{_accountOrgs.Count} account/org folder(s) found.");
    }

    TabItem? SelectedTabItem() => AccountTabs.SelectedItem as TabItem;

    void SelectTabByAccountOrg(AccountOrg? target)
    {
        if (AccountTabs.Items.Count == 0)
            return;

        if (target is not null)
        {
            foreach (TabItem page in AccountTabs.Items)
            {
                if (((AccountOrgItem)page.Tag).AccountOrg == target)
                {
                    AccountTabs.SelectedItem = page;
                    return;
                }
            }
        }

        AccountTabs.SelectedIndex = 0;
    }

    void SelectDestByAccountOrg(List<AccountOrgItem> items, AccountOrg? target)
    {
        if (items.Count == 0)
            return;

        if (target is not null)
        {
            var match = items.FindIndex(i => i.AccountOrg == target);
            if (match >= 0)
            {
                DestCombo.SelectedIndex = match;
                return;
            }
        }

        DestCombo.SelectedIndex = items.Count > 1 ? 1 : 0;
    }

    void RenameSelectedTab()
    {
        if (SelectedTabItem()?.Tag is not AccountOrgItem item)
            return;

        var newName = PromptWindow.Show(this, "Rename account/org",
            "A friendly name for this account/org folder (kept on this computer only):",
            item.Name);

        if (newName is null)
            return;

        _labelStore.Set(item.AccountOrg, newName);
        LoadAccountOrgs();
    }

    void DeleteSelectedTab()
    {
        if (_repo is null || SelectedTabItem()?.Tag is not AccountOrgItem item)
            return;

        if (item.SessionCount > 0)
        {
            SetStatus($"\"{item.Name}\" still has {item.SessionCount} session(s) — only an empty account/org can be deleted.");
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Delete the empty account/org folder \"{item.Name}\"?\n\n{item.AccountOrg.Path}\n\nThis cannot be undone.",
            "Delete account/org", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes)
            return;

        var outcome = _repo.DeleteEmptyAccountOrg(item.AccountOrg);
        if (outcome == DeleteOutcome.Deleted)
        {
            _labelStore.Remove(item.AccountOrg);
            SetStatus($"Deleted \"{item.Name}\".");
        }
        else
        {
            SetStatus($"Could not delete \"{item.Name}\" ({outcome}).");
        }

        LoadAccountOrgs();
    }

    void LoadSessions()
    {
        if (_repo is null || SelectedTabItem()?.Tag is not AccountOrgItem item)
        {
            SessionsGrid.ItemsSource = null;
            return;
        }

        SessionsGrid.ItemsSource = _repo.ListSessions(item.AccountOrg);
    }

    void CopySelectedSessions()
    {
        if (_repo is null)
        {
            SetStatus("Pick a Claude data folder first.");
            return;
        }
        if (DestCombo.SelectedItem is not AccountOrgItem dest)
        {
            SetStatus("Pick a destination account/org first.");
            return;
        }
        if (SelectedTabItem()?.Tag is AccountOrgItem src && src.AccountOrg == dest.AccountOrg)
        {
            SetStatus("Source and destination are the same account/org.");
            return;
        }

        var selected = SelectedSessions();
        if (selected.Count == 0)
        {
            SetStatus("Select one or more sessions to copy first.");
            return;
        }

        int copied = 0, skipped = 0;
        foreach (var session in selected)
        {
            var outcome = _repo.CopySession(session, dest.AccountOrg, OverwriteCheck.IsChecked == true);
            if (outcome == CopyOutcome.Copied)
                copied++;
            else
                skipped++;
        }

        var destName = dest.Name;
        LoadAccountOrgs();
        SetStatus($"Copied {copied} session(s) to {destName}" +
                  (skipped > 0 ? $", {skipped} already present or destination missing." : ". Restart Claude Desktop to see it in the sidebar."));
    }

    void DeleteSelectedSessions()
    {
        if (_repo is null || SelectedTabItem()?.Tag is not AccountOrgItem item)
            return;

        var selected = SelectedSessions();
        if (selected.Count == 0)
        {
            SetStatus("Select one or more sessions to delete first.");
            return;
        }

        var names = selected.Count == 1
            ? $"\"{selected[0].Title}\""
            : $"these {selected.Count} sessions";

        var confirm = MessageBox.Show(this,
            $"Delete {names} from \"{item.Name}\"?\n\nThis removes the session from Claude Desktop's sidebar and cannot be undone.",
            "Delete session", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

        if (confirm != MessageBoxResult.Yes)
            return;

        int deleted = 0;
        foreach (var session in selected)
        {
            if (_repo.DeleteSession(item.AccountOrg, session))
                deleted++;
        }

        var name = item.Name;
        LoadAccountOrgs();
        SetStatus($"Deleted {deleted} session(s) from \"{name}\".");
    }

    List<SessionEntry> SelectedSessions() => [.. SessionsGrid.SelectedItems.Cast<SessionEntry>()];

    void SetStatus(string text) => StatusText.Text = text;

    sealed record AccountOrgItem(AccountOrg AccountOrg, string Name, int SessionCount)
    {
        public override string ToString() => $"{Name}  ({SessionCount})";
    }
}
