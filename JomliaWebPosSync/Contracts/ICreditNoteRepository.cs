using JomliaWebPosSync.Configuration;
using JomliaWebPosSync.Contracts;
using JomliaWebPosSync.Models;

namespace JomliaWebPosSync.Services;

public interface ICreditNoteRepository
{
    Task<IReadOnlyList<DocumentKey>> GetCandidateCreditNotesAsync(int fromIdInclusive, int? toIdExclusive, CancellationToken ct);
    Task<CreditNoteSnapshot> ReadSnapshotAsync(DocumentKey key, CancellationToken ct);
}

public sealed class DisabledCreditNoteRepository : ICreditNoteRepository
{
    public Task<IReadOnlyList<DocumentKey>> GetCandidateCreditNotesAsync(int fromIdInclusive, int? toIdExclusive, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<DocumentKey>>([]);
    public Task<CreditNoteSnapshot> ReadSnapshotAsync(DocumentKey key, CancellationToken ct)
        => throw new InvalidOperationException("Credit note discovery is not configured until Firebird schema is verified.");
}
