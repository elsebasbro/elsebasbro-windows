using System;
using System.Linq;
using System.IO;
using Microsoft.Win32;
using Elsebasbro;

// Solo para Mono en Linux y un HOME aislado dentro de la carpeta de pruebas.
class Persistence {
    static void Main(string[] args){
        if(Environment.OSVersion.Platform!=PlatformID.Unix||Type.GetType("Mono.Runtime")==null||
           Environment.GetFolderPath(Environment.SpecialFolder.Personal)!=Path.Combine(Environment.CurrentDirectory,"home-test"))
            throw new Exception("Se necesita un HOME aislado de Mono.");
        var sys=new Win();var log=new Journal();var engine=new Engine(sys,log);
        var item=new Item{Type=Kind.Reg,Id="prueba",Title="Prueba",Key=@"Software\PruebaAislada",Name="test",Target="0"};
        var item2=new Item{Type=Kind.Reg,Id="texto",Title="Texto",Key=item.Key,Name="permission",Target="Deny"};
        var bg=new Item{Id="prueba_fondo",Type=Kind.Background,Key="prueba.demo_1",Target="111"};
        string carpeta=Path.Combine(Environment.CurrentDirectory,"inicio-aislado");
        if(args[0]=="prepare"){
            Directory.CreateDirectory(carpeta);
            File.WriteAllText(Path.Combine(carpeta,"sin_ejecutable.txt"),"dato de prueba");
            using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\"+bg.Key))
                k.SetValue("DisabledByUser",0,RegistryValueKind.DWord);
        }
        var boot=new StartupRow{Group="StartupFolder",Origin=carpeta,Name="sin_ejecutable.txt",Source="Simulación",Scope="Local"}.ToItem();
        if(args[0]=="prepare"){
            using(var k=Registry.CurrentUser.CreateSubKey(item.Key)){
                k.SetValue("permission","Allow",RegistryValueKind.String);k.SetValue("otro",9,RegistryValueKind.DWord);
            }
            engine.Apply(engine.Prepare(item));engine.Apply(engine.Prepare(item2));
            if(engine.Prepare(item)!=null||log.Load().Count!=2)throw new Exception();
            engine.Apply(engine.Prepare(bg));engine.Apply(engine.Prepare(boot));
            if(log.Load().Count!=4||sys.Read(bg)!="111"||StartupRow.Enabled(sys.Read(boot)))throw new Exception();
            Console.WriteLine("OK permiso de segundo plano y aprobación de arranque guardados en el entorno aislado");
            Console.WriteLine("OK dos registros escritos para dos modificaciones");
        }else if(args[0]=="restore"){
            if(log.Load().Count!=4||sys.Read(item)!="0"||sys.Read(item2)!="Deny")throw new Exception();
            if(sys.Read(bg)!="111"||StartupRow.Enabled(sys.Read(boot)))throw new Exception();
            Console.WriteLine("OK estados de arranque y segundo plano comprobados en otro proceso");
            foreach(var i in new[]{item,item2,boot,bg})engine.Apply(engine.Prepare(i,log.Load().First(r=>r.Id==i.Id)));
            Console.WriteLine("OK lectura y restauración desde otro proceso");
        }else{
            using(var k=Registry.CurrentUser.OpenSubKey(item.Key)){
                if((int)k.GetValue("otro")!=9||k.GetValue("test")!=null||(string)k.GetValue("permission")!="Allow")throw new Exception();
            }
            if(sys.Read(bg)!="0--"||sys.Read(boot)!="-"||File.ReadAllText(Path.Combine(carpeta,boot.Name))!="dato de prueba")throw new Exception();
            Console.WriteLine("OK restauración de indicadores ausentes y archivo de prueba intacto");
            if(log.Load().Any(r=>r.Active||r.Before!=""||r.After!=""))throw new Exception();
            Console.WriteLine("OK valor ausente, permiso restaurado, vecino intacto y respaldos consumidos");
        }
    }
}
