using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Reloaded.Mod.Interfaces;

namespace P5RPC.Bgm.PhantomOverRoyalDaysRedux.Configuration;

public class Configurable<TParentType> : IUpdatableConfigurable where TParentType : Configurable<TParentType>, new()
{
    private static readonly object ReadLock = new();

    public static JsonSerializerOptions SerializerOptions { get; } = new()
    {
        Converters = { new JsonStringEnumConverter() },
        WriteIndented = true
    };

    [Browsable(false)]
    public event Action<IUpdatableConfigurable>? ConfigurationUpdated;

    [JsonIgnore, Browsable(false)]
    public string? FilePath { get; private set; }

    [JsonIgnore, Browsable(false)]
    public string? ConfigName { get; private set; }

    [JsonIgnore, Browsable(false)]
    public Action? Save { get; private set; }

    [JsonIgnore, Browsable(false)]
    private FileSystemWatcher? Watcher { get; set; }

    public Configurable() { }

    private void Initialize(string filePath, string configName)
    {
        FilePath = filePath;
        ConfigName = configName;
        Save = OnSave;

        Watcher = new FileSystemWatcher(Path.GetDirectoryName(filePath)!, Path.GetFileName(filePath)!);
        Watcher.Changed += (_, _) => Reload();
        Watcher.Created += (_, _) => Reload();
        Watcher.Renamed += (_, _) => Reload();
        Watcher.EnableRaisingEvents = true;
    }

    public void DisposeEvents()
    {
        Watcher?.Dispose();
        Watcher = null;
        ConfigurationUpdated = null;
    }

    public static TParentType FromFile(string filePath, string configName)
    {
        try
        {
            return ReadFrom(filePath, configName);
        }
        catch
        {
            TParentType fallback = new();
            fallback.Initialize(filePath, configName);
            return fallback;
        }
    }

    private void Reload()
    {
        lock (ReadLock)
        {
            TParentType next;
            try
            {
                next = ReadFromWithRetry(FilePath!, ConfigName!);
            }
            catch
            {
                return;
            }

            next.ConfigurationUpdated = ConfigurationUpdated;
            DisposeEvents();
            next.ConfigurationUpdated?.Invoke(next);
        }
    }

    private static TParentType ReadFromWithRetry(string filePath, string configName)
    {
        Exception? last = null;
        for (int i = 0; i < 5; i++)
        {
            try
            {
                return ReadFrom(filePath, configName);
            }
            catch (Exception ex)
            {
                last = ex;
                Thread.Sleep(30);
            }
        }

        throw last!;
    }

    private static TParentType ReadFrom(string filePath, string configName)
    {
        TParentType result;
        if (File.Exists(filePath))
        {
            using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            result = JsonSerializer.Deserialize<TParentType>(stream, SerializerOptions) ?? new TParentType();
        }
        else
        {
            result = new TParentType();
        }

        result.Initialize(filePath, configName);
        return result;
    }

    private void OnSave()
    {
        File.WriteAllText(FilePath!, JsonSerializer.Serialize((TParentType)this, SerializerOptions));
    }
}
