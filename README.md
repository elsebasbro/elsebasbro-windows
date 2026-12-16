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

Descarga el [iniciador](https://github.com/elsebasbro/elsebasbro-windows/releases/download/v3.0.0/Iniciar-Elsebasbro.ps1) o pega lo siguiente en PowerShell:

```powershell
$ps1 = Join-Path $env:TEMP ('Iniciar-Elsebasbro-' + [guid]::NewGuid().ToString('N') + '.ps1')
Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/elsebasbro/elsebasbro-windows/releases/download/v3.0.0/Iniciar-Elsebasbro.ps1' -OutFile $ps1 -ErrorAction Stop
& $ps1
```

El iniciador detecta tu Windows, descarga el ejecutable compatible y te pide escribir **S** antes de abrirlo. No aplica ajustes de mantenimiento ni cambia la política de PowerShell. Si el equipo bloquea scripts, usa la descarga manual.

**Antes de cambiar el sistema:** prueba en un equipo de pruebas, guarda la configuración original y usa permisos de administrador solo cuando corresponda. Conserva las funciones que uses, como Windows Hello, la ubicación o Xbox.
