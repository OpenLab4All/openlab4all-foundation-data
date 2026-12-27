# OpenLab4All.Foundation.Data

[English](README.md) · **Español**

Ejecuta comandos parametrizados de ADO.NET, mapea filas y coordina transacciones locales. Para consultar un procedimiento almacenado, usa `ExecuteProcedureListAsync<T>` para obtener una lista o `ExecuteProcedureAsync` para transformar el `DataSet` completo.

Data 2.x tiene como destino **.NET Standard 2.1** y utiliza `OpenLab4All.Foundation.Core` para los resultados. La aplicación proporciona el proveedor de base de datos.

- [Instalar Data y probar la API en memoria](source/OpenLab4All.Foundation.Data/README.es.md)
- [Integrar Data en un servicio o implementar un proveedor](source/OpenLab4All.Foundation.Data/USAGE.es.md)
- [Consultar las pruebas](source/OpenLab4All.Foundation.Data.Tests)

## Compilación y pruebas

Ejecuta los comandos desde la raíz del repositorio con un SDK compatible con la solución y el entorno de ejecución de .NET 10 para las pruebas. Las pruebas utilizan lectores en memoria y dobles de proveedores. No requieren una base de datos ni credenciales.

```sh
dotnet build source/OpenLab4All.Foundation.Data.sln -c Release
dotnet test source/OpenLab4All.Foundation.Data.sln -c Release --no-build
```

La compilación genera el paquete NuGet local en `source/OpenLab4All.Foundation.Data/bin/Release/`. La DLL y el XML de IntelliSense quedan en el subdirectorio `netstandard2.1/`.

[Licencia Apache 2.0](LICENSE)
