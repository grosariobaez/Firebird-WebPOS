using JomliaWebPosSync.Configuration;
using JomliaWebPosSync.Models;
using JomliaWebPosSync.Resilience;
using JomliaWebPosSync.Services;
using Microsoft.Extensions.Options;
namespace JomliaWebPosSync.Tests;
public sealed class EmittedCash9073Tests
{
    private static FiscalMappingsOptions Fiscal() => new() { PricesExcludeItbisConfirmed = false, AllowedHeaderStatuses = ["PEN","EMI"] };
    private static InvoiceValidator V() => new(Options.Create(Fiscal()), Options.Create(new WebPosOptions { SourceCompanyId = 1 }));
    private static InvoiceMapper M() => new(Options.Create(Fiscal()), new ConfiguredFiscalDataProvider());
    private static InvoiceSnapshot Cash(decimal paid=30m, string status="EMI", bool mixed=false)
    {
        var rows = new List<SourcePayment> { new(1,9073,1,"EFE",0m,"EMI",null,null,null,null,null,null) };
        if (mixed) rows.Add(new(1,9073,2,"F6",5m,"EMI",0m,0m,0m,0m,5m,null));
        return new(new InvoiceKey(1,9073),
            new SourceHeader(1,9073,null,new DateTime(2026,12,11),"Consumidor Final",null,null,5.40m,30m,paid,0m,status,"E320000000001",null,"FAC","32",0m),
            [new SourceDetail(1,9073,1,350,null,"JUMBO 350",1m,30m,0m,null,null,0m,null,"Und")],rows);
    }
    [Fact] public void EmiEfe_9073_TransmitsRawHeaderTaxAndNormalizedCash()
    {
        var s=Cash(); V().ValidateSource(s); var p=M().Map(s); V().ValidatePayload(p);
        Assert.Equal(1,p.Header.TaxMode); Assert.Equal(30m,p.Header.Total);
        Assert.Equal(5.40m,p.Header.Itbis); Assert.Equal(30m,Assert.Single(p.Details).Precio);
        Assert.Equal(0m,Assert.Single(p.Details).Itbis);
        Assert.Equal(30m,Assert.Single(p.Payments).Monto);
        Assert.Equal("01",Assert.Single(M().GetPaymentExpectations(p)).TargetType);
    }
    [Fact] public void ChangeIsNotAdditionalPayment()
    {
        var s=Cash(paid:100m); V().ValidateSource(s);
        Assert.Equal(30m,Assert.Single(M().Map(s).Payments).Monto);
    }
    [Fact] public void MixedPaymentsNeverSilentlyNormalized() =>
        Assert.Equal("PAYMENT_TOTAL_MISMATCH",Assert.Throws<SyncException>(()=>V().ValidateSource(Cash(mixed:true))).Code);
    [Fact] public void AnuStillBlocked() =>
        Assert.Equal("SOURCE_INVOICE_CANCELLED",Assert.Throws<SyncException>(()=>V().ValidateSource(Cash(status:"ANU"))).Code);
    [Fact] public void LegacyDefaultStillRejectsEmi() =>
        Assert.Equal("UNCONFIRMED_STATUS",Assert.Throws<SyncException>(()=>new InvoiceValidator(
            Options.Create(new FiscalMappingsOptions()),Options.Create(new WebPosOptions{SourceCompanyId=1}))
            .ValidateSource(Cash())).Code);
    [Fact] public void LessCashThanTotalIsNotNormalized() =>
        Assert.Equal("PAYMENT_TOTAL_MISMATCH",Assert.Throws<SyncException>(()=>V().ValidateSource(Cash(paid:20m))).Code);
}
