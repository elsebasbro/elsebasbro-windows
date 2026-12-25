using System;
using System.Linq;
using System.Collections.Generic;

namespace Elsebasbro {
// El diagnóstico solo lee datos. No aplica cambios, no lista temporales ni solicita elevación.
static class Compatibility {
    static bool Readable(ISystem sys,Item item){
        try{return item.Valid(sys.Read(item));}catch{return false;}
    }
    static string Temporary(TempLocation t,bool admin){
        if(!t.Valid)return t.Error;
        return t.SystemArea&&!admin?"requiere permisos de administrador":"ruta reconocida";
    }
    public static string Report(Catalog catalog,ISystem sys,AppInventory apps,bool? off,Device device,
                                TempLocation user,TempLocation windows,bool admin,string build){
        var lines=new List<string>{Win10.Edition+"   ·   Compilación "+build,""};
        if(apps==null)lines.Add("Aplicaciones  ·  no se pudo consultar Appx con PowerShell");
        else {
            var seen=catalog.Where(p=>p.Type==Kind.Package&&apps.Present.Contains(p.Key)).ToList();
            lines.Add("Aplicaciones  ·  "+seen.Count+" del catálogo instaladas, "+seen.Count(p=>apps.Protected.Contains(p.Key))+" protegidas");
        }
        lines.Add("Segundo plano  ·  "+(off==null?"sin lectura":off.Value?"bloqueado en Privacidad":"sin bloqueo general detectado"));
        var services=catalog.Where(i=>i.Type==Kind.Service).ToList();
        lines.Add("Servicios  ·  "+services.Count(i=>Readable(sys,i))+" de "+services.Count+" reconocidos");
        int available=0;
        foreach(var row in device.Startup){
            try{
                var item=row.ToItem();
                if(!row.Locked&&Readable(sys,item))available++;
            }catch{}
        }
        lines.Add("Arranque  ·  "+available+" de "+device.Startup.Count+" entradas compatibles"+(device.Partial?" (lectura parcial)":""));
        var perms=catalog.Where(i=>i.Section=="Permisos").ToList();
        lines.Add("Permisos de privacidad  ·  "+(perms.Count==0?"sin catálogo para esta versión":perms.Count(i=>Readable(sys,i))+" de "+perms.Count+" reconocidos"));
        var fx=catalog.Where(i=>i.Type==Kind.Visual).ToList();
        lines.Add("Efectos de Windows  ·  "+fx.Count(i=>Readable(sys,i))+" de "+fx.Count+" consultas nativas disponibles");
        lines.Add("");
        lines.Add("%TEMP%  ·  "+Temporary(user,admin));
        lines.Add(@"Windows\Temp  ·  "+Temporary(windows,admin));
        lines.Add("");
        lines.Add("Solo se comprobaron lecturas y rutas. No se probaron escrituras ni se borraron archivos.");
        return string.Join(Environment.NewLine,lines);
    }
    public static string Check(int build,int revision){
        var computer=new Device();computer.RefreshStartup();
        AppInventory apps=null;bool? off=null;
        try{apps=Win.Inventory();}catch{}
        try{off=Background.GloballyOff();}catch{}
        return Report(new Catalog(build,revision),new Win(),apps,off,computer,Cleanup.Resolve(false),Cleanup.Resolve(true),Win.IsAdmin,build+"."+revision);
    }
}
}
