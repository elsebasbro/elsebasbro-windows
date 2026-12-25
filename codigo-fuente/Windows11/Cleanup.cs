using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Elsebasbro {
sealed class TempLocation {
    public readonly string Title,Path,Error;
    public readonly bool SystemArea;
    public TempLocation(string title,string path,bool system,string error=""){
        Title=title;Path=path;SystemArea=system;Error=error;
    }
    public bool Valid {get{return Error==""&&!string.IsNullOrWhiteSpace(Path);}}
}
sealed class CleanResult {
    public int Files,Folders,Busy,Skipped;
    public long Bytes;
    public double Seconds;
    public readonly List<string> Notices=new List<string>();
    public static string Count(int n,string one,string many){return n.ToString("N0")+" "+(n==1?one:many);}
    public string Summary {get{return Count(Files,"archivo eliminado","archivos eliminados")+"   ·   "+Busy.ToString("N0")+" en uso   ·   "+Count(Skipped,"omitido","omitidos");}}
    public static string Size(long b){
        if(b<1024)return b+" B";
        if(b<1048576)return (b/1024.0).ToString("N1")+" KB";
        if(b<1073741824)return (b/1048576.0).ToString("N2")+" MB";
        return (b/1073741824.0).ToString("N2")+" GB";
    }
}
sealed class TempChild {
    public string Name;
    public FileAttributes Attributes;
}
interface ITempFiles {
    IDisposable LockFolder(string path);
    IEnumerable<TempChild> Contents(string directory);
    long DeleteOne(string path,bool directory);
}
static class Cleanup {
    public static bool TempName(string path){
        if(string.IsNullOrWhiteSpace(path))return false;
        var names=path.TrimEnd('\\').Split(new[]{'\\'},StringSplitOptions.None);
        if(names.Length<2||names[0].Length!=2||names[0][1]!=':'||!"ABCDEFGHIJKLMNOPQRSTUVWXYZ".Contains(names[0].Substring(0,1).ToUpperInvariant()))return false;
        if(names.Skip(1).Any(n=>string.IsNullOrWhiteSpace(n)||n.EndsWith(".")||n.EndsWith(" ")||n.IndexOfAny(new[]{'/','*','?',':','|','<','>','"'})>=0))return false;
        string name=names.Last();
        if(names.Length>2&&name.All(c=>c>='0'&&c<='9'))name=names[names.Length-2];
        return new[]{"temp","tmp","temporales"}.Contains(name,StringComparer.OrdinalIgnoreCase);
    }
    public static TempLocation Resolve(bool system){
        string title=system?"Temporales de Windows":"Temporales de tu cuenta";
        string path="";
        try{
            string windir=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if(string.IsNullOrEmpty(windir))throw new IOException("No se pudo ubicar Windows.");
            string winTemp=Path.Combine(windir,"Temp");
            path=system?winTemp:Environment.GetEnvironmentVariable("TEMP");
            if(string.IsNullOrWhiteSpace(path)||path.StartsWith(@"\\")||path.Length<4||path[1]!=':'||path[2]!='\\')
                throw new IOException("La ruta temporal no es una carpeta local válida.");
            path=Path.GetFullPath(path).TrimEnd('\\');
            if(new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed)throw new IOException("Solo se admiten unidades locales fijas.");
            if(!system)path=WindowsFiles.LongPath(path);
            if(!TempName(path))throw new IOException("La ruta no se reconoce como carpeta temporal.");
            if(!system&&path.StartsWith(windir+"\\",StringComparison.OrdinalIgnoreCase)&&!path.Equals(winTemp,StringComparison.OrdinalIgnoreCase))
                throw new IOException("La ruta de usuario apunta al directorio de Windows.");
            if(!system&&path.Equals(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),StringComparison.OrdinalIgnoreCase))
                throw new IOException("No se admite la raíz del perfil.");
            string program=Path.GetFullPath(System.Reflection.Assembly.GetExecutingAssembly().Location);
            if(program.StartsWith(path+"\\",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Mueve Elsebasbro fuera de Temp y vuelve a abrirlo.");
            return new TempLocation(title,path,system||path.Equals(winTemp,StringComparison.OrdinalIgnoreCase));
        }catch(Exception ex){return new TempLocation(title,path,system,ex.Message);}
    }
    public static List<TempLocation> Unique(IEnumerable<TempLocation> request){
        var list=new List<TempLocation>();
        foreach(var t in request.Where(x=>x!=null&&x.Valid).OrderBy(x=>x.Path.Length)){
            if(!list.Any(r=>t.Path.Equals(r.Path,StringComparison.OrdinalIgnoreCase)||t.Path.StartsWith(r.Path+"\\",StringComparison.OrdinalIgnoreCase)))
                list.Add(t);
        }
        return list;
    }
    // Ninguna ruta de borrado procede de argumentos de línea de comandos.
    public static CleanResult Run(List<TempLocation> consent,Action<string> progress){
        if(consent.Count==0)throw new InvalidOperationException("Selecciona una carpeta.");
        foreach(var t in consent){
            if(!t.Valid||!TempName(t.Path)||t.SystemArea&&!Win.IsAdmin)
                throw new InvalidOperationException("No hay permisos para la carpeta seleccionada.");
            var expected=Resolve(t.SystemArea);
            if(!expected.Valid||!string.Equals(expected.Path,t.Path,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Cambió la ruta temporal. Vuelve a abrir Limpieza.");
        }
        return Execute(new WindowsFiles(),Unique(consent),progress);
    }
    public static bool SimpleName(string name){
        return !string.IsNullOrEmpty(name)&&name!="."&&name!=".."&&name.IndexOfAny(new[]{'\\','/',':','\0'})<0;
    }
    static void CountError(CleanResult output,Exception ex){
        var err=ex as Win32Exception;
        int code=err!=null?err.NativeErrorCode:ex.HResult&65535;
        if(code==32||code==33||code==1224)output.Busy++;
        else output.Skipped++;
    }
    public static CleanResult Execute(ITempFiles fs,IEnumerable<TempLocation> targets,Action<string> progress){
        var output=new CleanResult();var watch=Stopwatch.StartNew();
        long next=0;
        Action tick=()=>{if(progress!=null&&watch.ElapsedMilliseconds>=next){progress(output.Summary);next=watch.ElapsedMilliseconds+180;}};
        foreach(var place in targets){
            int files=output.Files,busy=output.Busy,skipped=output.Skipped;
            string message="";
            try{Visit(fs,place.Path,0,output,tick);}
            catch(Exception e){CountError(output,e);message=e.Message;}
            output.Notices.Add(place.Title+"  ·  "+(message==""?
                CleanResult.Count(output.Files-files,"eliminado","eliminados")+", "+(output.Busy-busy)+" en uso, "+CleanResult.Count(output.Skipped-skipped,"omitido","omitidos"):message));
        }
        output.Seconds=watch.Elapsed.TotalSeconds;
        return output;
    }
    // Un recorrido. Se intenta borrar cada archivo al encontrarlo, sin inventario previo.
    static bool Visit(ITempFiles fs,string directory,int depth,CleanResult result,Action tick){
        if(depth>=240){result.Skipped++;return false;}
        bool empty=true;
        using(fs.LockFolder(directory)){
            foreach(var item in fs.Contents(directory)){
                tick();
                if(!SimpleName(item.Name)||(item.Attributes&FileAttributes.ReparsePoint)!=0){
                    result.Skipped++;empty=false;continue;
                }
                string child=directory+Path.DirectorySeparatorChar+item.Name;
                try{
                    if((item.Attributes&FileAttributes.Directory)!=0){
                        if(Visit(fs,child,depth+1,result,tick)){
                            fs.DeleteOne(child,true);result.Folders++;
                        }else empty=false;
                    }else{
                        long bytes=fs.DeleteOne(child,false);result.Files++;result.Bytes+=bytes;
                    }
                }catch(Exception e){CountError(result,e);empty=false;}
            }
        }
        return empty;
    }
}
// Solo Windows. Mantiene abiertos los directorios mientras se procesan sus hijos.
// Comprueba el destino final y solicita la eliminación sobre el mismo identificador.
sealed class WindowsFiles : ITempFiles {
    const uint Attr=0x80,Delete=0x10000,OpenExisting=3,Backup=0x02000000,NoFollow=0x00200000;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct FindData {
        public FileAttributes Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation,Access,Write;
        public uint SizeHi,SizeLo,Tag,Unused;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=14)] public string Short;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
        public FileAttributes Attributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME Creation,Access,Write;
        public uint Volume,SizeHi,SizeLo,Links,IndexHi,IndexLo;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern uint GetLongPathNameW(string source,StringBuilder output,uint size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr sa,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file,out Info info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern uint GetFinalPathNameByHandleW(SafeFileHandle file,StringBuilder name,uint capacity,uint options);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetFileInformationByHandle(SafeFileHandle file,int kind,ref uint data,uint size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern IntPtr FindFirstFileW(string pattern,out FindData data);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern bool FindNextFileW(IntPtr find,out FindData data);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool FindClose(IntPtr find);
    static Win32Exception Error(){return new Win32Exception(Marshal.GetLastWin32Error());}
    public static string LongPath(string path){
        var name=new StringBuilder(32768);
        uint length=GetLongPathNameW(path,name,(uint)name.Capacity);
        if(length==0)throw Error();
        if(length>=name.Capacity)throw new IOException("Ruta demasiado larga.");
        return name.ToString().TrimEnd('\\');
    }
    static SafeFileHandle Open(string path,bool directory,bool remove,out Info info){
        string requested=@"\\?\"+path;
        var h=CreateFileW(requested,Attr|(remove?Delete:0u),remove?0u:3u,IntPtr.Zero,OpenExisting,
            (directory?Backup:0u)|NoFollow,IntPtr.Zero);
        if(h.IsInvalid){var e=Error();h.Dispose();throw e;}
        try{
            if(!GetFileInformationByHandle(h,out info))throw Error();
            if((info.Attributes&FileAttributes.ReparsePoint)!=0||((info.Attributes&FileAttributes.Directory)!=0)!=directory)
                throw new IOException("Se omitió un enlace o un elemento que cambió de tipo.");
            var actual=new StringBuilder(requested.Length+8);
            uint n=GetFinalPathNameByHandleW(h,actual,(uint)actual.Capacity,0);
            if(n==0)throw Error();
            if(n>=actual.Capacity||!actual.ToString().Equals(requested,StringComparison.OrdinalIgnoreCase))
                throw new IOException("La ruta apunta a otra ubicación. Se omitió.");
            return h;
        }catch{h.Dispose();throw;}
    }
    public IDisposable LockFolder(string path){
        Info info;return Open(path,true,false,out info);
    }
    public IEnumerable<TempChild> Contents(string directory){
        FindData data;var handle=FindFirstFileW(@"\\?\"+directory+@"\*",out data);
        if(handle==new IntPtr(-1)){
            int code=Marshal.GetLastWin32Error();if(code==2)yield break;
            throw new Win32Exception(code);
        }
        try{
            do{
                if(data.Name!="."&&data.Name!="..")yield return new TempChild{Name=data.Name,Attributes=data.Attributes};
            }while(FindNextFileW(handle,out data));
            int code=Marshal.GetLastWin32Error();if(code!=18)throw new Win32Exception(code);
        }finally{FindClose(handle);}
    }
    public long DeleteOne(string path,bool directory){
        Info info;
        using(var h=Open(path,directory,true,out info)){
            bool readOnly=(info.Attributes&FileAttributes.ReadOnly)!=0;
            // FileDispositionInfoEx permite quitar solo la entrada, sin cambiar ACL ni atributos en el archivo.
            uint flags=readOnly?0x11u:1u;
            if(!SetFileInformationByHandle(h,readOnly?21:4,ref flags,4))throw Error();
            return ((long)info.SizeHi<<32)|info.SizeLo;
        }
    }
}
}
