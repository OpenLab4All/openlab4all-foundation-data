# Integración de OpenLab4All.Foundation.Data 2.x

[English](USAGE.md) · **Español** · [Instalación e inicio rápido](README.es.md)

Data tiene como destino .NET Standard 2.1. Los ejemplos usan un proyecto de .NET 10 con análisis de nulabilidad habilitado. Coloca estas directivas al inicio del archivo y los métodos dentro de una clase de servicio. La aplicación proporciona un proveedor configurado, los comandos y el token de cancelación.

```csharp
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using OpenLab4All.Foundation.Core;
using OpenLab4All.Foundation.Data.Abstractions;
using OpenLab4All.Foundation.Data.Commands;
using OpenLab4All.Foundation.Data.Conversion;
using OpenLab4All.Foundation.Data.Execution;
using OpenLab4All.Foundation.Data.Extensions;
using OpenLab4All.Foundation.Data.Mapping;
```

## Elección del contrato del proveedor

Inyecta `IDataAccess` para comprobar conexiones, obtener valores escalares, escribir y consultar tablas. Utiliza `IDataReaderAccess` cuando el servicio necesite un lector abierto o `ITransactionalDataAccess` cuando varios comandos deban compartir una transacción local. Un proveedor puede implementar las interfaces directamente.

Para crear un adaptador, hereda de `DbDataAccess` y reutiliza la ejecución de comandos y la gestión de lectores. Elige `TransactionalDbDataAccess` si el controlador también admite transacciones locales. El ejemplo siguiente es una clase independiente. Pásale una fábrica de ADO.NET y una configuración que correspondan al mismo proveedor. Cada llamada debe crear una conexión nueva y cerrada o un parámetro nuevo.

```csharp
sealed class InventoryAccess : TransactionalDbDataAccess
{
  private readonly DbProviderFactory _factory;
  private readonly IConnectionString _settings;

  public InventoryAccess(DbProviderFactory factory, IConnectionString settings)
  {
    _factory = factory;
    _settings = settings;
  }

  protected override DbConnection CreateConnection()
  {
    var connection = _factory.CreateConnection()
      ?? throw new NotSupportedException("This factory cannot create a connection.");
    try
    {
      connection.ConnectionString = _settings.Build();
      return connection;
    }
    catch
    {
      connection.Dispose();
      throw;
    }
  }

  public override DbParameter CreateParameter()
    => _factory.CreateParameter()
      ?? throw new NotSupportedException("This factory cannot create a parameter.");
}
```

Utiliza `IConnectionString.Build()` únicamente para configurar la conexión. Evita incluir credenciales y cadenas de conexión en mensajes y registros. Para diagnóstico, `ConnectionStringBase` ofrece `BuildRedacted()` y `GetKeyValues()` con una lista fija de opciones configuradas explícitamente. Las implementaciones independientes también deben excluir los secretos. Las excepciones del proveedor pueden contener información confidencial.

## Enlazar parámetros y leer un escalar

Esta consulta supone que la cantidad es entera y que el proveedor acepta marcadores con nombre. Adapta el SQL y la sintaxis de los parámetros al controlador. Para el enlace por posición, pasa `null` como nombre a `CreateParameter` y proporciona los parámetros en el orden de los marcadores.

```csharp
static async Task ShowStockAsync(IDataAccess db, int id, CancellationToken token)
{
  var parameter = db.CreateParameter("@id", DbType.Int32, id);
  var query = DataCommand.Text(
    "SELECT Quantity FROM Stock WHERE ProductId = @id",
    new[] { parameter }, commandTimeoutSeconds: 30);

  var result = await db.ExecuteScalarOptionalAsync<int>(query, token);
  if (!result.Success)
  {
    Console.Error.WriteLine(result.Message);
    return;
  }
  if (result.Severity == eResultSeverity.Warning)
    Console.WriteLine(result.Message);

  var cell = result.Data;
  Console.WriteLine(cell.State switch
  {
    ScalarState.NoRow => "Product not found.",
    ScalarState.DbNull => "Quantity not recorded.",
    _ => $"Quantity = {cell.Value}"
  });
}
```

