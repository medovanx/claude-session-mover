using System.Windows;
using System.Windows.Controls;

namespace ClaudeSessionMover;

/// <summary>Minimal "enter a name" modal, built in code — no separate XAML file for something this small.</summary>
static class PromptWindow
{
    public static string? Show(Window owner, string title, string message, string initialValue)
    {
        var textBox = new TextBox { Text = initialValue, Margin = new Thickness(0, 8, 0, 16) };

        var ok = new Button { Content = "OK", IsDefault = true, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = new Thickness(12, 4, 12, 4) };

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(16) };
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(textBox);
        panel.Children.Add(buttons);

        var window = new Window
        {
            Title = title,
            Content = panel,
            Owner = owner,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.Height,
            Width = 420,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
        };

        bool accepted = false;
        ok.Click += (_, _) => { accepted = true; window.Close(); };
        cancel.Click += (_, _) => window.Close();

        textBox.Loaded += (_, _) => { textBox.Focus(); textBox.SelectAll(); };

        window.ShowDialog();
        return accepted ? textBox.Text : null;
    }
}
