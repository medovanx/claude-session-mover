using System.Text.Json;

namespace ClaudeSessionMover.Core;

/// <summary>
/// Friendly names the person gives each account/org folder (e.g. "Personal", "Work"),
/// since Claude Desktop stores no readable account name on disk — only encrypted
/// OAuth tokens, which this tool never touches. Saved next to the tool itself, not
/// inside Claude's own data folder.
/// </summary>
public sealed class AccountLabelStore
{
    readonly string _filePath;
    Dictionary<string, string> _labels;

    public AccountLabelStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClaudeSessionMover", "account-labels.json");
        _labels = Load(_filePath);
    }

    public string? Get(AccountOrg accountOrg) =>
        _labels.TryGetValue(Key(accountOrg), out var label) ? label : null;

    public void Set(AccountOrg accountOrg, string label)
    {
        var key = Key(accountOrg);
        if (string.IsNullOrWhiteSpace(label))
            _labels.Remove(key);
        else
            _labels[key] = label.Trim();
        Save();
    }

    public void Remove(AccountOrg accountOrg) => Set(accountOrg, "");

    static string Key(AccountOrg a) => $"{a.AccountId}|{a.OrgId}";

    static Dictionary<string, string> Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            }
        }
        catch (IOException) { }
        catch (JsonException) { }
        return [];
    }

    void Save()
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(_labels, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}
