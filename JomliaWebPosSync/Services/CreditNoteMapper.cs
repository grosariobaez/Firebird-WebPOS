using JomliaWebPosSync.Configuration;
using JomliaWebPosSync.Models;

namespace JomliaWebPosSync.Services;

public sealed record CreditNoteMapInput(SourceCreditNoteHeader Header, IReadOnlyList<SourceDetail> Details, IReadOnlyList<SourcePayment> Payments);

public static class CreditNoteMapper
{
    // Mapping scaffold only: no Firebird table/column assumptions are embedded here.
    public static InvoicePayload Map(CreditNoteMapInput input, FiscalMappingsOptions fiscal)
    {
        var h = input.Header;
        var header = new PayloadHeader(
            FiscalDocumentType.CreditNote,
            h.Ncf ?? string.Empty,
            h.Fecha ?? default,
            h.NcfVencimiento.HasValue ? DateOnly.FromDateTime(DateTime.SpecifyKind(h.NcfVencimiento.Value, DateTimeKind.Unspecified)) : null,
            h.Nombre,
            h.RncCedula,
            h.Direccion1,
            string.IsNullOrWhiteSpace(h.RncCedula) ? "07" : "04",
            0,
            fiscal.OperMode,
            fiscal.Currency,
            fiscal.CurrencyRate,
            fiscal.PaymentType,
            0,
            h.Total ?? 0m,
            h.Itbis ?? 0m,
            0m,
            h.ReferenciaOriginal?.Ncf,
            h.ReferenciaOriginal?.Fecha,
            ParseCodigoModificacion(h.CodigoModificacion));

        var details = input.Details.OrderBy(d => d.Secuencia).Select(d => new PayloadDetail(
            d.Secuencia, d.IdProducto ?? 0, d.Referencia, d.Descripcion ?? string.Empty,
            d.Cantidad ?? 0m, d.Precio ?? 0m, d.Descuento ?? 0m, d.Itbis ?? 0m, d.CantidadDevuelta ?? 0m,
            FiscalItbis.ResolveTax(d.TaxCode), 0, (d.Medida ?? "UND").Trim().ToUpperInvariant())).ToArray();
        var payments = input.Payments.OrderBy(p => p.Secuencia).Select(p => new PayloadPayment(p.Secuencia, p.Tipo ?? string.Empty, p.Monto ?? 0m, p.Status ?? "EMI", null)).ToArray();
        return new InvoicePayload(h.IdCompania, h.IdNota, header, details, payments);
    }

    private static int? ParseCodigoModificacion(string? value)
        => int.TryParse(value, out var n) ? n : null;
}
