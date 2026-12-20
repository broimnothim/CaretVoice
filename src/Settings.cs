using System;
using System.IO;
using System.Text.Json;

namespace CaretVoice;

internal sealed class Settings
{
    public int Language { get; set; } = 2;
    public int ModelIndex { get; set; } = 1;
    public bool Ultra { get; set; } = true;
    public string Rules { get; set; } = "";
    public bool Terminal { get; set; }
    public bool Identifiers { get; set; }
    public bool Commands { get; set; }
    public bool History { get; set; }
    public string Pair {get;set;}="en+bn";
    internal string Detection => Language==27?Pair:Language==28?string.Join("+",System.Linq.Enumerable.Where(Languages,x=>x.Length==2)):Languages[Language];
    internal int SelectedModel => Language>=27?2:Model.Select(Languages[Language], Ultra);
    public int Shortcut { get; set; }
    public bool Floating { get; set; } = true;
    public bool Live { get; set; } = true;
    public bool ReduceNoise { get; set; } = true;
    public bool AutoStop { get; set; }
    public bool Review { get; set; }
    internal static readonly string[] Languages = ["it", "auto", "en", "es", "fr", "de", "pt", "bg", "hr", "cs", "da", "nl", "et", "fi", "el", "hu", "lv", "lt", "mt", "pl", "ro", "ru", "sk", "sl", "sv", "uk", "bn", "custom", "all"];
    internal static readonly string[] Shortcuts = ["Ctrl + Alt + D", "Ctrl + Alt + J", "Ctrl + Shift + F9"];

    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CaretVoice", "settings.json");

    public static Settings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathName));
            if (s != null && s.Language >= 0 && s.Language < Languages.Length &&
                s.ModelIndex >= 0 && s.ModelIndex < Model.All.Length &&
                s.Shortcut >= 0 && s.Shortcut < Shortcuts.Length) return s;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return new Settings();
    }

    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            File.WriteAllText(PathName, JsonSerializer.Serialize(this));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