| Resultado opcional exitoso | Significado |
|---|---|
| `ScalarState.NoRow` | El proveedor devolvió una referencia nula. |
| `ScalarState.DbNull` | La primera celda contenía `DBNull.Value`. |
| `ScalarState.Value` | Lee `Value`. Cero y false son valores válidos. |

Leer `Value` cuando `HasValue` es false genera una excepción. Utiliza `ExecuteScalarAsync<T>` para un valor obligatorio. La implementación común trata ambos estados de ausencia como fallos, incluso con tipos anulables. `ScalarConverter` usa la referencia cultural invariable para las conversiones. Si una conversión falla, la ejecución devuelve un resultado fallido. Al llamar directamente al conversor, la excepción se propaga.

### Gestión de comandos y parámetros

- Utiliza `DataCommand.Text` para SQL y `DataCommand.Procedure` para el nombre de un procedimiento si el controlador lo admite. Pasa las entradas del usuario como valores de parámetros. El adaptador recibe el texto del comando sin modificar.
- Crea los parámetros con el proveedor que ejecutará la operación. La extensión convierte una entrada nula en `DBNull.Value`. Define dirección, tamaño, precisión y escala según el contrato de la base de datos. La dirección predeterminada es `Input`.
- El comando copia la secuencia y conserva los objetos de parámetros nativos. Lee los valores de salida y retorno al terminar la operación. Utiliza parámetros nuevos para llamadas concurrentes.
- Un tiempo de espera nulo conserva el valor predeterminado del controlador. El cero se transmite tal cual y los valores negativos se rechazan. El tiempo de espera de conexión se configura por separado.

## Llamar a un procedimiento almacenado

Importa `OpenLab4All.Foundation.Data.Extensions`. Ambas extensiones funcionan con `IDataAccess` y con una transacción `IDataTransaction` activa. El proveedor debe admitir `CommandType.StoredProcedure`. Usa el nombre del procedimiento que espera el proveedor y pasa los valores mediante parámetros.

### Obtener una lista tipada

Usa `ExecuteProcedureListAsync<T>` cuando cada fila de la primera tabla represente un elemento. Estos ejemplos esperan un entero `Id` y una cadena `Name` que admite nulos. El constructor público `Item(DataRow)` define cómo leer cada columna.

```csharp
sealed record Item(int Id, string? Name)
{
  public Item(DataRow row)
    : this(row.Field<int>("Id"), row.Field<string?>("Name")) { }
}

static Task<Result<List<Item>>> ReadItemsAsync(IDataAccess db, CancellationToken token)
  => db.ExecuteProcedureListAsync<Item>("inventory.ReadItems", cancellationToken: token);

static Task<Result<List<Item>>> ReadByCategoryAsync(
  IDataAccess db, int categoryId, CancellationToken token)
  => db.ExecuteProcedureListAsync<Item>("inventory.ReadByCategory",
    [db.CreateParameter("@categoryId", DbType.Int32, categoryId)],
    commandTimeoutSeconds: 30, cancellationToken: token);
```

La lista conserva el orden de las filas y los duplicados. Si la primera tabla está vacía, la operación devuelve una lista vacía con éxito aunque otra tabla contenga filas. La operación falla si falta la primera tabla, si al mapear una fila falta el constructor o si el valor de una columna es incompatible. Comprueba `Success` antes de usar la lista.

### Aplicar un mapeo personalizado

Usa `ExecuteProcedureAsync` para elegir otra tabla, combinar tablas o aplicar una regla a varias filas. En este ejemplo, el procedimiento devuelve los lotes en orden. La última fila debe contener un resumen y es válido que la cantidad de filas insertadas sea cero.

