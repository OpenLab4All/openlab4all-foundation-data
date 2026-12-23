using System.Data;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Tests;

public class DataSetMapperTests
{
  private sealed class Item
  {
    public int Id { get; }
    public string? Name { get; }

    public Item(DataRow row)
    {
      Id = row.Field<int>("Id");
      Name = row.Field<string?>("Name");
    }
  }

  private static DataSet CreateDataSet()
  {
    var ds = new DataSet();
    var first = ds.Tables.Add("First");
    first.Columns.Add("Id", typeof(int));
    first.Columns.Add("Name", typeof(string));
    first.Rows.Add(10, "Inicio");

    var items = first.Clone();
    items.TableName = "Items";
    ds.Tables.Add(items);
    return ds;
  }

  [Fact]
  public void SinIndice_UtilizaLaPrimeraTabla()
  {
    using var ds = CreateDataSet();

    Assert.Equal(10, DataSetMapper.MapSingle<Item>(ds).Id);
    Assert.Equal("Inicio", DataSetMapper.MapOptional<Item>(ds)?.Name);
    Assert.Equal(10, Assert.Single(DataSetMapper.MapList<Item>(ds)).Id);
  }

  [Fact]
  public void UnaFila_AdmiteIndiceNombreYTabla()
  {
    using var ds = CreateDataSet();
    var table = ds.Tables[1];
    table.Rows.Add(0, "Niño");

    Assert.Equal(0, DataSetMapper.MapSingle<Item>(ds, 1).Id);
    Assert.Equal("Niño", DataSetMapper.MapSingle<Item>(ds, "Items").Name);
    Assert.Equal(0, DataSetMapper.MapSingle<Item>(table).Id);
    Assert.Equal(0, DataSetMapper.MapOptional<Item>(ds, 1)?.Id);
    Assert.Equal("Niño", DataSetMapper.MapOptional<Item>(ds, "Items")?.Name);
    Assert.Equal(0, DataSetMapper.MapOptional<Item>(table)?.Id);
    Assert.Single(DataSetMapper.MapList<Item>(ds, 1));
    Assert.Single(DataSetMapper.MapList<Item>(ds, "Items"));
    Assert.Single(DataSetMapper.MapList<Item>(table));
  }

