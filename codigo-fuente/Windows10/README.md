# Elsebasbro 4.2 · Windows 10 x64 y x86

Panel de mantenimiento en C# con Windows Forms. Los archivos de esta carpeta corresponden a la aplicación publicada en [GitHub Releases](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v4.2.0).

## Compilación

1. Usa Windows con .NET Framework 4.6 o posterior. En Windows 11 necesitas un equipo x64.
2. Conserva los archivos y las carpetas del proyecto juntos. Si descargaste un ZIP, extráelo primero.
3. Abre `Compilar.cmd`. Si prefieres ver la salida del compilador, abre una consola en esta carpeta y escribe `.\Compilar.cmd`.
4. Busca el resultado en `compilado` y elige la edición que corresponda a los bits del sistema operativo.

## Archivos principales

- `Program.cs` inicia el panel y procesa los botones de la interfaz.
- `Core.cs` define el catálogo y la lógica de revisión, aplicación y restauración.
- `Windows.cs` contiene el acceso al Registro, los servicios y las aplicaciones.
- `Cleanup.cs` contiene el borrado directo de temporales. El borrado es permanente.
- `Actions.cs` contiene los ajustes de arranque, segundo plano y efectos.
- `View.cs`, `Home.cs`, `Lists.cs` y `Pages.cs` dibujan el panel.

Los ZIP de código incluyen pruebas aisladas. Los resultados originales se obtuvieron con Mono en Linux. Falta validar todas las operaciones en Windows real. No desactives protecciones del equipo para ejecutar la aplicación.

Los logotipos pertenecen a sus respectivos titulares. Se utilizan para identificar las aplicaciones.
