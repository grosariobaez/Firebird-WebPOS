using JomliaWebPosSync.Models;
using JomliaWebPosSync.Resilience;
using JomliaWebPosSync.Services;
using Xunit;

namespace JomliaWebPosSync.Tests;

public sealed class CreditNoteRulesTests
{
    [Fact]
    public void E34_ValidShape_Passes()
    {
        var h = Header("E340000000001", "E310000000001", new DateTime(2026,11,25), 1);
        CreditNoteRules.ValidatePayloadShape(h);
    }

    [Fact]
    public void E34_MissingReference_Throws()
    {
        var h = Header("E340000000001", null, new DateTime(2026,11,25), 1);
        var ex = Assert.Throws<SyncException>(() => CreditNoteRules.ValidatePayloadShape(h));
        Assert.Equal("MISSING_ORIGINAL_INVOICE_NUMBER", ex.Code);
    }

    [Fact]
    public void E34_InvalidCodigoModificacion_Throws()
    {
        var h = Header("E340000000001", "E310000000001", new DateTime(2026,11,25), 9);
        var ex = Assert.Throws<SyncException>(() => CreditNoteRules.ValidatePayloadShape(h));
        Assert.Equal("INVALID_CODIGO_MODIFICACION", ex.Code);
    }

    [Fact]
    public void E34_DueDateNotAllowed_Throws()
    {
        var h = Header("E340000000001", "E310000000001", new DateTime(2026,11,25), 1) with { NcfVencimiento = new DateOnly(2026,12,31) };
        var ex = Assert.Throws<SyncException>(() => CreditNoteRules.ValidatePayloadShape(h));
        Assert.Equal("E34_NCF_DUE_DATE_NOT_ALLOWED", ex.Code);
    }

    private static PayloadHeader Header(string ncf, string? refNcf, DateTime? refDate, int? codigo)
        => new(FiscalDocumentType.CreditNote, ncf, new DateTime(2026,11,26), null, "Cliente", "00112900238", "Dir", "04", 0, "01", "DOP", 1m, null, 0, 118m, 18m, 0m, refNcf, refDate, codigo);
}
