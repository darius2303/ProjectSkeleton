using System.Text.Json;

namespace TheAdventure;

public interface IAsyncStore<T>
{
    Task<T> LoadAsync(T fallback);

    Task SaveAsync(T value);
}

public sealed class JsonFileStore<T> : IAsyncStore<T>
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _path;

    public JsonFileStore(string path)
    {
        _path = path;
    }

    public async Task<T> LoadAsync(T fallback)
    {
        if (!File.Exists(_path))
        {
            return fallback;
        }

        await using var stream = File.OpenRead(_path);
        var value = await JsonSerializer.DeserializeAsync<T>(stream, Options);
        return value ?? fallback;
    }

    public async Task SaveAsync(T value)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, value, Options);
    }
}
