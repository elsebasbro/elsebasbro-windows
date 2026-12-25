using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Security.Cryptography;

namespace Elsebasbro {
static class Visuals {
    [StructLayout(LayoutKind.Sequential)] struct Animation { public uint Size; public int Value; }
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool ReadFlag(uint code,uint ui,out int flag,uint modes);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool SetFlag(uint code,uint ui,IntPtr value,uint modes);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    static extern bool WindowAnimation(uint code,uint ui,ref Animation value,uint modes);
    static void Check(bool ok){if(!ok)throw new Win32Exception(Marshal.GetLastWin32Error());}
    public static string Read(uint code){
        int flag;
        if(code==0x48){
            Animation a=new Animation{Size=8};
            Check(WindowAnimation(code,8,ref a,0));flag=a.Value;
        }else Check(ReadFlag(code,0,out flag,0));
        return flag==0?"0":"1";
    }
    public static void Write(uint code,string mode){
        int value=mode=="1"?1:0;
        // Persistir y emitir WM_SETTINGCHANGE. Algunas opciones usan uiParam.
        if(code==0x48){
            Animation a=new Animation{Size=8,Value=value};
            Check(WindowAnimation(0x49,8,ref a,3));
        }else if(code==0x26||code==0x4A)Check(SetFlag(code==0x26?0x25u:0x4Bu,(uint)value,IntPtr.Zero,3));
        else Check(SetFlag(code+1,0,new IntPtr(value),3));
    }
}
static class Background {
    static readonly string[] names={"DisabledByUser","Disabled","SleepDisabled"};
    const string root=@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications\";
    public static bool Valid(string s){return s!=null&&s.Length==3&&s.All(c=>c=='0'||c=='1'||c=='-');}
    public static bool? Enabled(string state){
        if(!Valid(state))return null;
        if(state[0]=='1'||state[1]=='1')return false;
        if(state.Contains("0")&&!state.Contains("1"))return true;
        return null;
    }
    // El interruptor general de Windows 10 tiene prioridad sobre los permisos de cada aplicación.
    public static bool GloballyOff(){
        using(var k=Registry.CurrentUser.OpenSubKey(root.TrimEnd('\\')))
            return k!=null&&Convert.ToString(k.GetValue("GlobalUserDisabled",0))=="1";
    }
    static string Values(RegistryKey key){
        if(key==null)throw new Exception("La app no tiene un control de segundo plano reconocido en esta cuenta.");
        if(Convert.ToString(key.GetValue("DisabledBySystem",0))!="0")throw new Exception("Windows gestiona esta aplicación.");
        string captured="";
        foreach(string name in names){
            var v=key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            if(v==null){captured+="-";continue;}
            if(key.GetValueKind(name)!=RegistryValueKind.DWord||!(v is int)||((int)v!=0&&(int)v!=1))throw new Exception("Permiso no reconocido.");
            captured+=v.ToString();
        }
        return captured;
    }
    public static string Read(Item x){
        if(GloballyOff())throw new Exception("La actividad en segundo plano está desactivada en Windows.");
        using(var k=Registry.CurrentUser.OpenSubKey(root+x.Key))return Values(k);
    }
    public static void Write(Item x,string state){
        if(!Valid(state))throw new Exception("Estado de aplicación no válido.");
        if(GloballyOff())throw new Exception("El ajuste general de Windows está desactivado.");
        using(var k=Registry.CurrentUser.OpenSubKey(root+x.Key,true)){
            string original=Values(k);
            int updated=0;
            try{
                for(;updated<names.Length;updated++)Put(k,updated,state[updated]);
                k.Flush();
            }catch{
                for(int i=updated-1;i>=0;i--)Put(k,i,original[i]);
                throw;
            }
        }
    }
    static void Put(RegistryKey k,int n,char state){
        if(state=='-')k.DeleteValue(names[n],false);else k.SetValue(names[n],state-'0',RegistryValueKind.DWord);
    }
}
class StartupRow {
    public string Name,Scope,Source,Group,Origin,Id;
    public bool Global,Locked;
    const string branch=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
    RegistryKey Hive {get{return Global?Registry.LocalMachine:Registry.CurrentUser;}}
    public static bool Valid(string state){
        if(state=="-")return true;
        if(state==null||state.Length!=16)return false;
        try{
            byte[] b=Convert.FromBase64String(state);
            return b.Length==12&&(b[0]==2||b[0]==3||b[0]==6||b[0]==7)&&b[1]==0&&b[2]==0&&b[3]==0;
        }catch(FormatException){return false;}
    }
    public static bool Enabled(string value){
        if(!Valid(value))throw new Exception("Estado de arranque no reconocido.");
        return value=="-"||Convert.FromBase64String(value)[0]%2==0;
    }
    public static string Change(string previous,bool enable){
        if(Enabled(previous)==enable)return previous;
        var value=new byte[12];
        int group=previous!="-"&&Convert.FromBase64String(previous)[0]>=6?6:2;
        value[0]=(byte)(group+(enable?0:1));
        if(!enable)Buffer.BlockCopy(BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()),0,value,4,8);
        return Convert.ToBase64String(value);
    }
    string Identity(){
        string info;
        if(Group=="StartupFolder"){
            var file=new FileInfo(Path.Combine(Origin,Name));
            if(!file.Exists||(file.Attributes&FileAttributes.ReparsePoint)!=0||
                (File.GetAttributes(Origin)&FileAttributes.ReparsePoint)!=0)throw new Exception("Acceso directo no disponible.");
            info=file.Length+"."+file.LastWriteTimeUtc.Ticks;
        }else{
            using(var hive=RegistryKey.OpenBaseKey(Global?RegistryHive.LocalMachine:RegistryHive.CurrentUser,
                Group=="Run32"?RegistryView.Registry32:RegistryView.Default))
            using(var k=hive.OpenSubKey(Origin)){
                var command=k==null?null:k.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                if(string.IsNullOrWhiteSpace(command))throw new Exception("La entrada de inicio ya no existe.");
                info=command;
            }
        }
        // El historial guarda un identificador, nunca la línea de ejecución.
        using(var sha=SHA256.Create()){
            return "start_"+BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(
                Global+"\0"+Group+"\0"+Origin+"\0"+Name+"\0"+info))).Replace("-","");
        }
    }
    static bool Reserved(string name){
        string[] keep={"securityhealth","windows security","defender","antivirus","msseces","smartscreen","vanguard","bitdefender","malwarebytes","kaspersky","sophos","crowdstrike","sentinelone","avast","eset","norton","mcafee","avguard","avgui","avg_ui","windowsdefender","forticlient"};
        return keep.Any(s=>name.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0);
    }
    public Item ToItem(){
        if(string.IsNullOrEmpty(Id))Id=Identity();
        Locked=Locked||Reserved(Name);
        return new Item{Id=Id,Name=Name,Title=Name,Type=Kind.Startup,Section="Arranque",Boot=this,Target=Change("-",false),
            Hint=Scope+"  ·  "+Source};
    }
    public string Read(){
        if(Id!=Identity())throw new Exception("La entrada de inicio cambió. Actualiza Arranque.");
        using(var k=Hive.OpenSubKey(branch+Group)){
            var value=k==null?null:k.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
            if(value==null)return "-";
            var bytes=value as byte[];
            if(bytes==null||bytes.Length!=12||!Valid(Convert.ToBase64String(bytes)))throw new Exception("Windows usa otro formato de inicio.");
            return Convert.ToBase64String(bytes);
        }
    }
    public void Write(string desired){
        if(Locked||Reserved(Name)||!Valid(desired))throw new Exception("Entrada protegida o incompatible.");
        if(Global&&!Win.IsAdmin)throw new Exception("Se necesitan permisos de administrador.");
        if(Id!=Identity())throw new Exception("La entrada cambió después de la revisión.");
        using(var k=Hive.CreateSubKey(branch+Group)){
            if(desired=="-")k.DeleteValue(Name,false);
            else k.SetValue(Name,Convert.FromBase64String(desired),RegistryValueKind.Binary);
            k.Flush();
        }
    }
}
}
