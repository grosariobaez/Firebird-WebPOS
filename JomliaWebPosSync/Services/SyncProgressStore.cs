using System.Text;
using System.Text.Json;
using JomliaWebPosSync.Configuration;
using JomliaWebPosSync.Contracts;
using JomliaWebPosSync.Models;
using JomliaWebPosSync.Resilience;
using JomliaWebPosSync.Security;
using JomliaWebPosSync.Serialization;

namespace JomliaWebPosSync.Services;

public sealed class SyncProgressStore(PayloadDirectorySecurity security) : ISyncProgressStore
{
    private string? directory;
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    public void Initialize(string dir)
    {
        security.Prepare(dir);
        directory = Path.GetFullPath(dir);
    }

    private string FilePath(string docType = FiscalDocumentType.Invoice)
    {
        var dir = directory ?? throw new InvalidOperationException("Progress store not initialized");
        return Path.Combine(dir, string.Equals(docType, FiscalDocumentType.CreditNote, StringComparison.OrdinalIgnoreCase)
            ? "sync-progress-C.json" : "sync-progress.json");
    }

    public Task<SyncProgress?> LoadAsync(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, CancellationToken ct)
        => LoadAsync(route, source, cutover, FiscalDocumentType.Invoice, ct);

    public async Task<SyncProgress?> LoadAsync(ImportRoute route, SyncSourceIdentity source, InvoiceCutover cutover, string docType, CancellationToken ct)
    {
        string path = FilePath(docType);
        FileStream file;
        try
        {
            security.ProtectFile(path);
            file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (FileNotFoundException) { return null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        try
        {
            await using (file)
            {
                using var reader = new StreamReader(file, Utf8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                string text = await reader.ReadToEndAsync(ct);
                var progress = JsonSerializer.Deserialize<SyncProgress>(text, InvoiceJsonSerializer.Options);
                if (progress is null || !progress.Matches(route, source, cutover, docType)) return null;
                return Normalize(progress, cutover.InitialId, docType);
            }
        }
        catch { return null; }
    }

    public async Task SaveAsync(SyncProgress progress, CancellationToken ct)
    {
        string destination = FilePath(progress.DocType);
        string temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            string json = JsonSerializer.Serialize(progress, InvoiceJsonSerializer.Options);
            byte[] bytes = Utf8.GetBytes(json);
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await file.WriteAsync(bytes, ct);
                await file.FlushAsync(ct);
                file.Flush(flushToDisk: true);
            }
            DurableFileRename.MoveReplace(temp, destination);
            try { security.ProtectFile(destination); } catch { }
        }
        finally
        {
            try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static SyncProgress Normalize(SyncProgress p, int initialId, string docType)
    {
        int next = Math.Max(p.NextForwardId, initialId);
        int rec = Math.Clamp(p.ReconcileCursorId, initialId, next);
        var completed = (p.CompletedIds ?? []).Distinct().Where(i => i >= initialId).OrderBy(i => i).ToArray();
        var retry = (p.RetryIds ?? []).Distinct().Where(i => i >= initialId).Except(completed).OrderBy(i => i).ToArray();
        return p with { Version = SyncProgress.CurrentVersion, DocType = string.Equals(docType, FiscalDocumentType.CreditNote, StringComparison.OrdinalIgnoreCase) ? FiscalDocumentType.CreditNote : FiscalDocumentType.Invoice, NextForwardId = next, ReconcileCursorId = rec, CompletedIds = completed, RetryIds = retry };
    }
}
