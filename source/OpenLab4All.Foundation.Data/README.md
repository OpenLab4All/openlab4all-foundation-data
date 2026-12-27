# OpenLab4All.Foundation.Data

**English** · [Español](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1226.1/source/OpenLab4All.Foundation.Data/README.es.md) · [Integration guide](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1226.1/source/OpenLab4All.Foundation.Data/USAGE.md)

Use one ADO.NET API for queries, writes, scalar values and transactions. Map results from any compatible reader. Data 2.x targets **.NET Standard 2.1**. NuGet resolves `OpenLab4All.Foundation.Core` 2.26.1224.1 or later. Choose a database driver and adapter separately.

## Install

Run this command from the project directory with NuGet.org configured as a package source.

```sh
dotnet add package OpenLab4All.Foundation.Data --version 2.26.1226.1
```

## Quick start

Run this .NET 10 console example without a database. A product with zero units in stock still has a row. The program prints `Quantity = 0`. Remove the call to `Rows.Add` to exercise the missing-product case.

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

`TryMapSingle` returns false for an empty table and throws if more than one row matches. The [integration guide](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/v2.26.1226.1/source/OpenLab4All.Foundation.Data/USAGE.md) shows how to use a provider, pass parameters, read Core results and commit a transaction.

## Choose an operation

| Task | Entry point |
|---|---|
| Read a list from the first table of a stored procedure | `ExecuteProcedureListAsync<T>` |
| Transform the complete `DataSet` from a stored procedure | `ExecuteProcedureAsync<T>` |
| Check a connection | `IDataAccess.TestConnectionAsync` |
| Describe a query or stored procedure | `DataCommand.Text`, `DataCommand.Procedure` |
| Load one or more tables | `ExecuteDataSetAsync`, `DataSetLoader.LoadAsync` |
| Map one row or a list | `DataSetMapper.MapSingle`, `MapFirst`, `MapList` |
| Read a required or optional scalar | `ExecuteScalarAsync<T>`, `ExecuteScalarOptionalAsync<T>` |
| Write and check the affected row count | `ExecuteNonQueryAsync` |
| Process rows as they arrive | `IDataReaderAccess.ExecuteReaderAsync` |
| Group commands on one connection | `ITransactionalDataAccess.BeginTransactionAsync` |

Import `OpenLab4All.Foundation.Data.Extensions` to call the first two methods on `IDataAccess` or `IDataTransaction`. The list mapper calls a public `T(DataRow)` constructor for each row. An empty first table yields an empty list. A missing table produces a failure.

Check `Success` before reading `Data`. A warning is a successful result with a message. Reader and transaction support are optional provider capabilities.

## Documentation and license

The package root includes the English and Spanish README and USAGE files for your installed version. A separate XML file beside the DLL provides IntelliSense help.

[Source](https://github.com/OpenLab4All/openlab4all-foundation-data) · [Apache License 2.0](https://github.com/OpenLab4All/openlab4all-foundation-data/blob/main/LICENSE)
