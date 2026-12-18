using JomliaWebPosSync.Models;
using Xunit;

namespace JomliaWebPosSync.Tests;

public sealed class CreditNoteIdentityTests
{
    [Fact]
    public void DocumentKeys_DistinguishInvoiceAndCreditNote_WithSameNumericId()
    {
        var invoice = DocumentKey.Invoice(1, 500);
        var note = DocumentKey.CreditNote(1, 500);
        Assert.NotEqual(invoice, note);
        Assert.Equal("F:1:500", invoice.ToString());
        Assert.Equal("C:1:500", note.ToString());
    }

    [Fact]
    public async Task PayloadStore_KeepsInvoiceAndCreditNoteSeparate_ForSameId()
    {
        var temp = Path.Combine(Path.GetTempPath(), "ixu-e34-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var sync = Microsoft.Extensions.Options.Options.Create(new JomliaWebPosSync.Configuration.SyncOptions { PayloadDirectory = temp });
            var web = Microsoft.Extensions.Options.Options.Create(new JomliaWebPosSync.Configuration.WebPosOptions { SourceCompanyId = 1, SourceSystem = "JOMLIA" });
            var store = new JomliaWebPosSync.Services.PayloadStore(sync, web, new JomliaWebPosSync.Security.PayloadDirectorySecurity());
            store.Initialize();

            var inv = StoredPayloadFactory("F", "E310000000001");
            var nc = StoredPayloadFactory("C", "E340000000001");
            await store.SaveIfAbsentAsync(inv, CancellationToken.None);
            await store.SaveIfAbsentAsync(nc, CancellationToken.None);

            var invLoaded = await store.LoadAsync(inv.DocumentKey, CancellationToken.None);
            var ncLoaded = await store.LoadAsync(nc.DocumentKey, CancellationToken.None);
            Assert.Equal("F", invLoaded!.DocType);
            Assert.Equal("C", ncLoaded!.DocType);
            Assert.Single(store.EnumeratePendingDocumentKeys("F"));
            Assert.Single(store.EnumeratePendingDocumentKeys("C"));

            await store.MarkCompletedAsync(inv.DocumentKey, CancellationToken.None);
            Assert.Empty(store.EnumeratePendingDocumentKeys("F"));
            Assert.Single(store.EnumeratePendingDocumentKeys("C"));
        }
        finally { try { Directory.Delete(temp, true); } catch { } }
    }

    private static JomliaWebPosSync.Models.StoredPayload StoredPayloadFactory(string docType, string ncf)
    {
        var route = new JomliaWebPosSync.Models.ImportRoute("JOMLIA", "SRV", "DB", "LIC", "1", "1", false);
        var header = new JomliaWebPosSync.Models.PayloadHeader(docType, ncf, new DateTime(2026,11,26), docType=="F"?new DateOnly(2026,12,31):null,
            "Cliente", docType=="F"?"00112900238":null, "Dir", docType=="F"?"04":"07", 0, "01", "DOP", 1m, null, 0, 118m, 18m, 0m,
            docType=="C"?"E310000000099":null, docType=="C"?new DateTime(2026,11,25):null, docType=="C"?1:null);
        var payload = new JomliaWebPosSync.Models.InvoicePayload(1, 500, header,
            [new JomliaWebPosSync.Models.PayloadDetail(1,100,"R","D",1m,100m,0m,18m,0m,1,0,"UND")],
            [new JomliaWebPosSync.Models.PayloadPayment(1,"F6",118m,"EMI","Credito")]);
        var json = new JomliaWebPosSync.Serialization.InvoiceJsonSerializer().Serialize(payload);
        return new JomliaWebPosSync.Models.StoredPayload(JomliaWebPosSync.Serialization.InvoiceJsonSerializer.FormatVersion,
            new JomliaWebPosSync.Models.InvoiceKey(1,500), route, ncf, new string('a',64), json,
            JomliaWebPosSync.Serialization.InvoiceJsonSerializer.HashSqlPayload(json), [], docType);
    }
}


