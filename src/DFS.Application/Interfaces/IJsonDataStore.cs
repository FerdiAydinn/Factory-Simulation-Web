namespace DFS.Application.Interfaces;

/// <summary>
/// IIS / proje dizinindeki JSON koleksiyonlarına thread-safe ve atomik erişim sağlayan veri deposu sözleşmesi.
/// </summary>
public interface IJsonDataStore
{
    Task<List<T>> ReadCollectionAsync<T>(string relativeCollectionPath, CancellationToken ct = default);
    Task WriteCollectionAsync<T>(string relativeCollectionPath, List<T> items, CancellationToken ct = default);
    Task<TResult> UpdateCollectionAsync<T, TResult>(
        string relativeCollectionPath,
        Func<List<T>, (List<T> Updated, TResult Result)> mutator,
        CancellationToken ct = default);
    string GetStorageRootPath();
}
