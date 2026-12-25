using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Elsebasbro {
class Usage {
    public long Total, Free;
    public bool Valid {get{return Total>0&&Free>=0&&Free<=Total;}}
    public int Percent {get{return Valid?(int)Math.Round(100.0*(Total-Free)/Total):0;}}
    public string Text {get{
        if(!Valid)return "Lectura no disponible";
        return ((Total-Free)/1073741824.0).ToString("0.0")+" de "+(Total/1073741824.0).ToString("0.#")+" GB en uso";
    }}
}
class Device {
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus {
        public uint Size, Load;
        public ulong Total, Free, TotalPage, FreePage, TotalVirtual, FreeVirtual, Extended;
    }
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    public Usage Ram=new Usage(),Disk=new Usage();
    public string Drive="", Cpu="";
    public List<StartupRow> Startup=new List<StartupRow>();
    public bool Partial;
    public void Refresh(){
        Ram=new Usage();Disk=new Usage();
        try{
            var info=new MemoryStatus();info.Size=(uint)Marshal.SizeOf(typeof(MemoryStatus));
            if(GlobalMemoryStatusEx(ref info))Ram=new Usage{Total=(long)info.Total,Free=(long)info.Free};
        }catch{}
        try{
            var disk=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
            Drive=disk.Name.TrimEnd(new char[]{'\\'});
            Disk=new Usage{Total=disk.TotalSize,Free=disk.TotalFreeSpace};
        }catch{}
        if(Cpu=="")try{
            using(var k=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                if(k!=null)Cpu=Convert.ToString(k.GetValue("ProcessorNameString","")).Trim();
        }catch{}
    }
    // Solo se modifica la autorización de inicio. No se ejecutan los programas.
    public void RefreshStartup(){
        var rows=new List<StartupRow>();Partial=false;
        foreach(bool local in new[]{true,false}){
            string scope=local?"Tu cuenta":"Todo el equipo";
            foreach(bool wow in Win10.StartupViews(local,Environment.Is64BitOperatingSystem)){
                try{
                    const string path=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
                    using(var hive=RegistryKey.OpenBaseKey(local?RegistryHive.CurrentUser:RegistryHive.LocalMachine,
                        wow?RegistryView.Registry32:RegistryView.Default))
                    using(var k=hive.OpenSubKey(path)){
                        if(k==null)continue;
                        foreach(var name in k.GetValueNames()){
                            if(string.IsNullOrWhiteSpace(name))continue;
                            var type=k.GetValueKind(name);
                            if(type==RegistryValueKind.String||type==RegistryValueKind.ExpandString)
                                rows.Add(new StartupRow{Name=name,Scope=scope,Global=!local,Origin=path,Group=wow?"Run32":"Run",Source=wow?"Registro de 32 bits":"Registro"});
                        }
                    }
                }catch{Partial=true;}
            }
            try{
                string dir=Environment.GetFolderPath(local?Environment.SpecialFolder.Startup:Environment.SpecialFolder.CommonStartup);
                if(string.IsNullOrEmpty(dir))continue;
                if(dir.StartsWith(@"\\")||!Path.IsPathRooted(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0){Partial=true;continue;}
                foreach(var f in Directory.EnumerateFiles(dir)){
                    if(Path.GetFileName(f).Equals("desktop.ini",StringComparison.OrdinalIgnoreCase))continue;
                    if(!new[]{".lnk",".exe",".cmd",".bat",".vbs",".js",".url"}.Contains(Path.GetExtension(f),StringComparer.OrdinalIgnoreCase))continue;
                    rows.Add(new StartupRow{Name=Path.GetFileName(f),Scope=scope,Global=!local,Origin=dir,Group="StartupFolder",Source="Carpeta Inicio"});
                }
            }catch{Partial=true;}
        }
        Startup=rows.OrderBy(a=>a.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}
}
