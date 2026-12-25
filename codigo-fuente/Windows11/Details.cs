using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Elsebasbro {
static class Details {
    // Ayuda local. La primera frase describe el servicio. La segunda explica cuándo conservarlo.
    static readonly Dictionary<string,string> help=new Dictionary<string,string>{
        {"MapsBroker","Administra los mapas descargados en este equipo. Conserva el servicio si necesitas consultar rutas sin conexión o si usas aplicaciones que mantienen mapas locales."},
        {"RetailDemo","Permite mostrar la experiencia de demostración de Windows en una tienda. Normalmente no hace falta en un PC personal. Consérvalo si el equipo se usa como exhibición comercial."},
        {"DiagTrack","Recopila información de uso y diagnóstico para las experiencias conectadas. Déjalo disponible si usas herramientas de soporte o tu organización necesita estos informes. Deshabilitarlo no bloquea todos los datos de diagnóstico."},
        {"wisvc","Gestiona la participación en el programa Windows Insider. Consérvalo si pruebas compilaciones preliminares. Para abandonar el programa, usa también sus opciones en Windows Update."},
        {"WalletService","Proporciona acceso a elementos de la cartera digital de Windows. Consérvalo si alguna aplicación usa pases, tarjetas o funciones de pago vinculadas a la cartera."},
        {"SEMgrSvc","Coordina elementos seguros para pagos sin contacto y funciones NFC. Consérvalo si utilizas un lector NFC o necesitas transacciones por proximidad."},
        {"PhoneSvc","Da soporte a las funciones telefónicas del dispositivo. Si haces o recibes llamadas desde el computador, conserva el tipo de inicio actual."},
        {"autotimesvc","Permite ajustar la fecha y la hora con la red de un operador móvil. Conviene mantenerlo si utilizas una SIM o eSIM en el equipo. La hora por internet usa otro servicio."},
        {"TapiSrv","Permite que aplicaciones de telefonía usen módems, líneas y conexiones mediante TAPI. Consérvalo si usas una central telefónica, fax o acceso telefónico a redes."},
        {"lfsvc","Permite que Windows y las aplicaciones obtengan la posición del dispositivo. Consérvalo si usas mapas, ubicación automática o la función Encontrar mi dispositivo."},
        {"SensorDataService","Entrega datos de los sensores a Windows y a otras aplicaciones. Consérvalo en equipos convertibles o si usas funciones que dependen de movimiento, orientación o luz ambiental."},
        {"SensrSvc","Comprueba cambios en las lecturas de los sensores y permite adaptar el equipo al entorno. Consérvalo si usas el ajuste automático de brillo de la pantalla."},
        {"SensorService","Gestiona sensores y funciones asociadas a la orientación de la pantalla. Consérvalo en tabletas, portátiles convertibles y equipos que giran la pantalla automáticamente."},
        {"Fax","Permite enviar y recibir faxes con los recursos de telefonía del equipo. Mantenlo si usas un módem de fax, una impresora multifunción con este servicio o un servidor de fax."},
        {"XblAuthManager","Gestiona la identidad y las credenciales de Xbox Live. Consérvalo si juegas con Game Pass o si tus juegos de Microsoft Store piden iniciar sesión con Xbox."},
        {"XboxNetApiSvc","Proporciona a los juegos las funciones de red de Xbox Live. Consérvalo para partidas multijugador, grupos y juegos que usan la red Xbox, incluso desde el PC."},
        {"XboxGipSvc","Gestiona los accesorios que usan el protocolo de entrada de Xbox. Consérvalo si conectas mandos, adaptadores inalámbricos o accesorios compatibles."},
        {"xbox","Biblioteca de juegos, instalación de títulos y acceso a PC Game Pass. Consérvala si administras juegos con Xbox."},
        {"clip","Editor de video de Microsoft. Exporta o sincroniza tus proyectos antes de desinstalarlo."},
        {"sol","Colección de juegos de cartas de Microsoft. Comprueba que tu progreso esté sincronizado si quieres recuperarlo."},
        {"news","Noticias y contenidos de Microsoft Start. Los widgets de Windows se administran por separado."},
        {"weather","Pronósticos y alertas del tiempo. Puedes perder las ubicaciones guardadas en esta aplicación."},
        {"feedback","Envía sugerencias e informes de errores a Microsoft. Es especialmente útil para participantes del programa Insider."},
        {"todo","Listas de tareas y recordatorios. Comprueba la sincronización de tus listas antes de quitar la aplicación."},
        {"maps","Mapas, indicaciones y rutas. El servicio de mapas sin conexión se gestiona en Servicios."},
        {"skype","Aplicación clásica de llamadas y mensajes. Comprueba si tienes archivos o conversaciones locales que quieras conservar."},
        {"tips","Consejos y guías para aprender a usar las funciones de Windows."},
        {"speech","Componente de accesibilidad que permite convertir voz y texto en juegos compatibles con Xbox."},
        {"tcui","Componente de interfaz que utilizan juegos para mostrar diálogos de Xbox, cuentas e invitaciones. Conviene conservarlo si juegas en PC."},
        {"companion","Aplicación clásica de conexión a la consola Xbox. Es independiente de la aplicación Xbox actual."},
        {"copilot","Asistente de Microsoft para Windows. Esta opción solo quita el paquete de la aplicación Copilot de tu cuenta."},
        {"recall","Desactivar puede eliminar capturas de todas las cuentas. Desinstalar solicita también la retirada del componente. Volver a habilitarlo no recupera capturas. Windows puede pedir un reinicio."}
    };
    public static string Describe(Item x){
        string result;
        return help.TryGetValue(x.Id,out result)?result:x.Hint;
    }
    public static bool Contains(string source,string term){
        return CultureInfo.GetCultureInfo("es-CO").CompareInfo.IndexOf(source??"",term.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;
    }
    public static bool Match(Item x,string search){
        return Contains(string.Join(" ",x.Title,x.Name,x.Hint,Describe(x)),search);
    }
}
}
