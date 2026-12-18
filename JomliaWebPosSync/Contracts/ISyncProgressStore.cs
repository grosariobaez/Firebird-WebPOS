using JomliaWebPosSync.Configuration;
using JomliaWebPosSync.Models;

namespace JomliaWebPosSync.Contracts;

public interface ISyncProgressStore
{
    void Initialize(string directory);
    Task<SyncProgress?> LoadAsync(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, CancellationToken ct);
    Task<SyncProgress?> LoadAsync(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, string docType, CancellationToken ct);
    Task SaveAsync(SyncProgress progress, CancellationToken ct);
}
