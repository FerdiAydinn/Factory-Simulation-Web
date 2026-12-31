using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.Interfaces;

namespace DFS.Infrastructure.Persistence;

/// <summary>
/// IIS / proje dizinindeki JSON dosyalarını thread-safe ve atomik olarak yöneten veri deposu.
/// </summary>
public sealed class JsonDataStore : IJsonDataStore
{
    private readonly string _rootPath;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonDataStore(string rootPath)
    {
        _rootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public string GetStorageRootPath() => _rootPath;

    public async Task<List<T>> ReadCollectionAsync<T>(string relativeCollectionPath, CancellationToken ct = default)
    {
        string fullPath = ResolveSafePath(relativeCollectionPath);
        var gate = GetLock(fullPath);
        await gate.WaitAsync(ct);
        try
        {
            return await ReadUnsafeAsync<T>(fullPath, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task WriteCollectionAsync<T>(string relativeCollectionPath, List<T> items, CancellationToken ct = default)
    {
        string fullPath = ResolveSafePath(relativeCollectionPath);
        var gate = GetLock(fullPath);
        await gate.WaitAsync(ct);
        try
        {
            await WriteAtomicUnsafeAsync(fullPath, items, ct);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<TResult> UpdateCollectionAsync<T, TResult>(
        string relativeCollectionPath,
        Func<List<T>, (List<T> Updated, TResult Result)> mutator,
        CancellationToken ct = default)
    {
        string fullPath = ResolveSafePath(relativeCollectionPath);
        var gate = GetLock(fullPath);
        await gate.WaitAsync(ct);
        try
        {
            var current = await ReadUnsafeAsync<T>(fullPath, ct);
            var (updated, result) = mutator(current);
            await WriteAtomicUnsafeAsync(fullPath, updated, ct);
            return result;
        }
        finally
        {
            gate.Release();
        }
    }

    private SemaphoreSlim GetLock(string fullPath) =>
        _locks.GetOrAdd(fullPath, _ => new SemaphoreSlim(1, 1));

    private string ResolveSafePath(string relativePath)
    {
        string combined = Path.GetFullPath(Path.Combine(_rootPath, relativePath));
        if (!combined.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Geçersiz koleksiyon yolu.");
        }
        return combined;
    }

    private static async Task<List<T>> ReadUnsafeAsync<T>(string fullPath, CancellationToken ct)
    {
        if (!File.Exists(fullPath))
        {
            return new List<T>();
        }

        await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length == 0)
        {
            return new List<T>();
        }

        var items = await JsonSerializer.DeserializeAsync<List<T>>(stream, JsonOptions, ct);
        return items ?? new List<T>();
    }

    private static async Task WriteAtomicUnsafeAsync<T>(string fullPath, List<T> items, CancellationToken ct)
    {
        string? dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempPath = $"{fullPath}.{Guid.NewGuid():N}.tmp";
        await using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(stream, items, JsonOptions, ct);
            await stream.FlushAsync(ct);
        }

        File.Move(tempPath, fullPath, overwrite: true);
    }
}
