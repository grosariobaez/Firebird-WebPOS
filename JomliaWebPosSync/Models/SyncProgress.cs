using JomliaWebPosSync.Configuration;

namespace JomliaWebPosSync.Models;

public sealed record SyncProgress(
    int Version,
    int IdCompania,
    string SourceSystem,
    string Server,
    string Database,
    string CompanyLicCod,
    string BranchCod,
    string PosCod,
    int NextForwardId,
    int ReconcileCursorId,
    int[] CompletedIds,
    int[] RetryIds,
    string? SourceHost = null,
    int? SourcePort = null,
    string? SourceDatabase = null,
    DateTime? InvoiceStart = null,
    int? InitialInvoiceId = null,
    string DocType = FiscalDocumentType.Invoice)
{
    public const int CurrentVersion = 3;

    public static SyncProgress CreateInitial(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, string docType = FiscalDocumentType.Invoice) => new(
        CurrentVersion, cutover.Company, route.SourceSystem, route.Server, route.Database,
        route.CompanyLicCod, route.BranchCod, route.PosCod, cutover.InitialId, cutover.InitialId, [], [],
        source.Host, source.Port, source.Database, cutover.Start, cutover.InitialId, NormalizeDocType(docType));

    public bool Matches(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, string docType = FiscalDocumentType.Invoice)
    {
        var expectedDocType = NormalizeDocType(docType);
        bool versionOk = Version == CurrentVersion
            || (Version == 2 && expectedDocType == FiscalDocumentType.Invoice); // v2->v3 migration for E31 only; rebuilt/saved as v3.
        return versionOk && IdCompania == cutover.Company
            && string.Equals(NormalizeDocType(DocType), expectedDocType, StringComparison.Ordinal)
            && string.Equals(SourceSystem, route.SourceSystem, StringComparison.Ordinal)
            && string.Equals(Server, route.Server, StringComparison.Ordinal)
            && string.Equals(Database, route.Database, StringComparison.Ordinal)
            && string.Equals(CompanyLicCod, route.CompanyLicCod, StringComparison.Ordinal)
            && string.Equals(BranchCod, route.BranchCod, StringComparison.Ordinal)
            && string.Equals(PosCod, route.PosCod, StringComparison.Ordinal)
            && string.Equals(SourceHost, source.Host, StringComparison.OrdinalIgnoreCase)
            && SourcePort == source.Port
            && string.Equals(SourceDatabase, source.Database, StringComparison.OrdinalIgnoreCase)
            && InvoiceStart.HasValue && DateTime.SpecifyKind(InvoiceStart.Value, DateTimeKind.Unspecified) == cutover.Start
            && InitialInvoiceId == cutover.InitialId;
    }

    private static string NormalizeDocType(string? docType) =>
        string.Equals(docType, FiscalDocumentType.CreditNote, StringComparison.OrdinalIgnoreCase)
            ? FiscalDocumentType.CreditNote
            : FiscalDocumentType.Invoice;
}

public sealed record SyncSourceIdentity(string Host, int Port, string Database)
{
    public static SyncSourceIdentity From(FirebirdOptions options) => new(
        (options.Host ?? string.Empty).Trim(),
        options.Port,
        (options.Database ?? string.Empty).Trim());
}
