using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Security.Principal;

namespace Elsebasbro {
class Journal : IJournal {
    const string Path=@"Software\Elsebasbro\3.1\Historial";
    public List<Entry> Load(){
        var rows=new List<Entry>();
        using(var k=Registry.CurrentUser.OpenSubKey(Path)){
            if(k!=null)foreach(string v in k.GetValueNames()){
                long ticks;
                if(!long.TryParse(v.Split(new char[] { '_' }, StringSplitOptions.None)[0],out ticks)||ticks<1||ticks>DateTime.MaxValue.Ticks)continue;
                var fields=(k.GetValue(v,"",RegistryValueOptions.DoNotExpandEnvironmentNames) as string??"").Split(new char[] { '|' }, StringSplitOptions.None);
                if(fields.Length==4)rows.Add(new Entry{Stamp=v,Id=fields[0],Status=fields[1],Before=fields[2],After=fields[3]});
            }
        }
        return rows.OrderByDescending(a=>a.Stamp,StringComparer.Ordinal).ToList();
    }
    public void Save(Entry e){
        using(var k=Registry.CurrentUser.CreateSubKey(Path)){
            k.SetValue(e.Stamp,string.Join("|",e.Id,e.Status,e.Before,e.After),RegistryValueKind.String);
            k.Flush();
        }
    }
    public void Drop(Entry e){
        using(var k=Registry.CurrentUser.OpenSubKey(Path,true))k.DeleteValue(e.Stamp,false);
    }
}
class Win : ISystem {
    public static string BuildKey=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
    public static bool IsAdmin {get{return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}}
    public static int Build(out int revision){
        revision=0;
        using(var k=Registry.LocalMachine.OpenSubKey(BuildKey)){
            if(k==null)return 0;
            int.TryParse(Convert.ToString(k.GetValue("UBR",0)),out revision);
            return Win10.ClientBuild(k.GetValue("InstallationType") as string,
                Convert.ToString(k.GetValue("CurrentBuildNumber",k.GetValue("CurrentBuild",""))));
        }
    }
    static string Tool(string name,string args,int seconds=75){
        var si=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,name),args){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory,
            RedirectStandardOutput=true,RedirectStandardError=true
        };
        using(var p=Process.Start(si)){
            var output=p.StandardOutput.ReadToEndAsync();
            var errors=p.StandardError.ReadToEndAsync();
            if(!p.WaitForExit(seconds*1000))throw new Exception("Tiempo agotado. Comprueba el estado antes de repetir.");
            if(p.ExitCode!=0)
                throw new Exception(name+" devolvió "+p.ExitCode+". Comprueba permisos y compatibilidad.");
            errors.Wait();
            return output.Result.Trim();
        }
    }
    // Solo comandos fijos y paquetes de la lista interna. No se cargan scripts ni perfiles.
    static string Packages(string code){
        return Tool(@"WindowsPowerShell\v1.0\powershell.exe","-NoLogo -NoProfile -NonInteractive -Command \"& { $ErrorActionPreference='Stop'; try { "+code+" } catch { exit 1 } }\"");
    }
    public static AppInventory Inventory(){
        string rows=Packages("Get-AppxPackage | ForEach-Object { if ($_.NonRemovable -or $_.IsFramework -or $_.IsResourcePackage) { 'P|' + $_.PackageFamilyName } else { 'U|' + $_.PackageFamilyName } }");
        return AppInventory.Parse(rows);
    }
    static string PackageQuery(Item x){
        return "Get-AppxPackage -Name '"+x.Name+"' | Where-Object { $_.PackageFamilyName -eq '"+x.Key+"' }";
    }
    public string Read(Item x){
        switch(x.Type){
            case Kind.Reg:
                using(var key=Registry.CurrentUser.OpenSubKey(x.Key)){
                    object o=key==null?null:key.GetValue(x.Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if(o==null){
                        if(key==null&&x.Section=="Permisos")throw new Exception("Este permiso no está disponible en el perfil.");
                        return "-";
                    }
                    if(key.GetValueKind(x.Name)!=(x.Target=="Deny"?RegistryValueKind.String:RegistryValueKind.DWord))
                        throw new Exception("Tipo de ajuste no reconocido.");
                    return o.ToString();
                }
            case Kind.Service:
                using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+x.Name)){
                    if(key==null)throw new Exception("Servicio no instalado.");
                    string val=key.GetValue("Start","").ToString();
                    return val=="2"&&key.GetValue("DelayedAutoStart",0).ToString()=="1"?"2d":val;
                }
            case Kind.Package:
                string pkg=Packages(PackageQuery(x)+" | ForEach-Object { if ($_.NonRemovable -or $_.IsFramework -or $_.IsResourcePackage) { 'protected' } else { $_.PackageFullName } }");
                if(pkg=="protected")throw new Exception("Paquete protegido por Windows.");
                if(pkg=="")return "absent";
                if(pkg.Contains("\n")||!pkg.StartsWith(x.Name+"_",StringComparison.OrdinalIgnoreCase))throw new Exception("Paquete ambiguo.");
                return pkg;
            case Kind.Startup:return x.Boot.Read();
            case Kind.Background:return Background.Read(x);
            case Kind.Visual:return Visuals.Read(x.Spi);
            default:throw new InvalidOperationException();
        }
    }
    public void Write(Item x,string value){
        if(!x.Valid(value))throw new Exception("Valor no admitido.");
        switch(x.Type){
            case Kind.Startup:x.Boot.Write(value);break;
            case Kind.Visual:Visuals.Write(x.Spi,value);break;
            case Kind.Background:Background.Write(x,value);break;
            case Kind.Service:
                if(!IsAdmin)throw new Exception("Se requiere modo administrador.");
                string mode=value=="2d"?"delayed-auto":value=="2"?"auto":value=="3"?"demand":"disabled";
                Tool("sc.exe","config "+x.Name+" start= "+mode);break;
            case Kind.Reg:
                if(value=="-"){
                    using(var k=Registry.CurrentUser.OpenSubKey(x.Key,true))if(k!=null)k.DeleteValue(x.Name,false);
                }else{
                    using(var k=Registry.CurrentUser.CreateSubKey(x.Key)){
                        if(x.Target=="Deny")k.SetValue(x.Name,value,RegistryValueKind.String);
                        else k.SetValue(x.Name,int.Parse(value),RegistryValueKind.DWord);
                    }
                }break;
            default:throw new InvalidOperationException();
        }
    }
    public string Execute(Item x,string check){
        switch(x.Type){
            case Kind.Package:
                if(!System.Text.RegularExpressions.Regex.IsMatch(check,@"\A[A-Za-z0-9._~-]+\z"))throw new Exception("Identificador no válido.");
                Packages("$p=@("+PackageQuery(x)+"); if($p.Count -ne 1 -or $p[0].NonRemovable -or $p[0].IsFramework -or $p[0].IsResourcePackage -or $p[0].PackageFullName -ne '"+check+"'){exit 2}; Remove-AppxPackage -Package $p[0].PackageFullName -ErrorAction Stop");
                if(Read(x)!="absent")throw new Exception("No se confirmó la desinstalación.");
                return "Desinstalada";
            default:throw new InvalidOperationException();
        }
    }
}
}

