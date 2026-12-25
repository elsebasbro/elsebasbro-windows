# Elsebasbro 4.2 para Windows

Panel de mantenimiento para Windows 10 y 11. Abre **Optimización** para revisar ajustes recomendados o **Personalizado** para elegir cada cambio. Al abrir la aplicación no se aplica ningún ajuste.

## Descarga manual

| Sistema operativo | Descarga directa |
| --- | --- |
| Windows 11 de 64 bits | [Elsebasbro-4.2-Windows11-x64.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows11-x64.exe) |
| Windows 10 de 64 bits | [Elsebasbro-4.2-Windows10-x64.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x64.exe) |
| Windows 10 de 32 bits | [Elsebasbro-4.2-Windows10-x86.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x86.exe) |

Comprueba el **tipo de sistema** en **Configuración → Sistema → Acerca de**. Elige según los bits de Windows, incluso si tienes Windows de 32 bits en un procesador de 64 bits. Estas ediciones son para procesadores Intel o AMD. No hay una edición para ARM.

Guarda el EXE en Descargas u otra carpeta fuera de Temp y ábrelo con tu cuenta habitual. El programa pide permisos de administrador para operaciones del equipo que los requieren. En Windows 10, puedes usar **Configuración → Compatibilidad del equipo → Comprobar** para consultar lo que detecta el panel sin modificar nada.

## Qué puedes hacer

| Sección | Funciones |
| --- | --- |
| Aplicaciones | Controla la actividad en segundo plano de aplicaciones compatibles o desinstálalas de tu cuenta. |
| Servicios | Consulta la ficha de cada servicio y cambia su tipo de inicio. No interrumpe los servicios en ejecución. |
| Arranque | Elige qué programas compatibles se inician al entrar en Windows. |
| Privacidad | Gestiona permisos, sugerencias y preferencias por categoría. |
| Efectos | Revisa cuatro efectos sugeridos y quince adicionales, con avisos sobre su impacto. |
| Limpieza | Borra directamente el contenido de `%TEMP%` y `%SystemRoot%\Temp` sin filtros de fecha o extensión. Omite archivos bloqueados, enlaces y elementos inaccesibles. |
| Historial | Consulta los resultados y deshaz los ajustes reversibles que no hayan cambiado desde su aplicación. |

Usa **Seleccionar todo** o **Seleccionar grupo** para preparar cambios por lotes. Con el buscador puedes limitar la selección. Los elementos que ya están en el estado elegido se omiten. Revisa los cambios antes de aplicarlos.

**El borrado es permanente.** En Limpieza, marca las carpetas que quieras vaciar, pulsa **Limpiar ahora** y confirma. No se utiliza la Papelera. El historial no recupera archivos ni reinstala aplicaciones. Algunas desinstalaciones pueden borrar datos locales.

## Abrir desde PowerShell

Pega el bloque completo en PowerShell. Detecta la versión de Windows, descarga la edición correspondiente en una carpeta propia dentro de `%LOCALAPPDATA%\Elsebasbro\4.2` y abre el panel. Cada ejecución guarda una copia nueva. Puedes volver a abrir el EXE desde la ruta que muestra la consola.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $os = Get-CimInstance -ClassName Win32_OperatingSystem
    $cpu = Get-CimInstance -ClassName Win32_Processor | Select-Object -First 1
    $build = [int]$os.BuildNumber
    $x64 = [Environment]::Is64BitOperatingSystem
    if ($os.ProductType -ne 1 -or $os.Version -notlike '10.*' -or $null -eq $cpu -or $cpu.Architecture -notin 0,9) {
        throw 'Se requiere Windows 10 u 11 de escritorio para Intel o AMD.'
    }
    if ($build -ge 22000 -and $x64) {
        $name = 'Elsebasbro-4.2-Windows11-x64.exe'
    } elseif ($build -ge 10240 -and $build -le 19045) {
        $name = if ($x64) { 'Elsebasbro-4.2-Windows10-x64.exe' } else { 'Elsebasbro-4.2-Windows10-x86.exe' }
    } else {
        throw 'No hay una edicion compatible con este sistema.'
    }
    $base = 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0'
    $dir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) ('Elsebasbro\4.2\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $exe = Join-Path $dir $name
    Write-Host "Descargando $name desde GitHub..."
    Invoke-WebRequest -UseBasicParsing -Uri "$base/$name" -OutFile $exe
    Write-Host "Guardado en $exe"
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
```

También puedes descargar el [iniciador opcional de PowerShell](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Iniciar-Elsebasbro.ps1). Este archivo pide confirmación antes de abrir el panel. Si tu equipo bloquea los scripts, usa la descarga manual.

## Compatibilidad y pruebas

Los ejecutables son portátiles y no tienen firma digital. Se realizaron pruebas de lógica e interfaz en Linux con Mono, incluida emulación x86. La validación completa en equipos Windows sigue pendiente. Guarda tus archivos y revisa cada acción antes de confirmar. Respeta las restricciones de seguridad de tu equipo.

[Versión 4.2](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v4.2.0) · [Consola anterior 3.0](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v3.0.0)
