using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace Centik;

public sealed class Store
{
    public string DirectoryPath { get; }
    public string? Warning { get; private set; }
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public Store(string? path = null)
    {
        DirectoryPath = Path.GetFullPath(path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Centik"));
        Directory.CreateDirectory(DirectoryPath);
    }
    public T Load<T>(string name) where T : new()
    {
        var file = Path.Combine(DirectoryPath, name + ".json");
        if (!File.Exists(file)) return new T();
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(file), Options) ?? new T(); }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Warning = "Kayıtlı veriler okunamadı. Varsayılanlar yüklendi; özgün dosya yedeklendi.";
            try { File.Copy(file, file + ".yedek-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true); } catch { }
            return new T();
        }
    }
    public void Save<T>(string name, T value)
    {
        var file = Path.Combine(DirectoryPath, name + ".json");
        File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(value, Options));
        File.Move(file + ".tmp", file, true);
    }
    public void Log(Exception ex)
    { try { File.AppendAllText(Path.Combine(DirectoryPath, "errors.log"), DateTimeOffset.Now + " " + ex + Environment.NewLine); } catch { } }
}

public static class StartupService
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Enabled() { using var key = Registry.CurrentUser.OpenSubKey(Key); return key?.GetValue("Centik") != null; }
    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        if (enabled) key.SetValue("Centik", "\"" + Environment.ProcessPath + "\" --background");
        else key.DeleteValue("Centik", false);
    }
}
