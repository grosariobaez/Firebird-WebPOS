namespace JomliaWebPosSync.Models;

public static class FiscalDocumentType
{
    public const string Invoice = "F";
    public const string CreditNote = "C";
}

public readonly record struct DocumentKey(string DocType, int IdCompania, int IdDocumento)
{
    public static DocumentKey Invoice(int idCompania, int idFactura) => new(FiscalDocumentType.Invoice, idCompania, idFactura);
    public static DocumentKey CreditNote(int idCompania, int idNota) => new(FiscalDocumentType.CreditNote, idCompania, idNota);
    public override string ToString() => $"{DocType}:{IdCompania}:{IdDocumento}";
}

public readonly record struct InvoiceKey(int IdCompania, int IdFactura)
{
    public DocumentKey ToDocumentKey(string docType = FiscalDocumentType.Invoice) => new(docType, IdCompania, IdFactura);
}

public sealed record SourceHeader(
    int IdCompania, int IdFactura, int? IdCliente, DateTime? Fecha, string? Nombre,
    string? Direccion1, string? Direccion2, decimal? Itbis, decimal? Total,
    decimal? Pagado, decimal? Descuento, string? Status, string? Ncf,
    DateTime? FechaVence, string? Tipo, string? TipoNcf, decimal? Devuelto); // FechaVence = vencimiento fiscal e-NCF (TIPONCF.FECVENCENCF)

public sealed record SourceDetail(
    int IdCompania, int IdFactura, int Secuencia, int? IdProducto, string? Referencia,
    string? Descripcion, decimal? Cantidad, decimal? Precio, decimal? Descuento,
    decimal? Itbis, string? Status, decimal? CantidadDevuelta, string? TaxCode, string? Medida);

public sealed record SourcePayment(
    int IdCompania, int IdFactura, int Secuencia, string? Tipo, decimal? Monto, string? Status,
    decimal? Efectivo, decimal? TarjetaMonto, decimal? Transferencia, decimal? ChequeMonto,
    decimal? Credito, string? Banco);

public sealed record InvoiceSnapshot(InvoiceKey Key, SourceHeader? Header,
    IReadOnlyList<SourceDetail> Details, IReadOnlyList<SourcePayment> Payments);

public sealed record SourceCreditNoteReference(string? Ncf, DateTime? Fecha);

public sealed record SourceCreditNoteHeader(
    int IdCompania, int IdNota, DateTime? Fecha, string? Status, string? Ncf,
    DateTime? NcfVencimiento, string? TipoNcf, decimal? Total, decimal? Itbis,
    string? Nombre, string? Direccion1, string? Direccion2, string? RncCedula,
    string? CodigoModificacion, SourceCreditNoteReference? ReferenciaOriginal);

public sealed record CreditNoteSnapshot(DocumentKey Key, SourceCreditNoteHeader? Header,
    IReadOnlyList<SourceDetail> Details, IReadOnlyList<SourcePayment> Payments);
