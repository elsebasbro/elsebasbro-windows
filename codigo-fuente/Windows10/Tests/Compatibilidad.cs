using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections.Generic;
using Elsebasbro;

partial class Test {
    static int SizeOf(Type owner,string name){
        return Marshal.SizeOf(owner.GetNestedType(name,BindingFlags.NonPublic));
    }
    static void Compatibility(string[] args){
        string cpu=IntPtr.Size==4?"x86":"x64";
        Check(args.Length==1&&args[0]==cpu&&Win10.Edition=="Windows 10 "+cpu,"Proceso de prueba "+cpu+" con punteros de "+(IntPtr.Size*8)+" bits");
        Check(Win10.ArchitectureError(true,true)==""&&Win10.ArchitectureError(false,false)=="","Acepta x64 y x86 nativos");
        Check(Win10.ArchitectureError(true,false).Contains("x64"),"La edición x86 redirige al usuario de 64 bits");
        foreach(var v in new[]{10240,10586,14393,15063,16299,17134,17763,18362,18363,19041,19042,19043,19044,19045}){
            var items=new Catalog(v);
            Check(Win10.ClientBuild("Client",v.ToString())==v&&items.Recommended().All(id=>items.FindId(id).Reversible)&&
                  items.Recommended().Count()>0&&items.Recommended().Distinct().Count()==items.Recommended().Length,
                  "Windows 10 · compilación "+v+" y perfil con destinos válidos");
        }
        Check(Win10.ClientBuild("Server","17763")==0&&Win10.ClientBuild("Client","9600")==0&&Win10.ClientBuild("Client","22000")==0&&Win10.ClientBuild("Client","26100")==0&&Win10.ClientBuild(null,null)==0,"Rechaza Server, Windows 8.1, Windows 11 y datos incompletos");
        var c=new Catalog();
        Check(c.FindId("recall")==null&&c.FindId("removeRecall")==null&&c.FindId("legacy")==null&&c.FindId("permhumanPresence")==null,"Sin acciones exclusivas de Windows 11");
        Check(!Win10.HasHighlights(19041,3000)&&!Win10.HasHighlights(19044,1619)&&Win10.HasHighlights(19042,1620)&&Win10.HasHighlights(19045,0),"Disponibilidad de búsquedas destacadas según actualización");
        Check(new Catalog(17763).Recommended().Contains("startTips")&&!new Catalog(17763).Recommended().Contains("highlights")&&new Catalog(19044,1620).Recommended().Contains("highlights"),"Sugerencias de Inicio en lugar de Búsquedas destacadas en compilaciones anteriores");
        Check(new Catalog(14393).All(i=>i.Section!="Permisos")&&c.Count(i=>i.Section=="Permisos")==11,"Permisos según la compilación");
        Check(Win10.StartupViews(false,true).SequenceEqual(new[]{false,true})&&Win10.StartupViews(false,false).SequenceEqual(new[]{false}),"Arranque del equipo con dos vistas en x64 y una en x86");
        Check(Win10.StartupViews(true,true).SequenceEqual(new[]{false})&&Win10.StartupViews(true,false).SequenceEqual(new[]{false}),"Arranque del perfil compartido leído una sola vez");
        var a=c.FindId("maps");var b=c.FindId("sol");
        var list=AppInventory.Parse("U|"+a.Key+"\r\nP|"+b.Key+"\nU|"+b.Key.ToLowerInvariant()+"\nmalformado\n");
        Check(list.Present.Count==2&&list.Protected.SetEquals(new[]{b.Key}),"Identificación de paquetes protegidos sin duplicados");
        using(var ui=new View{Cat=c,Page="Aplicaciones",Installed=list.Present,ProtectedApps=list.Protected}){
            ui.MarkGroup("");ui.Bulk("remove");
            Check(ui.Selected.SetEquals(new[]{a.Id}),"Desinstalación en lote omite paquetes protegidos");
            ui.ResetAll();ui.GlobalOff=true;ui.Current["bg_maps"]="111";
            ui.MarkGroup("");ui.Bulk("on");
            Check(ui.Selected.Count==0,"Respeta el interruptor general de segundo plano");
            ui.GlobalOff=false;ui.MarkGroup("");ui.Bulk("on");
            Check(ui.Selected.SetEquals(new[]{"bg_maps"}),"Activación individual cuando el permiso general está disponible");
            ui.ResetAll();ui.LoadSelection(new[]{"-recall","-removeRecall","-legacy","-permhumanPresence"});
            Check(ui.Selected.Count==0,"Acciones no disponibles rechazadas al elevar permisos");
        }
        var system=new Memory();
        system.Data["DiagTrack"]="2";system.Data["font"]="1";
        var temp=new TempLocation("Cuenta",@"C:\Users\Ejemplo\AppData\Local\Temp",false);
        var windows=new TempLocation("Windows",@"C:\Windows\Temp",true);
        var profile=Elsebasbro.Compatibility.Report(c,system,list,true,new Device(),temp,windows,false,"19045.0");
        Check(profile.Contains("2 del catálogo")&&profile.Contains("1 de 17")&&profile.Contains("1 de 11")&&profile.Contains("requiere permisos")&&profile.Contains("bloqueado"),"Informe del equipo con módulos parcialmente disponibles");
        var partial=Elsebasbro.Compatibility.Report(new Catalog(14393),system,null,null,new Device{Partial=true},temp,windows,true,"14393");
        Check(partial.Contains("no se pudo consultar")&&partial.Contains("lectura parcial")&&partial.Contains("sin catálogo")&&system.Writes==0&&system.Load().Count==0,"Diagnóstico sin escrituras aunque fallen consultas");
        Check(SizeOf(typeof(Device),"MemoryStatus")==64,"Estructura de memoria de Windows de 64 bytes");
        Check(SizeOf(typeof(WindowsFiles),"FindData")==592&&SizeOf(typeof(WindowsFiles),"Info")==52,"Estructuras nativas de archivos con tamaños de Windows");
        Check(SizeOf(typeof(Visuals),"Animation")==8,"Tamaño correcto de ANIMATIONINFO");
    }
}
