using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace Elsebasbro {
enum Kind { Reg, Service, Package, Feature, RemoveFeature, Temp, Background, Startup, Visual }
class Item {
    public string Id, Title, Hint, Section, Key, Name, Target;
    public Kind Type;
    public StartupRow Boot;
    public uint Spi;
    public bool Caution;
    public string On {get{
        if(Type==Kind.Service)return "3";
        if(Type==Kind.Background)return "000";
        if(Type==Kind.Feature)return "on";
        return Target=="Deny"?"Allow":Target=="1"?"0":"1";
    }}
    public bool Binary {get{return Type==Kind.Service||Type==Kind.Startup||Type==Kind.Background||Type==Kind.Reg||Type==Kind.Visual;}}
    public bool? Enabled(string value){
        if(!Valid(value))return null;
        if(Type==Kind.Startup)return StartupRow.Enabled(value);
        if(Type==Kind.Service)return value!="4";
        if(Type==Kind.Background)return Background.Enabled(value);
        if(value=="-"||value=="Prompt")return null;
        if(Type==Kind.Reg||Type==Kind.Visual)return value==On;
        return null;
    }
    public bool Admin { get { return Type==Kind.Service||Type==Kind.Feature||Type==Kind.RemoveFeature||(Type==Kind.Startup&&Boot!=null&&Boot.Global); } }
    public bool Reversible { get { return Binary||Type==Kind.Feature; } }
    public string Action { get { return Type==Kind.Package||Type==Kind.RemoveFeature?"Desinstalar":Type==Kind.Temp?"Limpiar":Type==Kind.Reg?"Aplicar":"Desactivar"; } }
    public bool Valid(string v) {
        if(Type==Kind.Startup)return StartupRow.Valid(v);
        if(Type==Kind.Visual)return v=="0"||v=="1";
        if(Type==Kind.Background)return Background.Valid(v);
        if(Type==Kind.Service) return v=="2"||v=="2d"||v=="3"||v=="4";
        if(Type==Kind.Feature||Type==Kind.RemoveFeature) return v=="on"||v=="off"||v=="removed";
        if(Type==Kind.Reg) return v=="-"||(Target=="Deny" ? (v=="Allow"||v=="Deny"||v=="Prompt"):(v=="0"||v=="1"));
        return true;
    }
    public string Format(string v) {
        if(Type==Kind.Startup)return Valid(v)?(StartupRow.Enabled(v)?"Activado":"Desactivado"):"Sin lectura";
        if(Type==Kind.Background)return Enabled(v)==true?"Permitido":Enabled(v)==false?"Restringido":"Predeterminado";
        if(Type==Kind.Reg&&Target=="1"&&v!="-")return v=="0"?"Activado":"Desactivado";
        switch(v){
            case "-":return "Sin definir";
            case "2":return "Automático";
            case "2d":return "Inicio retrasado";
            case "3":return "Manual";
            case "4":return "Deshabilitado";
            case "on":return "Activo";
            case "off":return "Desactivado";
            case "removed":return "Eliminado";
            case "Deny":return "Denegado";
            case "Allow":return "Permitido";
            case "Prompt":return "Preguntar";
            case "0":return "Desactivado";
            case "1":return "Activado";
            default:return v;
        }
    }
}
class Catalog : List<Item> {
    public Item FindId(string id) {return this.FirstOrDefault(x=>x.Id==id);}
    const string Root=@"Software\Microsoft\Windows\CurrentVersion\";
    void Reg(string id,string title,string hint,string key,string name,string target="0",string group="Privacidad"){
        Add(new Item{Type=Kind.Reg,Id=id,Title=title,Hint=hint,Section=group,Key=key,Name=name,Target=target});
    }
    void Svc(string name,string title,string description){
        Add(new Item{Type=Kind.Service,Id=name,Title=title,Hint=description,Name=name,Section="Servicios",Target="4"});
    }
    void App(string id,string title,string name,string publisher="8wekyb3d8bbwe"){
        Add(new Item{Type=Kind.Package,Id=id,Title=title,Section="Aplicaciones",Hint="Solo para tu cuenta. Puede borrar datos locales de la aplicación.",Name=name,Key=name+"_"+publisher,Target="absent"});
    }
    void Visual(string id,string title,string hint,uint code,bool warning=false){
        Add(new Item{Type=Kind.Visual,Id=id,Section="Adicionales",Title=title,Hint=hint,Target="0",Spi=code,Caution=warning});
    }
    public Catalog(bool legacy=false){
        App("xbox","Xbox","Microsoft.GamingApp");
        App("clip","Clipchamp","Clipchamp.Clipchamp","yxz26nhyzhsrt");
        App("sol","Solitaire Collection","Microsoft.MicrosoftSolitaireCollection");
        App("news","Noticias","Microsoft.BingNews");
        App("weather","El tiempo","Microsoft.BingWeather");
        App("feedback","Centro de opiniones","Microsoft.WindowsFeedbackHub");
        App("todo","Microsoft To Do","Microsoft.Todos");
        App("maps","Mapas","Microsoft.WindowsMaps");
        App("skype","Skype","Microsoft.SkypeApp","kzf8qxf38zg5c");
        App("tips","Introducción","Microsoft.Getstarted");
        App("speech","Xbox Speech to Text","Microsoft.XboxSpeechToTextOverlay");
        App("tcui","Xbox TCUI","Microsoft.Xbox.TCUI");
        App("companion","Xbox Console Companion","Microsoft.XboxApp");
        App("copilot","Copilot","Microsoft.Copilot");
        foreach(var pkg in this.Where(a=>a.Type==Kind.Package).ToList())
            Add(new Item{Type=Kind.Background,Id="bg_"+pkg.Id,Section="Segundo plano",Name=pkg.Name,Key=pkg.Key,
                Title=pkg.Title+" · Segundo plano",Target="111",Hint="Cambia la actividad en segundo plano de esta cuenta. Las notificaciones y la sincronización pueden verse afectadas."});
        if(legacy) Reg("legacy","Copilot clásico","Solo el panel integrado antiguo. No bloquea la aplicación moderna.",@"Software\Policies\Microsoft\Windows\WindowsCopilot","TurnOffWindowsCopilot","1","Aplicaciones");
        foreach(bool remove in new[]{false,true})
            Add(new Item{Type=remove?Kind.RemoveFeature:Kind.Feature,Id=remove?"removeRecall":"recall",Title="Recall",Section="Aplicaciones",Target=remove?"removed":"off",Hint="Afecta a todo el equipo. Se pueden borrar todas las capturas. Puede requerir reinicio."});
        string cd=Root+"ContentDeliveryManager";
        Reg("ads","Sugerencias de Windows","Consejos de uso y promociones de Windows.",cd,"SubscribedContent-338389Enabled","0","Anuncios");
        Reg("ads2","Sugerencias de Configuración","Consejos en las páginas de Configuración.",cd,"SubscribedContent-338393Enabled","0","Anuncios");
        Reg("ads3","Contenido sugerido","Contenido adicional en Configuración.",cd,"SubscribedContent-353694Enabled","0","Anuncios");
        Reg("ads4","Recomendaciones adicionales","Recomendaciones en otras páginas del sistema.",cd,"SubscribedContent-353696Enabled","0","Anuncios");
        Reg("adid","Identificador publicitario","Permite personalizar anuncios entre aplicaciones.",Root+"AdvertisingInfo","Enabled");
        Reg("tailor","Ofertas personalizadas","Usa datos de diagnóstico para sugerir ofertas.",Root+"Privacy","TailoredExperiencesWithDiagnosticDataEnabled");
        Reg("track","Registro de aplicaciones frecuentes","Registro de uso para las recomendaciones de Inicio.",Root+@"Explorer\Advanced","Start_TrackProgs");
        Reg("lang","Acceso web a la lista de idiomas","Permite a los sitios adaptar su contenido a tus idiomas.",@"Control Panel\International\User Profile","HttpAcceptLanguageOptOut","1");
        Reg("search","Historial de búsqueda local","Desactivarlo conserva las búsquedas anteriores.",Root+"SearchSettings","IsDeviceSearchHistoryEnabled");
        Reg("highlights","Búsquedas destacadas","Sugerencias en el buscador de Windows.",Root+"SearchSettings","IsDynamicSearchBoxEnabled");
        Reg("typing","Mejora de escritura","Envío de datos para mejorar la escritura.",@"Software\Microsoft\Input\TIPC","Enabled");
        Reg("voice","Reconocimiento de voz en línea","El dictado en línea depende de esta función.",@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy","HasAccepted");
        string[] perms={"location|Ubicación","contacts|Contactos","email|Correo","phoneCall|Llamadas","phoneCallHistory|Historial de llamadas","chat|Mensajes","appDiagnostics|Diagnóstico de apps","userAccountInformation|Cuenta","userDataTasks|Tareas","radios|Radios","broadFileSystemAccess|Sistema de archivos","humanPresence|Detección de presencia"};
        foreach(string pair in perms){
            var p=pair.Split(new char[] { '|' }, StringSplitOptions.None);
            Reg("perm"+p[0],"Permiso · "+p[1],"Desactivarlo limita las funciones que dependen de este permiso.",Root+@"CapabilityAccessManager\ConsentStore\"+p[0],"Value","Deny","Permisos");
        }
        Reg("glass","Transparencias","Fondos translúcidos del escritorio y los menús.",Root+@"Themes\Personalize","EnableTransparency","0","Efectos");
        Reg("anim","Animaciones de la barra de tareas","Movimiento al abrir y cambiar aplicaciones.",Root+@"Explorer\Advanced","TaskbarAnimations","0","Efectos");
        Reg("shadow","Sombras de los iconos del escritorio","Cambia las etiquetas de iconos del escritorio.",Root+@"Explorer\Advanced","ListviewShadow","0","Efectos");
        Reg("capture","Capturas de juegos","Afecta a las grabaciones de la Barra de juegos.",Root+"GameDVR","AppCaptureEnabled","0","Efectos");
        Visual("client","Animaciones dentro de las ventanas","Controles y elementos animados en aplicaciones.",0x1042);
        Visual("minmax","Animar al minimizar y maximizar","Transición al cambiar el tamaño de una ventana.",0x0048);
        Reg("peek","Vista previa con Peek","Permite echar un vistazo al escritorio.",@"Software\Microsoft\Windows\DWM","EnableAeroPeek","0","Adicionales");
        Visual("menu","Atenuar o deslizar menús","Transiciones al mostrar menús compatibles.",0x1002);
        Visual("tipsfx","Animación de la información emergente","Atenúa o desliza los cuadros de ayuda de Windows.",0x1016);
        Visual("sel","Atenuar los elementos del menú tras un clic","Desvanece la opción seleccionada.",0x1014);
        Reg("thumbcache","Guardar miniaturas de la barra de tareas","Conserva vistas previas de las ventanas en la barra de tareas.",@"Software\Microsoft\Windows\DWM","AlwaysHibernateThumbnails","0","Adicionales");
        Visual("pointer","Sombra bajo el puntero","Ayuda a localizar el cursor sobre fondos claros.",0x101A);
        Visual("windowsfx","Sombras bajo las ventanas","Al quitarlas puede ser más difícil distinguir los bordes.",0x1024,true);
        Reg("thumbs","Miniaturas en lugar de iconos","Al desactivarlas pierdes la vista previa de fotos y videos en el Explorador.",Root+@"Explorer\Advanced","IconsOnly","1","Adicionales");
        Reg("rect","Rectángulo de selección translúcido","Muestra un área semitransparente al seleccionar archivos.",Root+@"Explorer\Advanced","ListviewAlphaSelect","0","Adicionales");
        Visual("drag","Mostrar contenido al arrastrar ventanas","Al desactivarlo podrías ver solo el contorno mientras mueves la ventana.",0x0026,true);
        Visual("combo","Deslizar los cuadros combinados","Anima la apertura de listas desplegables.",0x1004);
        Visual("font","Suavizar los bordes de las letras","Desactivarlo puede hacer que el texto se vea dentado y sea difícil de leer.",0x004A,true);
        Visual("scrollfx","Desplazamiento suave de las listas","Suaviza el desplazamiento en cuadros de lista.",0x1006);
        FindId("thumbs").Caution=true;
        FindId("capture").Caution=true;
        FindId("capture").Hint="Desactivarlo limita las grabaciones con la Barra de juegos.";
        Svc("MapsBroker","Mapas descargados","Afecta al acceso y actualización de mapas sin conexión.");
        Svc("RetailDemo","Demostración comercial","Gestiona el modo de exhibición de las tiendas.");
        Svc("DiagTrack","Experiencias conectadas","Puede afectar al diagnóstico del sistema.");
        Svc("wisvc","Windows Insider","Puede impedir la recepción de versiones de prueba.");
        Svc("WalletService","Cartera","Puede afectar a los pagos.");
        Svc("SEMgrSvc","Pagos y NFC","Puede afectar a transacciones por proximidad.");
        Svc("PhoneSvc","Telefonía","Puede limitar llamadas desde el equipo.");
        Svc("autotimesvc","Hora por red móvil","Afecta a la hora obtenida de la red móvil.");
        Svc("TapiSrv","Telefonía y acceso remoto","Puede afectar a conexiones y telefonía.");
        Svc("lfsvc","Geolocalización","Puede impedir localizar el equipo.");
        Svc("SensorDataService","Datos de sensores","Puede limitar los sensores del equipo.");
        Svc("SensrSvc","Monitor de sensores","Puede afectar al brillo automático.");
        Svc("SensorService","Servicio de sensores","Puede afectar a la rotación de la pantalla.");
        Svc("Fax","Fax","Puede impedir el envío y la recepción de faxes.");
        Svc("XblAuthManager","Autenticación de Xbox","Puede impedir iniciar sesión en Xbox.");
        Svc("XboxNetApiSvc","Red de Xbox Live","Puede impedir partidas en línea.");
        Svc("XboxGipSvc","Accesorios de Xbox","Puede afectar a los mandos.");
        Add(new Item{Id="temp",Section="Limpieza",Type=Kind.Temp,Title="Limpieza de temporales",Hint="Acción directa y permanente desde Limpieza."});
    }
    // El modo automático solo propone valores de usuario con respaldo.
    public string[] Recommended() {
        return new[]{"ads","ads2","ads3","ads4","adid","tailor","highlights","glass","anim","shadow"};
    }
}
class Entry {
    public string Stamp, Id, Before="", After="", Status;
    public bool Active {get{return Status=="Aplicado"||Status=="En curso";}}
    public string Date {get{return new DateTime(long.Parse(Stamp.Split(new char[] { '_' }, StringSplitOptions.None)[0]),DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy  HH:mm");}}
    public Entry Copy(){return (Entry)MemberwiseClone();}
}
interface IJournal {
    List<Entry> Load();
    void Save(Entry e);
    void Drop(Entry e);
}
interface ISystem {
    string Read(Item x);
    void Write(Item x,string value);
    string Execute(Item x,string check);
}
class Step {
    public Item X;
    public string Before,After;
    public Entry Restore;
    public string Action {get{return Restore!=null?"Restaurar":X.Binary?(X.Enabled(After)==true?"Activar":"Desactivar"):X.Action;}}
    public string Detail {get{
        if(X.Type==Kind.Package)return "Desinstalar para esta cuenta";
        if(X.Type==Kind.Temp)return Before;
        return X.Format(Before)+"  →  "+X.Format(After);
    }}
}
class Engine {
    public IJournal Log;
    public ISystem Sys;
    public Engine(ISystem sys,IJournal log){Sys=sys; Log=log;}
    public Step Prepare(Item x,Entry undo=null,bool enable=false){
        string before=Sys.Read(x);
        if(!x.Valid(before)) throw new Exception("Estado incompatible o pendiente de reinicio.");
        string after=x.Target;
        if(undo==null&&x.Binary){
            if(x.Enabled(before)==enable)return null;
            after=enable?x.On:x.Target;
            if(x.Type==Kind.Service&&enable){
                var previous=Log.Load().FirstOrDefault(a=>a.Id==x.Id&&a.Active);
                if(previous!=null&&previous.After=="4"&&x.Enabled(previous.Before)==true)after=previous.Before;
            }
            if(x.Type==Kind.Startup)after=StartupRow.Change(before,enable);
        }
        if(undo!=null){
            if(!x.Reversible||!undo.Active||undo.Id!=x.Id||(!x.Binary&&undo.After!=x.Target)||!x.Valid(undo.After)||!x.Valid(undo.Before)||undo.Before==undo.After|| (x.Type==Kind.Feature&&undo.Before!="on"))
                throw new Exception("Respaldo no válido.");
            if(before!=undo.After) throw new Exception("El valor cambió después. No se sobrescribirá.");
            after=undo.Before;
        }
        if(x.Reversible&&!x.Valid(after))throw new Exception("Destino incompatible.");
        if(before==after|| (x.Type==Kind.Feature&&before=="removed"))return null;
        return new Step{X=x,Before=before,After=after,Restore=undo};
    }
    // Cada registro se confirma por separado. Un corte deja un valor previo recuperable.
    public string Apply(Step s) {
        if(s.Restore!=null){
            var row=Log.Load().FirstOrDefault(a=>a.Id==s.X.Id&&a.Active);
            if(row==null||row.Stamp!=s.Restore.Stamp||row.After!=s.Before||row.Before!=s.After)
                throw new Exception("El respaldo cambió. Usa la entrada más reciente del historial.");
        }
        var x=s.X;
        if(Sys.Read(x)!=s.Before) throw new Exception("El estado cambió. Vuelve a revisar.");
        var e=s.Restore==null? new Entry{Id=x.Id,Stamp=DateTime.UtcNow.Ticks+"_"+Guid.NewGuid().ToString("N"),Status="En curso"}:s.Restore.Copy();
        if(!x.Reversible){
            string result;
            try{result=Sys.Execute(x,s.Before);e.Status="Ejecutado";}
            catch{e.Status="Error";Log.Save(e);throw;}
            Log.Save(e);
            return result;
        }
        if(s.Restore==null){
            e.Before=s.Before;e.After=s.After;
            Log.Save(e);
        }
        try{
            Sys.Write(x,s.After);
            if(Sys.Read(x)!=s.After)throw new Exception("Verificación pendiente. Revisa el historial después de reiniciar.");
        }catch{
            bool unchanged=false;
            try{unchanged=Sys.Read(x)==s.Before;}catch{}
            if(unchanged&&s.Restore==null)Log.Drop(e);
            throw;
        }
        if(s.Restore==null)e.Status="Aplicado";
        else{e.Status="Restaurado";e.Before=e.After="";}
        Log.Save(e);
        return e.Status;
    }
}
}

