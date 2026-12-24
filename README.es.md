# OpenLab4All.Foundation.Data

[English](README.md) · **Español**

Ejecuta comandos parametrizados de ADO.NET, mapea filas y coordina transacciones locales mediante una API común. Data 2.x tiene como destino **.NET Standard 2.1** y utiliza `OpenLab4All.Foundation.Core` para los resultados. La aplicación proporciona el proveedor de base de datos.

- [Instalar Data y probar la API en memoria](source/OpenLab4All.Foundation.Data/README.es.md)
- [Integrar Data en un servicio o implementar un proveedor](source/OpenLab4All.Foundation.Data/USAGE.es.md)
- [Consultar las pruebas](source/OpenLab4All.Foundation.Data.Tests)

## Compilación y pruebas

Ejecuta los comandos desde la raíz del repositorio con el SDK de .NET 10. Las pruebas utilizan lectores en memoria y dobles de proveedores. No requieren una base de datos ni credenciales.

```sh
dotnet build source/OpenLab4All.Foundation.Data.sln -c Release
dotnet test source/OpenLab4All.Foundation.Data.sln -c Release --no-build
```

La compilación genera el paquete NuGet local en `source/OpenLab4All.Foundation.Data/bin/Release/`. La DLL y el XML de IntelliSense quedan en el subdirectorio `netstandard2.1/`.

## Versión del paquete

La compilación utiliza la fecha local y una revisión con el formato `2.yy.Mdd.revisión`. Por ejemplo, la primera compilación del 23 de diciembre de 2026 genera `2.26.1223.1`. El mes se escribe sin cero inicial y el día siempre tiene dos dígitos. La revisión predeterminada es `1`. Para otra publicación en la misma fecha, agrega `-p:ReleaseRevision=2` a los comandos de compilación y publicación. Usa la misma revisión en ambos comandos.

[Licencia Apache 2.0](LICENSE)
