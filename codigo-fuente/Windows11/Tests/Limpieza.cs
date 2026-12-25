using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Elsebasbro;

// La prueba usa dos árboles desechables propios. No llama a Resolve ni accede a las carpetas de Windows.
partial class Test {
    sealed class LocalFiles : ITempFiles {
        public int Reads;
        public bool Immediate;
        public IDisposable LockFolder(string path){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
            return new MemoryStream();
        }
        public IEnumerable<TempChild> Contents(string path){
            Reads++;
            bool watch=Path.GetFileName(path)=="directo";
            foreach(var entry in Directory.EnumerateFileSystemEntries(path)){
                yield return new TempChild{Name=Path.GetFileName(entry),Attributes=File.GetAttributes(entry)};
                if(watch)Immediate=!File.Exists(entry);
            }
        }
        public long DeleteOne(string path,bool directory){
            if(directory){Directory.Delete(path,false);return 0;}
            if(Path.GetFileName(path)=="sin_permiso")throw new Win32Exception(5);
            long length;
            try{using(var h=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){length=h.Length;}}
            catch(IOException){throw new Win32Exception(32);}
            File.Delete(path);return length;
        }
    }
    [DllImport("libc",SetLastError=true)]static extern int symlink(string src,string target);
    static void TestFiles(){
        Check(Cleanup.TempName(@"C:\Windows\Temp")&&Cleanup.TempName(@"D:\tmp")&&Cleanup.TempName(@"C:\Users\Ejemplo\AppData\Local\TEMP\2"),"Aceptar rutas de temporales locales y de sesión");
        Check(!Cleanup.TempName(@"C:\")&&!Cleanup.TempName(@"C:\Users\Ejemplo")&&!Cleanup.TempName(@"C:\Windows")&&!Cleanup.TempName(@"C:\Users\Ejemplo\Documents")&&!Cleanup.TempName(@"\\servidor\Temp")&&!Cleanup.TempName(@"C:\..\Temp"),"Rechazar raíces, rutas de red o ajenas");
        Check(!Cleanup.SimpleName("..")&&!Cleanup.SimpleName(@"..\fuera")&&!Cleanup.SimpleName("/otro")&&!Cleanup.SimpleName("x:y"),"Limitar los nombres al directorio actual");
        var a=new TempLocation("a",@"C:\Usuarios\Temp",false);
        var b=new TempLocation("b",@"C:\usuarios\TEMP\1",false);
        var c=new TempLocation("c",@"C:\Windows\Temp",true);
        Check(Cleanup.Unique(new[]{b,c,a,a}).Count==2,"Evitar rutas duplicadas o contenidas");
        var root=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"test-"+Guid.NewGuid().ToString("N"))).FullName;
        string user=Directory.CreateDirectory(Path.Combine(root,"usuario")).FullName;
        string system=Directory.CreateDirectory(Path.Combine(root,"sistema")).FullName;
        string sub=Directory.CreateDirectory(Path.Combine(user,"directo")).FullName;
        Directory.CreateDirectory(Path.Combine(system,"sin archivos"));
        string inner=Directory.CreateDirectory(Path.Combine(system,"anidada","subcarpeta")).FullName;
        string used=Path.Combine(system,"abierto.dat");
        string outside=Path.Combine(root,"fuera");Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside,"no_tocar"),"prueba");
        string link=Path.Combine(user,"enlace");
        bool unix=Environment.OSVersion.Platform==PlatformID.Unix;
        if(unix)Check(symlink(outside,link)==0,"Crear enlace de prueba hacia una carpeta fuera de la selección");
        string old=Path.Combine(system,"antiguo.zip");
        foreach(var path in new[]{Path.Combine(sub,"recién creado.jpg"),Path.Combine(sub,"fichero"),old,Path.Combine(user,".oculto"),Path.Combine(inner,"hoy.dll"),Path.Combine(inner,"archivo.tmp"),Path.Combine(user,"sin_permiso"),used})
            File.WriteAllText(path,"abcd");
        File.SetLastWriteTimeUtc(old,DateTime.UtcNow.AddDays(-40));
        var fs=new LocalFiles();
        var dirs=new[]{new TempLocation("usuario",user,false),new TempLocation("equipo",system,true)};
        int progress=0;
        using(var hold=File.Open(used,FileMode.Open,FileAccess.Read,FileShare.None)){
            var result=Cleanup.Execute(fs,dirs,s=>progress++);
            Check(result.Files==6&&result.Bytes==24&&progress>0&&result.Notices.Count==2,"Borrar de ambas carpetas archivos recientes, antiguos, ocultos, de diversas extensiones y sin extensión");
            Check(result.Folders==4&&!Directory.Exists(inner)&&!Directory.Exists(sub),"Retirar únicamente subcarpetas vacías");
            Check(Directory.Exists(user)&&Directory.Exists(system),"Conservar ambas carpetas raíz");
            Check(result.Busy==1&&File.Exists(used)&&hold.Length==4,"Omitir un archivo bloqueado sin cerrar el proceso");
            Check(result.Skipped==(unix?2:1)&&File.Exists(Path.Combine(user,"sin_permiso")),"Continuar ante falta de permisos y enlaces");
            Check(fs.Reads==6&&fs.Immediate,"Borrado inmediato durante el recorrido, sin segunda pasada");
        }
        Check(File.ReadAllText(Path.Combine(outside,"no_tocar"))=="prueba","Conservar el destino externo de un enlace");
        if(unix)File.Delete(link);
        var next=Cleanup.Execute(fs,new[]{dirs[1]},null);
        Check(next.Files==1&&next.Busy==0&&!File.Exists(used),"Se puede eliminar el archivo al quedar libre");
        var empty=Cleanup.Execute(fs,new[]{dirs[1]},null);
        Check(empty.Files==0&&empty.Busy==0&&empty.Skipped==0,"Carpeta vacía sin error");
        File.Delete(Path.Combine(user,"sin_permiso"));
        for(int n=0;n<40;n++){
            var path=Directory.CreateDirectory(Path.Combine(user,"lote-"+n)).FullName;
            for(int j=0;j<250;j++)File.WriteAllText(Path.Combine(path,"archivo"+j+(j%2==0?".bin":"")),"x");
        }
        var load=Cleanup.Execute(fs,dirs,null);
        Check(load.Files==10000&&load.Folders==40&&load.Busy+load.Skipped==0&&!Directory.EnumerateFileSystemEntries(user).Any(),"Limpieza directa de 10 000 archivos de prueba en 40 subcarpetas");
        if(!unix){
            string check=Path.Combine(user,"recurso.bin");
            File.WriteAllText(check,"prueba");
            using(var h=File.Open(check,FileMode.Open,FileAccess.Read,FileShare.None))
                Check(Cleanup.Execute(new WindowsFiles(),dirs,null).Busy==1,"Windows detecta el bloqueo");
            Check(Cleanup.Execute(new WindowsFiles(),dirs,null).Files==1&&!File.Exists(check),"Windows elimina el archivo libre por identificador");
        }
        Directory.Delete(root,true);
    }
}
