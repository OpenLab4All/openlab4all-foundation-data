using System.Data;
using OpenLab4All.Foundation.Data.Mapping;

namespace OpenLab4All.Foundation.Data.Tests;

public class DataRowActivatorCacheTests
{
  private sealed class Item
  {
    public int Id { get; }

    public Item(DataRow row)
    {
      Id = row.Field<int>("Id");
    }
  }

  private readonly struct Key
  {
    public int Id { get; }

    public Key(DataRow row)
    {
      Id = row.Field<int>("Id");
    }
  }

  private sealed class PrivateConstructor
  {
    private PrivateConstructor(DataRow row) { }
  }

  private static DataTable CreateTable(int id)
  {
    var table = new DataTable();
    table.Columns.Add("Id", typeof(int));
    table.Rows.Add(id);
    return table;
  }

  [Fact]
  public void MismoTipo_CreaInstanciasIndependientesConLosValoresActuales()
  {
    using var table = CreateTable(1);
    var first = DataSetMapper.MapSingle<Item>(table);
    table.Rows[0]["Id"] = 2;
    var second = DataSetMapper.MapSingle<Item>(table);

    Assert.NotSame(first, second);
    Assert.Equal(1, first.Id);
    Assert.Equal(2, second.Id);
  }

  [Fact]
  public void TiposDistintos_AdmiteClasesYEstructurasEnLaMismaTabla()
  {
    using var table = CreateTable(27);

    Assert.Equal(27, DataSetMapper.MapSingle<Item>(table).Id);
    Assert.Equal(27, DataSetMapper.MapOptional<Key>(table).Id);
    Assert.Equal(27, Assert.Single(DataSetMapper.MapList<Item>(table)).Id);
  }

  [Fact]
  public void ConstructorDataRowAusenteOPrivado_LanzaMissingMethodException()
  {
    using var table = CreateTable(1);

    Assert.Throws<MissingMethodException>(() => DataSetMapper.MapSingle<object>(table));
    Assert.Throws<MissingMethodException>(() => DataSetMapper.MapOptional<PrivateConstructor>(table));
    Assert.Throws<MissingMethodException>(() => DataSetMapper.MapList<PrivateConstructor>(table));
  }

  [Fact]
  public void ColumnaAusente_PropagaElErrorDelConstructor()
  {
    using var table = CreateTable(1);
    table.Columns[0].ColumnName = "Other";

    Assert.Throws<ArgumentException>(() => DataSetMapper.MapSingle<Item>(table));
  }

  [Fact]
  public void DBNullEnCampoObligatorio_NoSeConvierteEnCero()
  {
    using var table = CreateTable(0);
    table.Rows.Add(DBNull.Value);

    Assert.Throws<InvalidCastException>(() => DataSetMapper.MapList<Item>(table));
    Assert.Equal(0, DataSetMapper.MapFirst<Item>(table).Id);
  }

  [Fact]
  public void MapeosConcurrentes_NoMezclanFilasNiTipos()
  {
    var values = new int[128];

    Parallel.For(0, values.Length, index =>
    {
      using var table = CreateTable(index);
      values[index] = index % 2 == 0
        ? DataSetMapper.MapSingle<Item>(table).Id
        : DataSetMapper.MapSingle<Key>(table).Id;
    });

    Assert.Equal(Enumerable.Range(0, values.Length), values);
  }
}