```csharp
static Task<Result<(int Batch, int Inserted)>> ReadSummaryAsync(
  IDataAccess db, int importId, CancellationToken token)
  => db.ExecuteProcedureAsync("inventory.ReadImportSummary", ReadLastBatch,
    [db.CreateParameter("@importId", DbType.Int32, importId)],
    cancellationToken: token);

static (int Batch, int Inserted) ReadLastBatch(DataSet data)
{
  if (data.Tables.Count == 0 || data.Tables[0].Rows.Count == 0)
    throw new DataException("Expected a batch summary.");

  var row = data.Tables[0].Rows[^1];
  return (row.Field<int>("Batch"), row.Field<int>("Inserted"));
}
```

Si falla el proveedor, la extensión omite la función de mapeo y conserva la severidad, el mensaje y la excepción originales. Si el mapeo tiene éxito, conserva las advertencias. Si la función lanza una excepción de mapeo, el resultado indica un fallo y `Error` contiene esa excepción. La extensión no repite la llamada. El mapeo puede fallar después de que el procedimiento haya escrito datos.

Ambas extensiones cargan el `DataSet` completo antes de mapear. Para resultados grandes, considera usar un lector. Si el procedimiento solo informa la cantidad de filas afectadas, pasa `DataCommand.Procedure(...)` a `ExecuteNonQueryAsync`.

## Mapear tablas y filas

La consulta siguiente debe devolver una primera tabla con una columna entera `ProductId`. La extensión invoca el mapeador solo después de una carga exitosa. Conserva la severidad y el mensaje en caso de éxito, transmite el fallo original y convierte las excepciones del mapeo en resultados fallidos.

```csharp
static Task<Result<List<int>>> ReadProductIdsAsync(
  IDataAccess db, DataCommand query, CancellationToken token)
{
  return db.ExecuteDataSetAsync(query,
    data => DataSetMapper.MapList(data, row => row.Field<int>("ProductId")),
    token);
}
```

Selecciona una tabla por índice desde cero (0 por defecto), por nombre o pasando un `DataTable`. La coincidencia exacta del nombre tiene prioridad. Utiliza el índice para nombres ambiguos. Una tabla inexistente es un error incluso cuando se admiten tablas vacías. Proporciona un delegado como `row => row.Field<int>("ProductId")` o define en el modelo un constructor público que reciba un `DataRow`.

| Método | Tabla vacía | Una fila | Varias filas |
|---|---|---|---|
| `MapSingle<T>` | Excepción | Valor | Excepción |
| `MapFirst<T>` | Excepción | Valor | Primera |
| `MapOptional<T>` | `default(T)` | Valor | Excepción |
| `MapFirstOrDefault<T>` | `default(T)` | Valor | Primera |
| `TryMapSingle<T>` | false | true y valor | Excepción |
| `MapList<T>` | Lista vacía | Un elemento | Todas en orden |

Utiliza `TryMapSingle` para distinguir la ausencia de fila de un valor predeterminado válido. Las llamadas directas al mapeador propagan errores de esquema, cantidad de filas y conversión.

`DataSetLoader.LoadAsync` comienza antes de la primera fila del resultado actual. Conserva las tablas con columnas aunque estén vacías, omite los resultados sin columnas y asigna los nombres `Table`, `Table1`, `Table2`, etc. Cuando utilizas el cargador directamente, te corresponde liberar el lector.

## Procesar un lector

Utiliza una función de devolución de llamada para resultados grandes. Este ejemplo lee el primer resultado y espera una columna decimal `Amount` sin valores nulos. Para leer otros resultados, avanza una vez con `NextResultAsync` al terminar cada uno. Completa la lectura antes de devolver el valor. La implementación común libera el lector al terminar la función.

```csharp
static Task<Result<decimal>> SumAmountsAsync(
  IDataReaderAccess db, DataCommand query, CancellationToken token)
{
  return db.ExecuteReaderAsync(query, async (reader, ct) =>
  {
    int column = reader.GetOrdinal("Amount");
    decimal total = 0m;
    while (await reader.ReadAsync(ct))
      total += reader.GetDecimal(column);
    return total;
  }, token);
}
```

## Escribir y confirmar

`ExecuteNonQueryAsync` conserva la cantidad de filas que informa el proveedor. Cero puede ser un resultado exitoso y −1 puede indicar que el recuento no está disponible. La regla de negocio del ejemplo exige exactamente una fila afectada por comando. Utilízala solo si los comandos informan recuentos fiables.

