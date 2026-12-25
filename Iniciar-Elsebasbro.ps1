# Elsebasbro 4.2 - Windows 10 x86/x64 y Windows 11 x64.
# Ejemplo: .\Iniciar-Elsebasbro.ps1 -Sistema Windows10-x64 -SoloDescargar
[CmdletBinding()]
param(
    [ValidateSet('Auto','Windows10-x86','Windows10-x64','Windows11-x64')]
    [string]$Sistema = 'Auto',
    [switch]$SoloDescargar
)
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
    if ($Sistema -ne 'Auto' -and $Sistema -ne $edicion) { throw "Este equipo necesita $edicion." }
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
    if ($SoloDescargar) { return }
    if ((Read-Host 'Escribe S para abrir Elsebasbro') -ne 'S') { return }
    Start-Process -FilePath $exe -WorkingDirectory $dir
}
