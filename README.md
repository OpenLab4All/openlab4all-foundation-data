# OpenLab4All.Foundation.Data

**English** · [Español](README.es.md)

Run parameterized ADO.NET commands, map rows and coordinate local transactions. For stored procedures, use `ExecuteProcedureListAsync<T>` to read a list or `ExecuteProcedureAsync` to transform the complete `DataSet`.

Data 2.x targets **.NET Standard 2.1** and uses `OpenLab4All.Foundation.Core` for results. The application supplies the database provider.

- [Install Data and try the API in memory](source/OpenLab4All.Foundation.Data/README.md)
- [Integrate Data into a service or implement a provider](source/OpenLab4All.Foundation.Data/USAGE.md)
- [Read the tests](source/OpenLab4All.Foundation.Data.Tests)

## Build and test

From the repository root, use an SDK that supports the solution and a .NET 10 runtime for the tests. The tests use in-memory readers and provider doubles. They require no database or credentials.

```sh
dotnet build source/OpenLab4All.Foundation.Data.sln -c Release
dotnet test source/OpenLab4All.Foundation.Data.sln -c Release --no-build
```

The build creates a local NuGet package under `source/OpenLab4All.Foundation.Data/bin/Release/`. The DLL and its IntelliSense XML file are in the `netstandard2.1/` subdirectory.

[Apache License 2.0](LICENSE)
