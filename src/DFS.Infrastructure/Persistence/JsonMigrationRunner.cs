using DFS.Application.Common;
using DFS.Application.Interfaces;
using DFS.Domain.Entities.System;
using Microsoft.Extensions.Logging;

namespace DFS.Infrastructure.Persistence;

/// <summary>
/// JSON veritabanı şema versiyonlarını ve başlangıç migration adımlarını uygular.
/// </summary>
public sealed class JsonMigrationRunner
{
    private readonly IJsonDataStore _store;
    private readonly ILogger<JsonMigrationRunner> _logger;

    public JsonMigrationRunner(IJsonDataStore store, ILogger<JsonMigrationRunner> logger)
    {
        _store = store;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        var applied = await _store.ReadCollectionAsync<SchemaVersion>(CollectionPaths.Migrations, ct);

        if (!applied.Any(m => m.Version == 1))
        {
            // v1: Ensure system collections exist on disk
            var orgs = await _store.ReadCollectionAsync<object>(CollectionPaths.Organizations, ct);
            await _store.WriteCollectionAsync(CollectionPaths.Organizations, orgs, ct);

            var users = await _store.ReadCollectionAsync<object>(CollectionPaths.Users, ct);
            await _store.WriteCollectionAsync(CollectionPaths.Users, users, ct);

            applied.Add(new SchemaVersion
            {
                Version = 1,
                Description = "Initial system JSON collections (organizations, users, migrations)",
                AppliedAtUtc = DateTime.UtcNow
            });

            await _store.WriteCollectionAsync(CollectionPaths.Migrations, applied, ct);
            _logger.LogInformation("JSON veritabanı migration v1 uygulandı. Kök dizin: {Root}", _store.GetStorageRootPath());
        }
    }
}
