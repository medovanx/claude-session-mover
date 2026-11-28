using System.Collections;
using ClaudeSessionMover.Core;

namespace ClaudeSessionMover;

/// <summary>
/// Copies a Claude Desktop Code-tab session's pointer file from one account/org folder to
/// another, so the session shows up in a different account's sidebar. Built in code, not the
/// WinForms designer.
/// </summary>
public sealed class MainForm : Form
{
    readonly ComboBox _rootCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    readonly ListBox _sourceList = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    readonly Button _renameButton = new() { Text = "Rename…", AutoSize = true };
    readonly Button _deleteButton = new() { Text = "Delete (if empty)…", AutoSize = true };
    readonly ComboBox _destCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    readonly ListView _sessionsView = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = true,
        HideSelection = false,
    };
    readonly CheckBox _overwriteCheck = new() { Text = "Overwrite if already present at destination", AutoSize = true };
    readonly Button _copyButton = new() { Text = "Copy to destination →", AutoSize = true };
    readonly Button _refreshButton = new() { Text = "Refresh", AutoSize = true };
    readonly Label _statusLabel = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

    readonly AccountLabelStore _labelStore = new();

    IReadOnlyList<string> _roots = [];
    SessionRepository? _repo;
    IReadOnlyList<AccountOrg> _accountOrgs = [];
    List<SessionEntry> _currentSessions = [];
    int _sortColumn = -1;
    bool _sortAscending = true;

    public MainForm()
    {
        Text = "Claude Session Mover";
        MinimumSize = new Size(980, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        BuildLayout();
        WireEvents();
        LoadRoots();
    }

    void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(10),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Row 0: data root picker
        var rootRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        rootRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        rootRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        rootRow.Controls.Add(new Label { Text = "Claude data folder:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 8, 0) }, 0, 0);
        rootRow.Controls.Add(_rootCombo, 1, 0);
        root.Controls.Add(rootRow, 0, 0);

        // Row 1: main split (accounts | sessions)
        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 260 };

        var leftPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
        leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftPanel.Controls.Add(new Label { Text = "Source account / org", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        leftPanel.Controls.Add(_sourceList, 0, 1);
        var leftButtonRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        leftButtonRow.Controls.Add(_renameButton);
        leftButtonRow.Controls.Add(_deleteButton);
        leftPanel.Controls.Add(leftButtonRow, 0, 2);
        split.Panel1.Controls.Add(leftPanel);

        var rightPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightPanel.Controls.Add(new Label { Text = "Sessions in this account / org", AutoSize = true, Font = new Font(Font, FontStyle.Bold) }, 0, 0);
        _sessionsView.Columns.Add("Title", 320);
        _sessionsView.Columns.Add("Folder", 260);
        _sessionsView.Columns.Add("Model", 130);
        _sessionsView.Columns.Add("Last activity", 150);
        _sessionsView.Columns.Add("Archived", 70);
        rightPanel.Controls.Add(_sessionsView, 0, 1);
        split.Panel2.Controls.Add(rightPanel);

        root.Controls.Add(split, 0, 1);

        // Row 2: destination + copy
        var actionRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, AutoSize = true };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actionRow.Controls.Add(new Label { Text = "Destination account / org:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 8, 0) }, 0, 0);
        actionRow.Controls.Add(_destCombo, 1, 0);
        actionRow.Controls.Add(_refreshButton, 2, 0);
        actionRow.Controls.Add(_copyButton, 3, 0);
        root.Controls.Add(actionRow, 0, 2);

        var bottomRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        bottomRow.Controls.Add(_overwriteCheck, 0, 0);
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottomRow.Controls.Add(_statusLabel, 1, 0);
        root.Controls.Add(bottomRow, 0, 3);

        Controls.Add(root);
    }

    void WireEvents()
    {
        _rootCombo.SelectedIndexChanged += (_, _) => LoadAccountOrgs();
        _sourceList.SelectedIndexChanged += (_, _) => LoadSessions();
        _sourceList.DoubleClick += (_, _) => RenameSelected(_sourceList);
        _renameButton.Click += (_, _) => RenameSelected(_sourceList);
        _deleteButton.Click += (_, _) => DeleteSelected();
        _refreshButton.Click += (_, _) => { LoadAccountOrgs(); SetStatus("Refreshed."); };
        _copyButton.Click += (_, _) => CopySelected();
        _sessionsView.ColumnClick += OnSessionsColumnClick;
    }

    void LoadRoots()
    {
        _roots = ClaudeDataLocator.FindSessionRoots();
        _rootCombo.Items.Clear();
        foreach (var r in _roots)
            _rootCombo.Items.Add(r);

        if (_roots.Count == 0)
        {
            SetStatus("No Claude Desktop data folder found under %LocalAppData%\\Claude-Data.");
            return;
        }

        _rootCombo.SelectedIndex = 0;
    }

    void LoadAccountOrgs()
    {
        // Remember the current selections by identity, so a refresh doesn't silently jump elsewhere.
        var previousSource = (_sourceList.SelectedItem as AccountOrgItem)?.AccountOrg;
        var previousDest = (_destCombo.SelectedItem as AccountOrgItem)?.AccountOrg;

        _sourceList.Items.Clear();
        _destCombo.Items.Clear();
        _sessionsView.Items.Clear();
        _currentSessions.Clear();

        if (_rootCombo.SelectedItem is not string root)
            return;

        _repo = new SessionRepository(root);
        _accountOrgs = _repo.ListAccountOrgs();
        var defaultNames = AccountOrgNaming.DefaultNames(_accountOrgs);

        foreach (var ao in _accountOrgs)
        {
            var count = _repo.ListSessions(ao).Count;
            var name = _labelStore.Get(ao) ?? defaultNames[ao];
            _sourceList.Items.Add(new AccountOrgItem(ao, name, count));
            _destCombo.Items.Add(new AccountOrgItem(ao, name, count));
        }

        SelectByAccountOrg(_sourceList.Items, i => _sourceList.SelectedIndex = i, previousSource, fallbackIndex: 0);
        SelectByAccountOrg(_destCombo.Items, i => _destCombo.SelectedIndex = i, previousDest, fallbackIndex: _destCombo.Items.Count > 1 ? 1 : 0);

        SetStatus($"{_accountOrgs.Count} account/org folder(s) found.");
    }

    static void SelectByAccountOrg(System.Collections.IList items, Action<int> setSelectedIndex, AccountOrg? target, int fallbackIndex)
    {
        if (items.Count == 0)
            return;

        if (target is not null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (((AccountOrgItem)items[i]!).AccountOrg == target)
                {
                    setSelectedIndex(i);
                    return;
                }
            }
        }

        if (fallbackIndex < items.Count)
            setSelectedIndex(fallbackIndex);
    }

    void RenameSelected(ListBox sourceList)
    {
        if (sourceList.SelectedItem is not AccountOrgItem item)
            return;

        var newName = PromptDialog.Show(this, "Rename account/org",
            "A friendly name for this account/org folder (kept on this computer only):",
            item.Name);

        if (newName is null)
            return;

        _labelStore.Set(item.AccountOrg, newName);
        LoadAccountOrgs();
    }

    void DeleteSelected()
    {
        if (_repo is null || _sourceList.SelectedItem is not AccountOrgItem item)
            return;

        if (item.SessionCount > 0)
        {
            SetStatus($"\"{item.Name}\" still has {item.SessionCount} session(s) — only an empty account/org can be deleted.");
            return;
        }

        var confirm = MessageBox.Show(this,
            $"Delete the empty account/org folder \"{item.Name}\"?\n\n{item.AccountOrg.Path}\n\nThis cannot be undone.",
            "Delete account/org", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes)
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
        _sessionsView.Items.Clear();
        _currentSessions.Clear();

        if (_repo is null || _sourceList.SelectedItem is not AccountOrgItem item)
            return;

        _currentSessions = [.. _repo.ListSessions(item.AccountOrg)];
        foreach (var s in _currentSessions)
        {
            var lvi = new ListViewItem(s.Title)
            {
                Tag = s,
            };
            lvi.SubItems.Add(s.Cwd);
            lvi.SubItems.Add(s.Model ?? "");
            lvi.SubItems.Add(s.LastActivity?.LocalDateTime.ToString("g") ?? "");
            lvi.SubItems.Add(s.IsArchived ? "Yes" : "");
            _sessionsView.Items.Add(lvi);
        }

        _sortColumn = -1;
        _sessionsView.ListViewItemSorter = null;
    }

    void OnSessionsColumnClick(object? sender, ColumnClickEventArgs e)
    {
        if (e.Column == _sortColumn)
            _sortAscending = !_sortAscending;
        else
        {
            _sortColumn = e.Column;
            _sortAscending = true;
        }

        _sessionsView.ListViewItemSorter = new SessionListViewComparer(_sortColumn, _sortAscending);
        _sessionsView.Sort();
    }

    /// <summary>Sorts the sessions ListView by the clicked column, typed by the underlying <see cref="SessionEntry"/> rather than its displayed text.</summary>
    sealed class SessionListViewComparer(int column, bool ascending) : IComparer
    {
        public int Compare(object? x, object? y)
        {
            var a = (SessionEntry)((ListViewItem)x!).Tag!;
            var b = (SessionEntry)((ListViewItem)y!).Tag!;

            int result = column switch
            {
                0 => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase),
                1 => string.Compare(a.Cwd, b.Cwd, StringComparison.OrdinalIgnoreCase),
                2 => string.Compare(a.Model, b.Model, StringComparison.OrdinalIgnoreCase),
                3 => Comparer<DateTimeOffset>.Default.Compare(a.LastActivity ?? DateTimeOffset.MinValue, b.LastActivity ?? DateTimeOffset.MinValue),
                4 => a.IsArchived.CompareTo(b.IsArchived),
                _ => 0,
            };

            return ascending ? result : -result;
        }
    }

    void CopySelected()
    {
        if (_repo is null)
        {
            SetStatus("Pick a Claude data folder first.");
            return;
        }
        if (_destCombo.SelectedItem is not AccountOrgItem dest)
        {
            SetStatus("Pick a destination account/org first.");
            return;
        }
        if (_sourceList.SelectedItem is AccountOrgItem src && src.AccountOrg == dest.AccountOrg)
        {
            SetStatus("Source and destination are the same account/org.");
            return;
        }

        var selected = _sessionsView.SelectedItems.Cast<ListViewItem>()
            .Select(i => (SessionEntry)i.Tag!)
            .ToList();

        if (selected.Count == 0)
        {
            SetStatus("Select one or more sessions to copy first.");
            return;
        }

        int copied = 0, skipped = 0;
        foreach (var session in selected)
        {
            var outcome = _repo.CopySession(session, dest.AccountOrg, _overwriteCheck.Checked);
            if (outcome == CopyOutcome.Copied)
                copied++;
            else
                skipped++;
        }

        SetStatus($"Copied {copied} session(s) to {dest.Name}" +
                  (skipped > 0 ? $", {skipped} already present or destination missing." : ". Restart Claude Desktop to see it in the sidebar."));

        LoadAccountOrgs();
    }

    void SetStatus(string text) => _statusLabel.Text = text;

    sealed record AccountOrgItem(AccountOrg AccountOrg, string Name, int SessionCount)
    {
        public override string ToString() => $"{Name}  ({SessionCount} session{(SessionCount == 1 ? "" : "s")})";
    }
}
