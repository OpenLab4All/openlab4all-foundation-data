# OpenLab4All.Foundation.Data

[English](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1223.1/source/OpenLab4All.Foundation.Data/README.md) · **Español** · [Guía de integración](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1223.1/source/OpenLab4All.Foundation.Data/USAGE.es.md)

Utiliza una API común de ADO.NET para consultas, escrituras, valores escalares y transacciones. Mapea resultados desde cualquier lector compatible. Data 2.x tiene como destino **.NET Standard 2.1**. NuGet resuelve `OpenLab4All.Foundation.Core` 2.26.1223.1 o posterior. Elige por separado el controlador y el adaptador de base de datos.

## Instalación

Para una compilación local, coloca los paquetes de Data y Core en una carpeta `packages` junto al proyecto de la aplicación. Ejecuta este comando desde el directorio del proyecto y reemplaza la versión del ejemplo por la que figura en el paquete de Data.

```sh
dotnet add package OpenLab4All.Foundation.Data --source ./packages --version 2.26.1223.1
```

Si utilizas un origen configurado que contiene ambos paquetes, omite `--source ./packages` y elige la versión 2.x de Data disponible.

## Inicio rápido

Ejecuta este ejemplo de consola de .NET 10 sin una base de datos. El producto con cero unidades en inventario tiene una fila. El programa muestra `Quantity = 0`. Elimina la llamada a `Rows.Add` para probar el caso en que el producto no existe.

```csharp
using System;
using System.Data;
using OpenLab4All.Foundation.Data.Mapping;

using var stock = new DataTable();
stock.Columns.Add("ProductId", typeof(int));
stock.Columns.Add("Quantity", typeof(int));
stock.Rows.Add(42, 0);

using var reader = stock.CreateDataReader();
using var data = await DataSetLoader.LoadAsync(reader);

if (DataSetMapper.TryMapSingle(data, row => row.Field<int>("Quantity"), out var quantity))
  Console.WriteLine($"Quantity = {quantity}");
else
  Console.WriteLine("No matching product.");
```

`TryMapSingle` devuelve false si la tabla está vacía y lanza una excepción si encuentra más de una fila. La [guía de integración](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1223.1/source/OpenLab4All.Foundation.Data/USAGE.es.md) muestra cómo utilizar un proveedor, pasar parámetros, leer resultados de Core y confirmar una transacción.

## Elección de la operación

| Tarea | Punto de entrada |
|---|---|
| Comprobar una conexión | `IDataAccess.TestConnectionAsync` |
| Describir una consulta o un procedimiento almacenado | `DataCommand.Text`, `DataCommand.Procedure` |
| Cargar una o varias tablas | `ExecuteDataSetAsync`, `DataSetLoader.LoadAsync` |
| Mapear una fila o una lista | `DataSetMapper.MapSingle`, `MapFirst`, `MapList` |
| Leer un escalar obligatorio u opcional | `ExecuteScalarAsync<T>`, `ExecuteScalarOptionalAsync<T>` |
| Escribir y consultar la cantidad de filas afectadas | `ExecuteNonQueryAsync` |
| Procesar las filas a medida que llegan | `IDataReaderAccess.ExecuteReaderAsync` |
| Agrupar comandos en una conexión | `ITransactionalDataAccess.BeginTransactionAsync` |

También hay versiones síncronas. Comprueba `Success` antes de leer `Data`. Una advertencia indica un resultado exitoso con un mensaje. El acceso directo al lector y las transacciones son capacidades opcionales del proveedor.

## Documentación y licencia

Los enlaces a la guía y al otro idioma apuntan a la etiqueta `v2.26.1223.1`. La raíz del paquete incluye los archivos README y USAGE en inglés y español para la versión instalada. Un archivo XML separado junto a la DLL proporciona la ayuda de IntelliSense.

[Código fuente](https://github.com/OpenLab4All/openlab4all-foundation-data) · [Licencia Apache 2.0](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/main/LICENSE)
