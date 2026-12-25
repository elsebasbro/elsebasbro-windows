# Elsebasbro 4.2 para Windows

Panel de mantenimiento para Windows 10 y 11. Abre **Optimización** para revisar ajustes recomendados o **Personalizado** para elegir cada cambio. Al abrir la aplicación no se aplica ningún ajuste.

[Descargas](#descarga-manual) · [PowerShell](#abrir-desde-powershell) · [Código fuente](#código-fuente) · [Funciones](#qué-puedes-hacer)

## Descarga manual

| Sistema operativo | Descarga directa |
| --- | --- |
| Windows 11 de 64 bits | [Elsebasbro-4.2-Windows11-x64.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows11-x64.exe) |
| Windows 10 de 64 bits | [Elsebasbro-4.2-Windows10-x64.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x64.exe) |
| Windows 10 de 32 bits | [Elsebasbro-4.2-Windows10-x86.exe](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x86.exe) |

Comprueba el **tipo de sistema** en **Configuración → Sistema → Acerca de**. Elige según los bits de Windows, incluso si tienes Windows de 32 bits en un procesador de 64 bits. Estas ediciones son para procesadores Intel o AMD. No hay una edición para ARM.

Guarda el EXE en Descargas u otra carpeta fuera de Temp y ábrelo con tu cuenta habitual. El programa pide permisos de administrador para operaciones del equipo que los requieren. En Windows 10, puedes usar **Configuración → Compatibilidad del equipo → Comprobar** para consultar lo que detecta el panel sin modificar nada.

## Código fuente

| Edición | Explorar el código C# | Descargar para compilar |
| --- | --- | --- |
| Windows 11 · 64 bits | [Ver código](https://github.com/elsebasbro/elsebasbro-windows/tree/main/codigo-fuente/Windows11) | [Fuente x64 en ZIP](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows11-x64-fuente.zip) |
| Windows 10 · 64 bits | [Ver código](https://github.com/elsebasbro/elsebasbro-windows/tree/main/codigo-fuente/Windows10) | [Fuente x64 en ZIP](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x64-fuente.zip) |
| Windows 10 · 32 bits | [Ver código](https://github.com/elsebasbro/elsebasbro-windows/tree/main/codigo-fuente/Windows10) | [Fuente x86 en ZIP](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Elsebasbro-4.2-Windows10-x86-fuente.zip) |

Las ediciones de Windows 10 comparten los mismos archivos C#. Cada ZIP selecciona su arquitectura al compilar. Windows 11 utiliza su propio código. Los paquetes incluyen los recursos, las pruebas y las instrucciones de compilación, sin ejecutables precompilados.

Extrae el ZIP y abre `Compilar.cmd` en Windows. El EXE se genera en la carpeta `compilado`. Puedes revisar [el iniciador de PowerShell](https://github.com/elsebasbro/elsebasbro-windows/blob/main/Iniciar-Elsebasbro.ps1) por separado.

Los nombres y logotipos de las aplicaciones pertenecen a sus respectivos titulares. Se utilizan para identificar las aplicaciones del catálogo.

## Abrir desde PowerShell

1. Abre **Windows PowerShell** o **PowerShell** con tu cuenta habitual.
2. Copia el bloque automático completo o despliega el de tu edición. Pégalo en la consola y pulsa Entrar.
3. Se descargará un único EXE en `%LOCALAPPDATA%\Elsebasbro\4.2`, dentro de una carpeta nueva. La consola mostrará la ruta y abrirá el panel. Puedes guardar ese EXE para usarlo de nuevo.

La selección depende del sistema operativo, incluso si abres PowerShell de 32 bits en un equipo de 64 bits. El iniciador no requiere WMI ni modifica la política de ejecución. Si el dispositivo está administrado, respeta las restricciones del administrador.

<details open>
<summary><strong>Automático · detecta Windows y la arquitectura</strong></summary>

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $vista = if ([Environment]::Is64BitOperatingSystem) { 'Registry64' } else { 'Registry32' }
    $hive = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $vista)
    $os = $null
    try {
        $os = $hive.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion')
        $build = [int]$os.GetValue('CurrentBuildNumber')
        $tipo = $os.GetValue('InstallationType')
    } finally {
        if ($os) { $os.Dispose() }
        $hive.Dispose()
    }
    $cpu = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    if ($tipo -ne 'Client' -or $cpu -notin 'x86','AMD64') { throw 'Solo para Windows de escritorio Intel o AMD.' }
    $x64 = $vista -eq 'Registry64'
    if ($build -ge 22000 -and $x64) { $edicion = 'Windows11-x64' }
    elseif ($build -ge 10240 -and $build -le 19045 -and $x64) { $edicion = 'Windows10-x64' }
    elseif ($build -ge 10240 -and $build -le 19045) { $edicion = 'Windows10-x86' }
    else { throw 'No hay una edicion compatible con este sistema.' }
    $nombre = "Elsebasbro-4.2-$edicion.exe"
    $base = 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0'
    $dir = Join-Path $env:LOCALAPPDATA ('Elsebasbro\4.2\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $exe = Join-Path $dir $nombre
    $tls = [Net.ServicePointManager]::SecurityProtocol
    try {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 }
        Invoke-WebRequest -UseBasicParsing -Uri "$base/$nombre" -OutFile $exe
    } finally {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = $tls }
    }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($info.ProductName -ne 'Elsebasbro' -or $info.FileVersion -ne '4.2.0.0') { throw 'Archivo no reconocido. No se abrio.' }
    Write-Host "Descargado en $exe"
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
```

</details>

<details>
<summary><strong>Windows 11 · 64 bits</strong></summary>

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $vista = if ([Environment]::Is64BitOperatingSystem) { 'Registry64' } else { 'Registry32' }
    $hive = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $vista)
    $os = $null
    try {
        $os = $hive.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion')
        $build = [int]$os.GetValue('CurrentBuildNumber')
        $tipo = $os.GetValue('InstallationType')
    } finally {
        if ($os) { $os.Dispose() }
        $hive.Dispose()
    }
    $cpu = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    if ($tipo -ne 'Client' -or $cpu -notin 'x86','AMD64') { throw 'Solo para Windows de escritorio Intel o AMD.' }
    $x64 = $vista -eq 'Registry64'
    if ($build -lt 22000 -or -not $x64) { throw 'Este bloque solo sirve para Windows11-x64. Usa el automatico.' }
    $nombre = 'Elsebasbro-4.2-Windows11-x64.exe'
    $base = 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0'
    $dir = Join-Path $env:LOCALAPPDATA ('Elsebasbro\4.2\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $exe = Join-Path $dir $nombre
    $tls = [Net.ServicePointManager]::SecurityProtocol
    try {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 }
        Invoke-WebRequest -UseBasicParsing -Uri "$base/$nombre" -OutFile $exe
    } finally {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = $tls }
    }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($info.ProductName -ne 'Elsebasbro' -or $info.FileVersion -ne '4.2.0.0') { throw 'Archivo no reconocido. No se abrio.' }
    Write-Host "Descargado en $exe"
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
```

</details>

<details>
<summary><strong>Windows 10 · 64 bits</strong></summary>

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $vista = if ([Environment]::Is64BitOperatingSystem) { 'Registry64' } else { 'Registry32' }
    $hive = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $vista)
    $os = $null
    try {
        $os = $hive.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion')
        $build = [int]$os.GetValue('CurrentBuildNumber')
        $tipo = $os.GetValue('InstallationType')
    } finally {
        if ($os) { $os.Dispose() }
        $hive.Dispose()
    }
    $cpu = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    if ($tipo -ne 'Client' -or $cpu -notin 'x86','AMD64') { throw 'Solo para Windows de escritorio Intel o AMD.' }
    $x64 = $vista -eq 'Registry64'
    if ($build -lt 10240 -or $build -gt 19045 -or -not $x64) { throw 'Este bloque solo sirve para Windows10-x64. Usa el automatico.' }
    $nombre = 'Elsebasbro-4.2-Windows10-x64.exe'
    $base = 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0'
    $dir = Join-Path $env:LOCALAPPDATA ('Elsebasbro\4.2\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $exe = Join-Path $dir $nombre
    $tls = [Net.ServicePointManager]::SecurityProtocol
    try {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 }
        Invoke-WebRequest -UseBasicParsing -Uri "$base/$nombre" -OutFile $exe
    } finally {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = $tls }
    }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($info.ProductName -ne 'Elsebasbro' -or $info.FileVersion -ne '4.2.0.0') { throw 'Archivo no reconocido. No se abrio.' }
    Write-Host "Descargado en $exe"
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
```

</details>

<details>
<summary><strong>Windows 10 · 32 bits</strong></summary>

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $vista = if ([Environment]::Is64BitOperatingSystem) { 'Registry64' } else { 'Registry32' }
    $hive = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', $vista)
    $os = $null
    try {
        $os = $hive.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion')
        $build = [int]$os.GetValue('CurrentBuildNumber')
        $tipo = $os.GetValue('InstallationType')
    } finally {
        if ($os) { $os.Dispose() }
        $hive.Dispose()
    }
    $cpu = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    if ($tipo -ne 'Client' -or $cpu -notin 'x86','AMD64') { throw 'Solo para Windows de escritorio Intel o AMD.' }
    $x64 = $vista -eq 'Registry64'
    if ($build -lt 10240 -or $build -gt 19045 -or $x64) { throw 'Este bloque solo sirve para Windows10-x86. Usa el automatico.' }
    $nombre = 'Elsebasbro-4.2-Windows10-x86.exe'
    $base = 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0'
    $dir = Join-Path $env:LOCALAPPDATA ('Elsebasbro\4.2\' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    $exe = Join-Path $dir $nombre
    $tls = [Net.ServicePointManager]::SecurityProtocol
    try {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 }
        Invoke-WebRequest -UseBasicParsing -Uri "$base/$nombre" -OutFile $exe
    } finally {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = $tls }
    }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
    if ($info.ProductName -ne 'Elsebasbro' -or $info.FileVersion -ne '4.2.0.0') { throw 'Archivo no reconocido. No se abrio.' }
    Write-Host "Descargado en $exe"
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
```

</details>

### Iniciador descargable

[Descargar Iniciar-Elsebasbro.ps1](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v4.2.0/Iniciar-Elsebasbro.ps1) · [Ver el script en GitHub](https://github.com/elsebasbro/elsebasbro-windows/blob/main/Iniciar-Elsebasbro.ps1)

Si tu configuración permite ejecutar scripts, abre PowerShell en la carpeta de descarga y usa `.\Iniciar-Elsebasbro.ps1`. Puedes añadir `-SoloDescargar` para guardar el programa sin abrirlo. Con `-Sistema Windows11-x64`, `-Sistema Windows10-x64` o `-Sistema Windows10-x86` puedes pedir una edición concreta. El iniciador comprueba que corresponda al sistema antes de descargar.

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

## Compatibilidad y pruebas

Los ejecutables son portátiles y no tienen firma digital. Se realizaron pruebas de lógica e interfaz en Linux con Mono, incluida emulación x86. La validación completa en equipos Windows sigue pendiente. Guarda tus archivos y revisa cada acción antes de confirmar. Respeta las restricciones de seguridad de tu equipo.

[Versión 4.2](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v4.2.0) · [Consola anterior 3.0](https://github.com/elsebasbro/elsebasbro-windows/releases/tag/v3.0.0)
