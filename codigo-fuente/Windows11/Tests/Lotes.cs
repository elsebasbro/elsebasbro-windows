using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Threading;
using Elsebasbro;

partial class Test {
    static void BatchChecks(){
        var cat=new Catalog(true);
        var v=new View{Cat=cat,Page="Servicios",Build="26100"};
        var memory=new Memory();var eng=new Engine(memory,memory);
        foreach(var row in cat){
            v.Current[row.Id]=row.Type==Kind.Service?"3":row.Type==Kind.Background?"000":row.Type==Kind.Visual?"1":"-";
        }
        v.Current["RetailDemo"]="4";
        v.Current["DiagTrack"]="2";
        v.Current["MapsBroker"]="2d";
        v.MarkGroup("");
        Check(v.Marked.Count==17&&v.Selected.Count==0,"Seleccionar todos no prepara operaciones por sí solo");
        v.Bulk("on");
        Check(v.Selected.SetEquals(new[]{"RetailDemo"})&&v.Enabling.SetEquals(v.Selected)&&v.Feedback.Contains("16"),"Activar omite inicios manuales, automáticos y retrasados");
        v.MarkGroup("");v.Bulk("off");
        Check(v.Selected.Count==16&&!v.Selected.Contains("RetailDemo")&&v.Enabling.Count==0,"Desactivar ignora servicios deshabilitados");
        var svc=cat.FindId("MapsBroker");
        memory.Data[svc.Id]="2d";eng.Apply(eng.Prepare(svc));
        var restoreMode=eng.Prepare(svc,null,true);Check(restoreMode.After=="2d","Reactivar conserva el inicio retrasado previo");
        eng.Apply(restoreMode);
        Check(eng.Prepare(svc,null,true)==null,"Se vuelve a comprobar el servicio antes de aplicar");
        eng.Apply(eng.Prepare(svc,memory.Load().First(e=>e.Active)));
        Check(memory.Read(svc)=="4","Deshacer una reactivación de servicio");
        memory.Data["Fax"]="4";
        Check(eng.Prepare(cat.FindId("Fax"),null,true).After=="3","Sin copia, activar el servicio lo deja en Manual");
        v.ResetAll();v.Search="xbox";v.MarkGroup("");v.Bulk("off");
        Check(v.Selected.Count==3&&v.Selected.All(id=>cat.FindId(id).Title.Contains("Xbox")),"La selección se limita a las coincidencias del filtro");
        v.Search="";v.ResetAll();v.Page="Privacidad";
        v.MarkGroup("Anuncios");v.Bulk("off");
        Check(v.Selected.Count==4&&v.Selected.All(id=>cat.FindId(id).Section=="Anuncios"),"Lote de anuncios aislado");
        v.MarkGroup("Permisos");v.Bulk("on");
        Check(v.Enabling.Count==12&&v.Selected.Count==16,"Los lotes de permisos no sobrescriben otras categorías");
        var perm=cat.FindId("permcontacts");
        memory.Data[perm.Id]="Deny";eng.Apply(eng.Prepare(perm,null,true));
        Check(memory.Read(perm)=="Allow","Activar permite acceso y no invierte el permiso");
        eng.Apply(eng.Prepare(perm,memory.Load().First(a=>a.Id==perm.Id)));
        Check(memory.Read(perm)=="Deny","Deshacer el permiso recupera Deny");
        Check(cat.FindId("lang").Enabled("1")==false&&cat.FindId("thumbs").Enabled("0")==true,"Ajustes del Registro con lógica inversa");
        v.ResetAll();v.Page="Efectos";
        v.MarkGroup("Efectos");
        Check(v.Marked.SetEquals(new[]{"glass","shadow","anim","capture"}),"Cuatro sugeridos originales");
        v.MarkGroup("Adicionales");v.Bulk("off");
        Check(v.Selected.Count==19&&v.Scope("Adicionales").Count==15&&v.Scope().Count(r=>r.Caution)>=4,"19 efectos seleccionables y advertencias");
        Check(cat.Where(i=>i.Type==Kind.Visual).Select(i=>i.Spi).Distinct().Count()==11,"Once opciones independientes de SystemParametersInfo");
        var font=cat.FindId("font");memory.Data[font.Id]="1";eng.Apply(eng.Prepare(font));
        eng.Apply(eng.Prepare(font,memory.Load().First(a=>a.Id==font.Id)));
        Check(memory.Read(font)=="1","Restaurar un efecto visual en el modelo");
        v.ResetAll();v.Page="Aplicaciones";v.Installed=new HashSet<string>(cat.Where(a=>a.Type==Kind.Package).Take(9).Select(a=>a.Key));
        v.Current.Remove("bg_clip");v.Current["bg_todo"]="111";
        v.MarkGroup("");v.Bulk("off");
        Check(v.Selected.Count==7&&v.Selected.All(id=>id.StartsWith("bg_"))&&!v.Selected.Contains("bg_clip")&&!v.Selected.Contains("bg_todo"),"Segundo plano ignora los paquetes incompatibles, no instalados y ya restringidos");
        v.MarkGroup("");v.Bulk("remove");
        Check(v.Selected.Count==9&&v.Selected.All(id=>cat.FindId(id).Type==Kind.Package)&&!v.Selected.Contains("recall"),"Desinstalar excluye Recall y no duplica los permisos");
        v.MarkGroup("");v.Bulk("on");
        Check(v.Selected.SetEquals(new[]{"bg_todo"})&&v.Enabling.SetEquals(v.Selected),"Cambiar a activar descarta las desinstalaciones pendientes");
        var bg=cat.FindId("bg_todo");memory.Data[bg.Id]="11-";eng.Apply(eng.Prepare(bg,null,true));
        eng.Apply(eng.Prepare(bg,memory.Load().First(a=>a.Id==bg.Id)));
        Check(memory.Read(bg)=="11-","Restaurar todos los indicadores de segundo plano");
        Check(StartupRow.Enabled("-")&&StartupRow.Valid(StartupRow.Change("-",false))&&!StartupRow.Enabled(StartupRow.Change("-",false)),"Arranque sin valor explícito y desactivación");
        byte[] bytes=new byte[12];bytes[0]=6;
        string six=Convert.ToBase64String(bytes);
        Check(StartupRow.Change(StartupRow.Change(six,false),true)==six,"Los estados 6 y 7 de arranque conservan su formato");
        Check(!StartupRow.Valid("AAA")&&!StartupRow.Valid("AAAAAAAAAAAAAAAA")&&Fails(()=>StartupRow.Change("bad",true)),"Ignorar formatos desconocidos");
        v.ResetAll();v.Page="Arranque";
        foreach(string label in new[]{"OneDrive","Discord","Spotify","Steam","SecurityHealth","Ejemplo local"}){
            var boot=new StartupRow{Id="start_"+label.Replace(" ","_"),Name=label,Global=label=="Steam",Source="Registro",Scope=label=="Steam"?"Todo el equipo":"Tu cuenta"};
            var it=boot.ToItem();cat.Add(it);
            v.Current[it.Id]=label=="Discord"?StartupRow.Change("-",false):label=="Ejemplo local"?"bad":"-";
        }
        v.MarkGroup("");v.Bulk("off");
        Check(v.Selected.Count==3&&!v.Selected.Contains("start_Discord")&&!v.Selected.Contains("start_SecurityHealth")&&!v.Selected.Contains("start_Ejemplo_local"),"Arranque por lotes omite protegidos, desconocidos y desactivados");
        var startup=cat.FindId("start_Steam");
        memory.Data[startup.Id]="-";eng.Apply(eng.Prepare(startup));
        eng.Apply(eng.Prepare(startup,memory.Load().First(a=>a.Id==startup.Id)));
        Check(memory.Read(startup)=="-"&&startup.Admin,"Restaurar inicio global sin crear un valor ajeno");
        v.Assign(new[]{cat.FindId("RetailDemo")},"on");v.Assign(new[]{cat.FindId("xbox")},"off");
        var elevated=new View{Cat=cat};elevated.LoadSelection(v.PassSelection());
        Check(v.Selected.SetEquals(elevated.Selected)&&v.Enabling.SetEquals(elevated.Enabling),"La selección conserva la acción tras pedir permisos");
        elevated.LoadSelection(new[]{"-temp","-start_SecurityHealth","+xbox","-foo"});
        Check(v.Selected.SetEquals(elevated.Selected),"El relanzamiento no acepta operaciones fuera del catálogo");
        elevated.Dispose();
        foreach(int width in new[]{868,1140}){
            using(var b=new Bitmap(width,width==868?550:780))
            using(var g=Graphics.FromImage(b)){
                foreach(string page in new[]{"Aplicaciones","Arranque","Privacidad","Efectos","Servicios"}){
                    v.ResetAll();v.Page=page;v.MarkGroup("");v.Draw(g,width,b.Height);
                    Check(v.Hits.Any(h=>h.Key=="bulk:on")&&v.Hits.Any(h=>h.Key=="bulk:off")&&v.Hits.Any(h=>h.Key=="markall")&&(page!="Aplicaciones"||v.Hits.Any(h=>h.Key=="bulk:remove")),"Controles de lote en "+page+" a "+width);
                    b.Save("Panel"+page+width+".png",System.Drawing.Imaging.ImageFormat.Png);
                    v.Bulk("off");v.Draw(g,width,b.Height);
                    if(page=="Servicios")b.Save("Lote"+page+width+".png",System.Drawing.Imaging.ImageFormat.Png);
                    v.Scroll=v.Maximum;v.Draw(g,width,b.Height);
                    if(!v.Hits.Any(h=>h.Key=="markall"))throw new Exception("Barra fuera del área visible.");
                    v.Scroll=0;
                }
                v.ResetAll();v.Page="Limpieza";v.LastClean=null;
                v.UserTemp=new TempLocation("Temporales de tu cuenta",@"C:\Users\Ejemplo\AppData\Local\Temp",false);
                v.WindowsTemp=new TempLocation("Temporales de Windows",@"C:\Windows\Temp",true);
                v.IncludeWindows=v.IncludeUser=true;v.Draw(g,width,b.Height);
                b.Save("Directa"+width+".png",System.Drawing.Imaging.ImageFormat.Png);
                Check(v.Hits.Any(h=>h.Key=="cleanNow")&&v.Chosen().Count==2&&v.Selected.Count==0,"Dos carpetas y limpieza independiente de los otros cambios a "+width);
                Check(!v.Hits.Any(h=>h.Key=="scan"||h.Key=="review"||h.Key.StartsWith("age:")),"Sin análisis ni pasos de revisión general a "+width);
                v.IncludeWindows=false;
                Check(v.Chosen().Single().SystemArea==false,"Solo carpeta del usuario a "+width);
                v.IncludeUser=false;v.Draw(g,width,b.Height);
                Check(!v.Hits.Any(h=>h.Key=="cleanNow"),"Sin ubicación no se habilita el borrado a "+width);
                v.IncludeWindows=true;
                Check(v.Chosen().Single().SystemArea,"Solo Temp de Windows a "+width);
                v.IncludeUser=true;v.Busy="Eliminando temporales…";v.Draw(g,width,b.Height);
                Check(v.Hits.Count==0,"Sin doble ejecución durante el borrado a "+width);
                v.Busy="";v.Admin=true;
                v.LastClean=new CleanResult{Files=366,Busy=9,Skipped=3,Bytes=100680233,Folders=27,Seconds=1.87};
                v.LastClean.Notices.Add("Temporales de tu cuenta  ·  303 eliminados, 7 en uso, 1 omitido");
                v.LastClean.Notices.Add("Temporales de Windows  ·  63 eliminados, 2 en uso, 2 omitidos");
                v.Draw(g,width,b.Height);v.Scroll=v.Maximum;v.Draw(g,width,b.Height);
                b.Save("Resultado"+width+".png",System.Drawing.Imaging.ImageFormat.Png);v.Scroll=0;v.Admin=false;
            }
        }
        v.Dispose();
    }
}
