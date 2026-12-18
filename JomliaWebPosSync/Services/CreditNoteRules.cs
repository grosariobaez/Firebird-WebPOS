using JomliaWebPosSync.Models;
using JomliaWebPosSync.Resilience;

namespace JomliaWebPosSync.Services;

public sealed class CreditNoteRules
{
    public const string ExpectedPrefix = "E34";

    public static void ValidatePayloadShape(PayloadHeader h)
    {
        if (!string.Equals(h.DocType, FiscalDocumentType.CreditNote, StringComparison.Ordinal))
            throw new SyncException("DOCUMENT_TYPE_MISMATCH", "docType");
        if (string.IsNullOrWhiteSpace(h.Ncf) || h.Ncf.Length != 13 || !h.Ncf.StartsWith(ExpectedPrefix, StringComparison.Ordinal))
            throw new SyncException("INVALID_E34_NCF", "ncf");
        if (string.IsNullOrWhiteSpace(h.InvoiceNumber))
            throw new SyncException("MISSING_ORIGINAL_INVOICE_NUMBER", "invoiceNumber");
        if (!h.InvoiceNumberRefDate.HasValue)
            throw new SyncException("MISSING_ORIGINAL_INVOICE_DATE", "invoiceNumberRefDate");
        if (!h.CodigoModificacion.HasValue)
            throw new SyncException("MISSING_CODIGO_MODIFICACION", "codigoModificacion");
        if (h.CodigoModificacion is not (1 or 2 or 3))
            throw new SyncException("INVALID_CODIGO_MODIFICACION", "codigoModificacion");
        if (h.NcfVencimiento.HasValue)
            throw new SyncException("E34_NCF_DUE_DATE_NOT_ALLOWED", "ncfVencimiento");
        if (h.Total < 0 || h.Itbis < 0)
            throw new SyncException("INVALID_AMOUNT", "total/itbis");
    }
}
