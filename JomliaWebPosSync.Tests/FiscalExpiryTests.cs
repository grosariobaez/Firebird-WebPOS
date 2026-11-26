using System.Collections;
using System.Data.Common;
using JomliaWebPosSync.Models;
using JomliaWebPosSync.Repositories;
using JomliaWebPosSync.Resilience;
using JomliaWebPosSync.Services;
using Microsoft.Extensions.Options;

namespace JomliaWebPosSync.Tests;

public sealed class FiscalExpiryTests
{
    [Fact]
    public void E31_568_569_570_UseTipoNcfFiscalExpiry()
    {
        var mapper = new InvoiceMapper(Options.Create(new Configuration.FiscalMappingsOptions()), new ConfiguredFiscalDataProvider());
        foreach (var (id, ncf) in new[] { (568, "E310000000001"), (569, "E310000000002"), (570, "E310000000003") })
        {
            var snap = Snapshot(id, ncf, new DateTime(2027, 12, 31));
            var payload = mapper.Map(snap);
            Assert.Equal("2027-12-31", payload.Header.NcfVencimiento?.ToString("yyyy-MM-dd"));
        }
    }

    [Fact]
    public void FacFechaVenceDifferent_TipoNcfPrevails()
    {
        var mapper = new InvoiceMapper(Options.Create(new Configuration.FiscalMappingsOptions()), new ConfiguredFiscalDataProvider());
        var snap = Snapshot(568, "E310000000001", new DateTime(2027, 12, 31)); // represents T.FECVENCENCF already mapped
        var payload = mapper.Map(snap);
        Assert.Equal(new DateOnly(2027, 12, 31), payload.Header.NcfVencimiento);
        Assert.NotEqual(new DateOnly(2026, 12, 10), payload.Header.NcfVencimiento);
    }

    [Fact]
    public void E31_MissingFiscalExpiry_ThrowsSpecific()
    {
        var provider = new ConfiguredFiscalDataProvider();
        var header = Snapshot(568, "E310000000001", null).Header!;
        var ex = Assert.Throws<SyncException>(() => provider.ResolveNcfExpiry(header));
        Assert.Equal("MISSING_NCF_EXPIRY", ex.Code);
        Assert.Equal("TIPONCF.FECVENCENCF", ex.Field);
    }

    [Fact]
    public void E32_MissingFiscalExpiry_AllowsNull()
    {
        var provider = new ConfiguredFiscalDataProvider();
        var header = Snapshot(900, "E320000000001", null).Header! with { TipoNcf = "32" };
        Assert.Null(provider.ResolveNcfExpiry(header));
    }

    [Fact]
    public void HeaderMapping_UsesFecVenceNcf_NotFacFechaVencePosition()
    {
        // Simulate reader row where old FAC_FECHAVENCE would be different; column 13 is T.FECVENCENCF alias.
        var row = new object?[] { 1,568,1,new DateTime(2026,11,25),"N","D1","00112900238",18m,118m,0m,0m,"PEN","E310000000001", new DateTime(2027,12,31), "FAC", 9, 0m, "E31", 9 };
        var r = new FakeReader(row);
        Assert.True(r.Read());
        var h = FirebirdRepository.MapHeader(r);
        Assert.Equal(new DateTime(2027,12,31), h.FechaVence);
    }

    [Fact]
    public void MissingTipoNcfRelation_ThrowsControlled()
    {
        var row = new object?[] { 1,568,1,new DateTime(2026,11,25),"N","D1","00112900238",18m,118m,0m,0m,"PEN","E310000000001", null, "FAC", 9, 0m, null, null };
        var r = new FakeReader(row); r.Read();
        var ex = Assert.Throws<SyncException>(() => FirebirdRepository.MapHeader(r));
        Assert.Equal("NCF_TYPE_RELATION_MISSING", ex.Code);
    }

    [Fact]
    public void TipoNcfFijoMismatch_ThrowsControlled()
    {
        var row = new object?[] { 1,568,1,new DateTime(2026,11,25),"N","D1","00112900238",18m,118m,0m,0m,"PEN","E310000000001", new DateTime(2027,12,31), "FAC", 9, 0m, "E32", 9 };
        var r = new FakeReader(row); r.Read();
        var ex = Assert.Throws<SyncException>(() => FirebirdRepository.MapHeader(r));
        Assert.Equal("NCF_TYPE_MISMATCH", ex.Code);
    }

    private static InvoiceSnapshot Snapshot(int id, string ncf, DateTime? fecVenceNcf) => new(new InvoiceKey(1,id),
        new SourceHeader(1,id,1,new DateTime(2026,11,25),"Cliente","Dir","00112900238",18m,118m,0m,0m,"PEN",ncf,fecVenceNcf,"FAC","31",0m),
        [new SourceDetail(1,id,1,100,null,"Prod",1m,100m,0m,18m,null,0m,"1","UND")],
        [new SourcePayment(1,id,1,"F6",118m,"EMI",0m,0m,0m,0m,118m,null)]);

    private sealed class FakeReader(object?[] values) : DbDataReader
    {
        private readonly object?[] _values = values;
        private bool read;
        public override bool Read() { if (read) return false; read = true; return true; }
        public override int FieldCount => _values.Length;
        public override object GetValue(int ordinal) => _values[ordinal]!;
        public override bool IsDBNull(int ordinal) => _values[ordinal] is null or DBNull;
        public override int GetInt32(int ordinal) => Convert.ToInt32(_values[ordinal]);
        public override string GetString(int ordinal) => Convert.ToString(_values[ordinal])!;
        public override DateTime GetDateTime(int ordinal) => (DateTime)_values[ordinal]!;
        public override string GetName(int ordinal) => ordinal.ToString();
        public override int GetOrdinal(string name) => int.Parse(name);
        public override int GetValues(object[] values) { Array.Copy(_values, values, _values.Length); return _values.Length; }
        public override bool GetBoolean(int ordinal) => (bool)_values[ordinal]!;
        public override byte GetByte(int ordinal) => Convert.ToByte(_values[ordinal]);
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => throw new NotSupportedException();
        public override char GetChar(int ordinal) => Convert.ToChar(_values[ordinal]);
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => throw new NotSupportedException();
        public override string GetDataTypeName(int ordinal) => _values[ordinal]?.GetType().Name ?? "null";
        public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(_values[ordinal]);
        public override double GetDouble(int ordinal) => Convert.ToDouble(_values[ordinal]);
        public override Type GetFieldType(int ordinal) => _values[ordinal]?.GetType() ?? typeof(object);
        public override float GetFloat(int ordinal) => Convert.ToSingle(_values[ordinal]);
        public override Guid GetGuid(int ordinal) => (Guid)_values[ordinal]!;
        public override short GetInt16(int ordinal) => Convert.ToInt16(_values[ordinal]);
        public override long GetInt64(int ordinal) => Convert.ToInt64(_values[ordinal]);
        public override IEnumerator GetEnumerator() => _values.GetEnumerator();
        public override bool HasRows => true;
        public override bool IsClosed => false;
        public override int RecordsAffected => 0;
        public override object this[int ordinal] => _values[ordinal]!;
        public override object this[string name] => _values[int.Parse(name)]!;
        public override int Depth => 0;
        public override bool NextResult() => false;
    }
}
