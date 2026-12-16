# Elsebasbro 3.0 para Windows

Consola de mantenimiento que se ejecuta localmente. Abre un menú: tú eliges qué revisar o cambiar. No necesitas iniciar sesión para descargarla.

## ¿Qué hace?

| Menú | Función |
| --- | --- |
| **1 · Servicios de Windows** | Revisa y permite desactivar servicios seleccionados. Xbox y biometría tienen opciones separadas. |
| **2 · Archivos temporales** | Limpia temporales. Los archivos que borra no pasan por la Papelera. |
| **3 · Aplicaciones** | Revisa aplicaciones incluidas en el menú, con opciones para Xbox y OneDrive. |
| **4 · Privacidad y permisos** | Ajusta ciertos permisos y opciones de diagnóstico de Windows. |
| **V / R / L** | Ver servicios, restaurar servicios y consultar el registro. Restaurar servicios no recupera archivos borrados. |

## Descarga manual

En [GitHub Releases](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v3.0.0) elige el `.exe` de **Windows 10 (32 o 64 bits)** o **Windows 11 (64 bits Intel/AMD)**. Revisa tu versión en **Configuración → Sistema → Acerca de → Tipo de sistema**. No hay versión para ARM ni Windows 7/8.

## Abrir desde PowerShell

Pega **todo el bloque** en PowerShell. Descarga el `.exe` compatible y abre el menú directamente. No requiere ejecutar un archivo `.ps1`, no cambia la política de ejecución y no selecciona opciones de mantenimiento.

```powershell
& {
    $os = Get-CimInstance Win32_OperatingSystem -ErrorAction Stop
    $cpu = Get-CimInstance Win32_Processor -ErrorAction Stop | Select-Object -First 1
    if ($os.ProductType -ne 1 -or $os.Version -notlike '10.*' -or $cpu.Architecture -notin 0,9) {
        throw 'Compatible solo con Windows 10/11 para Intel o AMD.'
    }
    $win = if ([int]$os.BuildNumber -ge 22000) { '11' } else { '10' }
    $arch = if ([Environment]::Is64BitOperatingSystem) { 'x64' } else { 'x86' }
    $name = "Elsebasbro-3.0-Windows$win-$arch.exe"
    $dir = Join-Path $env:TEMP ('Elsebasbro-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir -ErrorAction Stop | Out-Null
    $exe = Join-Path $dir $name
    Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/elsebasbro/elsebasbro-windows/releases/download/v3.0.0/$name" -OutFile $exe -ErrorAction Stop
    Start-Process -FilePath $exe -WorkingDirectory $dir -ErrorAction Stop
}
```

Si tienes un equipo administrado que bloquea la aplicación, respeta esa restricción y consulta a tu administrador. También puedes usar la descarga manual de arriba.

**Antes de cambiar el sistema:** prueba en un equipo de pruebas, guarda la configuración original y usa permisos de administrador solo cuando corresponda. Conserva las funciones que uses, como Windows Hello, la ubicación o Xbox.