```csharp
static async Task<Result> SavePairAsync(ITransactionalDataAccess db,
  DataCommand first, DataCommand second, CancellationToken token)
{
  var started = await db.BeginTransactionAsync(token);
  if (!started.Success)
    return started.WithoutData();

  await using var transaction = started.Data
    ?? throw new InvalidOperationException("The provider returned no transaction.");
  if (started.Severity == eResultSeverity.Warning)
    Console.WriteLine(started.Message);

  foreach (var command in new[] { first, second })
  {
    var write = await transaction.ExecuteNonQueryAsync(command, token);
    if (!write.Success)
      return write.WithoutData();
    if (write.Severity == eResultSeverity.Warning)
      Console.WriteLine(write.Message);
    if (write.Data != 1)
      return Result.Fail("Expected exactly one affected row.");
  }

  return await transaction.CommitAsync(token);
}
```

Comprueba el resultado de la confirmación antes de comunicar el éxito. Ejecuta todos los comandos relacionados a través de la misma instancia de transacción y en secuencia. El nivel de aislamiento predeterminado es `IsolationLevel.Unspecified`. Llama explícitamente a `RollbackAsync` cuando necesites conocer su resultado. La implementación común revierte una transacción pendiente al liberar sus recursos. Un fallo durante la reversión o la liberación puede generar una excepción.

Una vez que el proveedor recibe la solicitud de confirmación o reversión, la implementación común rechaza comandos e intentos de finalización adicionales. Si vence el tiempo de espera o se cancela la operación durante la confirmación, el estado de la base de datos puede quedar incierto. Verifica qué sucedió antes de intentar otra escritura.

## Manejo de resultados y cancelación

- Comprueba `Success` antes de usar `Data`. `Info` (1) y `Warning` (2) indican éxito. Muestra el mensaje de advertencia. `Error` (3) y `Critical` (4) indican fallo. Al transformar un resultado, conserva la severidad, el mensaje y la excepción originales.
- Los argumentos inválidos pueden generar excepciones antes de ejecutar el comando. La implementación común devuelve un fallo con la excepción original si el proveedor falla o vence el tiempo de espera. Un resultado exitoso puede contener una tabla vacía o un recuento de cero.
- Pasa el token del llamador a cada operación asíncrona. Deja que la cancelación solicitada se propague mediante `OperationCanceledException`. La cancelación es independiente de la severidad del resultado. La capacidad del controlador determina cuándo se puede detener un comando en ejecución.

## Migración desde Data 1.x

Para consultas de texto, combina `DataCommand.Text` con `ExecuteDataSet` o `ExecuteDataSetAsync`. Para procedimientos almacenados, elige `ExecuteProcedureListAsync<T>` o `ExecuteProcedureAsync` según el mapeo. Si necesitas el `DataSet` original o una ejecución síncrona, usa `DataCommand.Procedure` con `ExecuteDataSetAsync` o `ExecuteDataSet`. Utiliza `MapFirst` o `MapFirstOrDefault` donde antes se tomaba la primera fila. Revisa las consultas escalares que utilizaban un valor predeterminado ante la ausencia de datos. El adaptador del proveedor debe implementar los contratos 2.x.

## Consultar esta guía desde otro proyecto

Ejecuta `dotnet nuget locals global-packages --list`. En ese directorio, abre `openlab4all.foundation.data/<version>/USAGE.es.md` para la versión instalada. Los archivos README y USAGE de ambos idiomas están en la raíz del paquete. IntelliSense lee el XML junto a la DLL en `lib/netstandard2.1/`. El proyecto consumidor determina si se copia el XML por separado a su directorio de salida.

Para un agente de programación, añade esta instrucción en el `AGENTS.md` del proyecto consumidor.

> Antes de utilizar OpenLab4All.Foundation.Data, lee USAGE.es.md del paquete instalado. Respeta sus reglas de gestión de parámetros, estados escalares, recuentos de filas, finalización de transacciones y cancelación.
