# OpenLab4All.Foundation.Data

**English** · [Español](README.es.md)

Run parameterized ADO.NET commands, map rows and coordinate local transactions using a common API. Data 2.x targets **.NET Standard 2.1** and uses `OpenLab4All.Foundation.Core` for results. Your application supplies the database provider.

- [Install Data and try the API in memory](source/OpenLab4All.Foundation.Data/README.md)
- [Integrate Data into a service or implement a provider](source/OpenLab4All.Foundation.Data/USAGE.md)
- [Read the tests](source/OpenLab4All.Foundation.Data.Tests)

## Build and test

From the repository root, use the .NET 10 SDK. The tests use in-memory readers and provider doubles. They require no database or credentials.

```sh
dotnet build source/OpenLab4All.Foundation.Data.sln -c Release
dotnet test source/OpenLab4All.Foundation.Data.sln -c Release --no-build
```

The build creates a local NuGet package under `source/OpenLab4All.Foundation.Data/bin/Release/`. The DLL and its IntelliSense XML file are in the `netstandard2.1/` subdirectory.

## Package version

The build uses the local date and a revision, in the form `2.yy.Mdd.revision`. For example, the first build on December 23, 2026 is `2.26.1223.1`. The month has no leading zero and the day always has two digits. The revision defaults to `1`. For another release on the same date, pass `-p:ReleaseRevision=2` to the build and publish commands. Use the same revision for both commands.

[Apache License 2.0](LICENSE)