  [Fact]
  public void VariasFilas_SoloMapFirstYMapFirstOrDefaultAceptanDuplicados()
  {
    using var ds = CreateDataSet();
    var table = ds.Tables[1];
    table.Rows.Add(20, "Primera");
    table.Rows.Add(5, "Segunda");

    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds, 1));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds, "Items"));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(table));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapOptional<Item>(ds, 1));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapOptional<Item>(ds, "Items"));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapOptional<Item>(table));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.TryMapSingle<Item>(table, out _));

    Assert.Equal(20, DataSetMapper.MapFirst<Item>(ds, 1).Id);
    Assert.Equal(20, DataSetMapper.MapFirst<Item>(ds, "Items").Id);
    Assert.Equal(20, DataSetMapper.MapFirst<Item>(table).Id);
    Assert.Equal(20, DataSetMapper.MapFirstOrDefault<Item>(ds, 1)?.Id);
    Assert.Equal(20, DataSetMapper.MapFirstOrDefault<Item>(ds, "Items")?.Id);
    Assert.Equal(20, DataSetMapper.MapFirstOrDefault<Item>(table)?.Id);
  }

  [Fact]
  public void MapList_ConservaOrdenDuplicadosValoresVaciosYDBNull()
  {
    using var ds = CreateDataSet();
    var table = ds.Tables[1];
    table.Rows.Add(7, DBNull.Value);
    table.Rows.Add(0, "");
    table.Rows.Add(7, "Final");

    Verify(DataSetMapper.MapList<Item>(ds, 1));
    Verify(DataSetMapper.MapList<Item>(ds, "items"));
    Verify(DataSetMapper.MapList<Item>(table));

    static void Verify(List<Item> result)
    {
      Assert.Equal(new[] { 7, 0, 7 }, result.Select(item => item.Id));
      Assert.Null(result[0].Name);
      Assert.Equal("", result[1].Name);
      Assert.Equal("Final", result[2].Name);
      Assert.NotSame(result[0], result[2]);
    }
  }

  [Fact]
  public void SinFilas_MapSingleLanzaExcepcion()
  {
    using var ds = CreateDataSet();
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds, 1));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds, "Items"));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds.Tables[1]));
  }

  [Fact]
  public void SinFilas_MapOptionalDevuelveElValorPredeterminado()
  {
    using var ds = CreateDataSet();
    Assert.Null(DataSetMapper.MapOptional<Item>(ds, 1));
    Assert.Null(DataSetMapper.MapOptional<Item>(ds, "Items"));
    Assert.Null(DataSetMapper.MapOptional<Item>(ds.Tables[1]));
    Assert.Equal(0, DataSetMapper.MapOptional<int>(ds, 1));
  }

  [Fact]
  public void SinFilas_MapListDevuelveUnaListaVacia()
  {
    using var ds = CreateDataSet();
    Assert.Empty(DataSetMapper.MapList<Item>(ds, 1));
    Assert.Empty(DataSetMapper.MapList<Item>(ds, "Items"));
    Assert.Empty(DataSetMapper.MapList<Item>(ds.Tables[1]));
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(2)]
  [InlineData(int.MaxValue)]
  public void IndiceFueraDeRango_NoSeConfundeConTablaVacia(int index)
  {
    using var ds = CreateDataSet();
    Assert.Throws<IndexOutOfRangeException>(() => DataSetMapper.MapSingle<Item>(ds, index));
    Assert.Throws<IndexOutOfRangeException>(() => DataSetMapper.MapOptional<Item>(ds, index));
    Assert.Throws<IndexOutOfRangeException>(() => DataSetMapper.MapList<Item>(ds, index));
  }

  [Fact]
  public void TablaInexistente_NoSeConfundeConTablaVacia()
  {
    using var ds = CreateDataSet();
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapSingle<Item>(ds, "Missing"));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapOptional<Item>(ds, "Missing"));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapList<Item>(ds, "Missing"));
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("  ")]
  public void NombreInvalido_IdentificaElParametro(string? name)
  {
    using var ds = CreateDataSet();
    Assert.Throws<ArgumentException>("tableName", () => DataSetMapper.MapSingle<Item>(ds, name!));
    Assert.Throws<ArgumentException>("tableName", () => DataSetMapper.MapOptional<Item>(ds, name!));
    Assert.Throws<ArgumentException>("tableName", () => DataSetMapper.MapList<Item>(ds, name!));
  }

  [Fact]
  public void DataSetNulo_RechazaAccesoPorIndiceYNombre()
  {
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapSingle<Item>(null!, 0));
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapOptional<Item>(null!, 0));
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapList<Item>(null!, 0));
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapSingle<Item>(null!, "Items"));
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapOptional<Item>(null!, "Items"));
    Assert.Throws<ArgumentNullException>("ds", () => DataSetMapper.MapList<Item>(null!, "Items"));
  }

  [Fact]
  public void DataTableNula_IdentificaElParametro()
  {
    Assert.Throws<ArgumentNullException>("table", () => DataSetMapper.MapSingle<Item>((DataTable)null!));
    Assert.Throws<ArgumentNullException>("table", () => DataSetMapper.MapOptional<Item>((DataTable)null!));
    Assert.Throws<ArgumentNullException>("table", () => DataSetMapper.MapList<Item>((DataTable)null!));
  }

  [Fact]
  public void FirstAndTrySingle_DistinguishMissingFromZero()
  {
    using var ds = CreateDataSet();
    var table = ds.Tables[1];
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapFirst<Item>(table));
    Assert.Null(DataSetMapper.MapFirstOrDefault<Item>(table));
    Assert.False(DataSetMapper.TryMapSingle<Item>(ds, out var missing, 1));
    Assert.Null(missing);
    Assert.False(DataSetMapper.TryMapSingle(table, row => row.Field<int>("Id"), out var empty));
    Assert.Equal(0, empty);

    table.Rows.Add(0, "Zero");
    Assert.True(DataSetMapper.TryMapSingle<Item>(ds, "Items", out var item));
    Assert.Equal(0, item.Id);
    Assert.True(DataSetMapper.TryMapSingle(ds, row => row.Field<int>("Id"), out var id, 1));
    Assert.Equal(0, id);
  }

  [Fact]
  public void DelegateMapping_UsesTheRequestedTableWithoutRequiringAConstructor()
  {
    using var ds = CreateDataSet();
    var table = ds.Tables[1];
    table.Rows.Add(31, "Second");
    static int Id(DataRow row) => row.Field<int>("Id");

    Assert.Equal(10, DataSetMapper.MapSingle(ds, Id));
    Assert.Equal(31, DataSetMapper.MapSingle(ds, "Items", Id));
    Assert.Equal(31, DataSetMapper.MapOptional(ds, Id, 1));
    Assert.Equal(31, DataSetMapper.MapOptional(ds, "Items", Id));
    Assert.True(DataSetMapper.TryMapSingle(ds, "Items", Id, out var id));
    Assert.Equal(31, id);
    table.Rows.Add(32, "Third");
    Assert.Equal(31, DataSetMapper.MapFirst(ds, "Items", Id));
    Assert.Equal(31, DataSetMapper.MapFirst(ds, Id, 1));
    Assert.Equal(31, DataSetMapper.MapFirstOrDefault(ds, Id, 1));
    Assert.Equal(31, DataSetMapper.MapFirstOrDefault(ds, "Items", Id));
    Assert.Equal(new[] { 31, 32 }, DataSetMapper.MapList(ds, "Items", Id));
    Assert.Equal(new[] { 31, 32 }, DataSetMapper.MapList(ds, Id, 1));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.TryMapSingle(table, Id, out _));
    Assert.Throws<ArgumentNullException>("map", () => DataSetMapper.MapList<int>(table, null!));
  }

  [Fact]
  public void AmbiguousTableName_RequiresAnIndex()
  {
    using var ds = new DataSet();
    ds.Tables.Add("Items", "urn:one");
    ds.Tables.Add("Items", "urn:two");
    var error = Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapList<Item>(ds, "Items"));
    Assert.Contains("ambiguous", error.Message);
    Assert.Empty(DataSetMapper.MapList<Item>(ds, 1));
  }

  [Fact]
  public void ExactCaseTakesPrecedenceWhenTwoNamesDifferOnlyByCase()
  {
    using var ds = new DataSet();
    var first = ds.Tables.Add("Items");
    first.Columns.Add("Id", typeof(int));
    first.Rows.Add(9);
    var second = ds.Tables.Add("ITEMS");
    second.Columns.Add("Id", typeof(int));
    second.Rows.Add(10);
    Assert.Equal(9, DataSetMapper.MapSingle(ds, "Items", row => row.Field<int>("Id")));
    Assert.Equal(10, DataSetMapper.MapSingle(ds, "ITEMS", row => row.Field<int>("Id")));
    Assert.Throws<InvalidOperationException>(() => DataSetMapper.MapList<Item>(ds, "items"));
  }
}
