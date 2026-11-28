namespace ClaudeSessionMover;

/// <summary>Minimal "enter a name" modal, built in code so the project has no WinForms designer files.</summary>
static class PromptDialog
{
    public static string? Show(IWin32Window owner, string title, string message, string initialValue)
    {
        using var form = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(380, 130),
            Font = new Font("Segoe UI", 9f),
        };

        var label = new Label { Text = message, AutoSize = true, Location = new Point(12, 12) };
        var textBox = new TextBox { Text = initialValue, Location = new Point(12, 36), Width = 356 };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(212, 80), Width = 75 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(293, 80), Width = 75 };

        form.Controls.Add(label);
        form.Controls.Add(textBox);
        form.Controls.Add(ok);
        form.Controls.Add(cancel);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        textBox.SelectAll();
        return form.ShowDialog(owner) == DialogResult.OK ? textBox.Text : null;
    }
}
