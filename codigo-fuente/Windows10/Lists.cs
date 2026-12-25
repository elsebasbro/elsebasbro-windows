using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;

namespace Elsebasbro {
partial class View {
    void BulkTools(){
        var rows=Scope();
        int n=rows.Count(i=>Marked.Contains(i.Id));
        bool apps=Page=="Aplicaciones";
        int y=top, edge=X+B;
        Box(X,y,B,60,Tile,12,true);
        string title=n>0&&n==rows.Count?"Desmarcar todo":"Seleccionar todo";
        Button("markall",title,X+9,y+10,153,40,false,rows.Count>0);
        if(apps){
            Button("bulk:remove","Desinstalar",edge-134,y+10,124,40,false,rows.Any(i=>Marked.Contains(i.Id)&&CanRemove(i)));
            edge-=132;
        }
        bool canAct=n>0&&(!apps||rows.Any(i=>Marked.Contains(i.Id)&&Available(Cat.FindId("bg_"+i.Id))));
        Button("bulk:off","Desactivar",edge-130,y+10,120,40,true,canAct);
        Button("bulk:on","Activar",edge-234,y+10,96,40,false,canAct);
        Txt(n+" de "+rows.Count+(edge-X>=590?" marcados":""),X+165,y,edge-X-405,59,13,n>0?Cream:Gray,false,true);
        string desc;
        switch(Page){
            case "Aplicaciones":desc="Activar y desactivar solo afectan al segundo plano de las apps compatibles.";break;
            case "Servicios":desc="Cambia el tipo de inicio. Los servicios en ejecución seguirán activos hasta reiniciar.";break;
            case "Arranque":desc="Cambia el próximo inicio de sesión. Se omiten entradas protegidas o desconocidas.";break;
            case "Efectos":desc="Las advertencias indican cambios que pueden afectar la experiencia de uso.";break;
            default:desc="Activar permite la función indicada. Desactivar limita su uso en tu cuenta.";break;
        }
        if(Search!="")desc="Solo se seleccionan y modifican las coincidencias del filtro actual.";
        Txt(Feedback==""?desc:Feedback,X+1,y+63,B-2,31,13,Feedback==""?Gray:Warm);
        top+=101;
    }
    void Category(string label,string category,List<Item> rows,bool select){
        var can=rows.Where(x=>Available(x)).ToList();
        bool all=can.Count>0&&can.All(i=>Marked.Contains(i.Id));
        Txt(label+"  ·  "+rows.Count,X,Y,B-188,39,17,Cream,true);
        if(select)Button("group:"+category,all?"Desmarcar grupo":"Seleccionar grupo",X+B-164,Y,164,36,false,can.Count>0);
        Y+=47;
    }
    void Row(Item x){
        bool app=x.Type==Kind.Package;
        
        bool enabled=Available(x);
        bool mark=Marked.Contains(x.Id)&&enabled;
        bool pending=Pending(x)!="";
        string key="mark:"+x.Id;
        bool hot=Hover==key||Hover=="info:"+x.Id||Hover=="choose:"+x.Id;
        int h=70;
        int right=X+B;
        if(Y+h<top||Y>=bottom){Y+=h+7;return;}
        Box(X,Y,B,h,hot?Over:pending||mark?Tone:Tile,11,true);
        {
            Box(X+16,Y+25,20,20,mark?Cream:enabled?C(0x363636):Tile,5,true);
            if(mark)Glyph("check",X+19,Y+28,14,Bg);
            if(enabled)Add(key,x.Title,X,Y,B-204,h);
        }
        int start=X+51;
        if(app){
            Logo(x.Id,start,Y+18,34);start+=47;
        }
        int max=right-start-219;
        string caption=x.Title,hint=x.Hint;
        if(app){
            var bg=Cat.FindId("bg_"+x.Id);
            hint=Installed==null?"Consultando el inventario":!enabled?"No instalada":!CanRemove(x)?"Protegida por Windows":GlobalOff?"Segundo plano desactivado en Windows":!Available(bg)?"Sin control de segundo plano":"Segundo plano · "+bg.Format(Current[bg.Id]);
        }
        else if(x.Type==Kind.Startup||x.Type==Kind.Service){
            string status=x.Type==Kind.Startup&&x.Boot.Locked?"Protegido":enabled?x.Format(Current[x.Id]):"Sin lectura";
            if(B<756){
                hint=status+"   /   "+hint;
            }else{
                Txt(status,right-357,Y,145,h,13,enabled?Ink:Gray,false,true);
                max-=153;
            }
        }else if(x.Binary){
            string status=enabled?x.Format(Current[x.Id]):"Sin lectura";
            if(B>=756){
                Txt(status,right-351,Y,140,h,13,enabled?Ink:Gray,false,true);
                max-=147;
            }else hint=status+"   /   "+hint;
        }
        bool warn=x.Caution;
        if(warn){
            Box(start,Y+12,18,18,C(0x584131),5);
            Txt("!",start,Y+11,18,19,13,Warn,true,true);
        }
        Txt(caption,start+(warn?24:0),Y+8,max-(warn?24:0),26,15,enabled?Cream:Dim,true);
        Txt(hint,start,Y+34,max,25,13,warn?Warn:Gray);
        HelpIcon(x,right-198,Y+19);
        if(enabled||pending){
            Box(right-154,Y+15,140,40,pending?Cream:Hover=="choose:"+x.Id?Over:C(0x303030),8,!pending);
            Txt(Label(x),right-150,Y+15,106,40,13,pending?Bg:Cream,pending,true);
            Glyph("down",right-41,Y+26,18,pending?Bg:Cream);
            Add("choose:"+x.Id,"Elegir acción para "+x.Title,right-154,Y+12,140,46);
        }else Txt(app?"No disponible":"Solo lectura",right-154,Y,140,h,13,Dim,false,true);
        Y+=h+7;
    }
    void Listing(){
        if(Page=="Aplicaciones"){
            if(GlobalOff&&Search=="")Line("Segundo plano desactivado","El permiso general de Windows tiene prioridad.","settings:privacy-backgroundapps","Abrir Windows","Aplicaciones");
            if(Installed==null)Line("Aplicaciones de tu cuenta",PackageStatus,PackageStatus.StartsWith("Consultando")?"":"inventory","Reintentar","Aplicaciones");
            var rows=Cat.Where(i=>i.Type==Kind.Package&&Match(i)).OrderByDescending(i=>Available(i)).ToList();
            int present=rows.Count(i=>Available(i));
            if(Installed!=null){
                Txt("Instaladas  ·  "+present,X,Y,B-172,39,17,Cream,true);
                Button("inventory","Actualizar",X+B-136,Y,136,36,false,true,"refresh");Y+=46;
            }
            foreach(var i in rows.Where(i=>Available(i)))Row(i);
            if(present==0&&Installed!=null)Note("No hay aplicaciones instaladas que coincidan con el catálogo y la búsqueda.");
            if(Installed!=null&&present<rows.Count){
                Heading("Sin instalar");
                foreach(var i in rows.Where(i=>!Available(i)))Row(i);
            }
            if(Details.Contains("OneDrive sincronización",Search))Heading("Otras opciones");
            if(Details.Contains("OneDrive sincronización",Search))LogoRow();
            return;
        }
        if(Page=="Servicios"||Page=="Arranque"){
            bool boot=Page=="Arranque";
            var rows=Cat.Where(x=>InPage(x)&&Match(x)&&(boot||Available(x)||Selected.Contains(x.Id))).ToList();
            Txt((boot?"Programas":"Servicios")+"  ·  "+rows.Count,X,Y,B-355,40,17,Cream,true);
            if(B>=756)Txt(boot?"Arranque":"Inicio actual",X+B-357,Y,145,40,13,Gray,true,true);
            Button("startup","Actualizar",X+B-154,Y,140,36,false,true,"refresh");Y+=47;
            if(boot&&Machine.Partial)Note("No se pudieron consultar todos los orígenes de inicio.",true);
            foreach(var i in rows)Row(i);
            if(rows.Count==0)Note(Search!=""?"No hay coincidencias.":"No se detectaron entradas compatibles.");
            int build;int.TryParse(Build,out build);
            if(boot&&build<17134)Line("Otras aplicaciones de inicio","Consulta la pestaña Inicio del Administrador de tareas.","taskmgr","Abrir Windows","Arranque");
            else if(boot)Line("Otras aplicaciones de inicio","Para las tareas de inicio de aplicaciones empaquetadas, abre Configuración de Windows.","settings:startupapps","Abrir Windows","Arranque");
            else if(Details.Contains("Windows Hello inicio de sesión biometría",Search))
                Line("Inicio de sesión y biometría","Gestiona Windows Hello en Configuración.","settings:signinoptions","Abrir Windows","Privacidad");
            return;
        }
        int old=Y;
        foreach(var group in Page=="Efectos"?new[]{"Efectos","Adicionales"}:new[]{"Anuncios","Privacidad","Permisos"}){
            var rows=Cat.Where(i=>i.Section==group&&Match(i)).ToList();
            if(rows.Count==0)continue;
            string name=group=="Efectos"?"Sugeridos":group=="Privacidad"?"Actividad y personalización":group=="Anuncios"?"Anuncios y sugerencias":group;
            if(Y!=old)Y+=10;
            Category(name,group,rows,true);
            foreach(var item in rows)Row(item);
        }
        if(Page=="Privacidad"&&Details.Contains("datos de diagnóstico",Search))
            Line("Datos de diagnóstico","Administra los datos opcionales en Windows.","settings:privacy-feedback","Abrir Windows");
        if(Page=="Efectos"&&Search=="")Line("Opciones de rendimiento","Consulta los efectos que ofrece tu compilación de Windows.","performance","Abrir Windows");
        if(Y==old)Note("No hay ajustes que coincidan con la búsqueda.");
    }
    void TempRow(string key,TempLocation location,bool chosen,string label,string icon){
        if(location==null)return;
        bool enabled=location.Valid;
        bool on=enabled&&chosen;
        Box(X,Y,B,82,Hover==key?Over:Tile,12,true);
        Box(X+16,Y+19,44,44,on?Tone:Over,11);
        Glyph(icon,X+27,Y+30,22,on?Cream:Gray);
        int rw=B>735?188:154;
        Txt(location.Title,X+77,Y+12,B-81-rw,27,16,enabled?Cream:Dim,true);
        Txt(enabled?location.Path:location.Error,X+77,Y+40,B-87,28,13,enabled?Gray:Warn);
        Txt(label,X+B-rw,Y+12,rw-57,28,12,on?Warm:Gray,true,true);
        Box(X+B-40,Y+16,20,20,on?Cream:Over,5,true);
        if(on)Glyph("check",X+B-37,Y+19,14,Bg);
        if(enabled)Add(key,location.Title,X,Y,B,82);
        Y+=92;
    }
    void CleanupPage(){
        Heading("Eliminar archivos temporales");
        Note("Se borrará el contenido de las carpetas marcadas, incluidas las subcarpetas, sin importar la fecha ni la extensión.");
        Y+=6;
        TempRow("tempUser",UserTemp,IncludeUser,"%TEMP%","Limpieza");
        TempRow("tempWin",WindowsTemp,IncludeWindows,@"Windows\Temp","windows");
        var paths=Chosen();
        bool uac=!Admin&&paths.Any(t=>t.SystemArea);
        Y+=6;
        Box(X,Y,B,88,C(0x2C2927),12,true);
        Txt("Borrado permanente",X+18,Y+12,B-244,29,15,Warn,true);
        Txt("Se omiten archivos en uso y enlaces.",X+18,Y+41,B-234,27,13,Ink);
        Button("cleanNow","Limpiar ahora",X+B-200,Y+21,181,46,true,paths.Count>0,"Limpieza");
        Y+=98;
        if(paths.Count==0)Note("Selecciona al menos una carpeta disponible.");
        else if(uac)Note("Windows pedirá permisos de administrador para limpiar su carpeta Temp.");
        if(LastClean!=null){
            Y+=6;Heading("Resultado de la limpieza");
            string[] labels={"Archivos eliminados","En uso","Otros omitidos"};
            int[] values={LastClean.Files,LastClean.Busy,LastClean.Skipped};
            for(int j=0;j<3;j++){
                int left=X+j*(B+10)/3,w=(B+10)/3-10;
                Box(left,Y,w,72,Tile,11,true);
                Txt(labels[j],left+14,Y+8,w-25,24,13,Gray);
                Txt(values[j].ToString("N0"),left+14,Y+31,w-22,31,20,Cream,true);
            }
            Y+=83;
            Note(CleanResult.Size(LastClean.Bytes)+" eliminados  /  "+CleanResult.Count(LastClean.Folders,"subcarpeta vacía retirada","subcarpetas vacías retiradas")+"  /  "+LastClean.Seconds.ToString("0.00")+" s");
            foreach(string text in LastClean.Notices)Note(text);
        }
    }
}
}
