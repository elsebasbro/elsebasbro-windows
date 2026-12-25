using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using Elsebasbro;

// Pruebas sin cambios en el sistema operativo.
class Memory : ISystem, IJournal {
    public Dictionary<string,string> Data=new Dictionary<string,string>();
    public Dictionary<string,Entry> Entries=new Dictionary<string,Entry>();
    public int Writes;
    public bool Fail,Block,Crash;
    public List<Entry> Load(){return Entries.Values.OrderByDescending(x=>x.Stamp).Select(x=>x.Copy()).ToList();}
    public void Save(Entry e){if(Block)throw new IOException();Entries[e.Stamp]=e.Copy();}
    public void Drop(Entry e){Entries.Remove(e.Stamp);}
    public string Read(Item i){return Data.ContainsKey(i.Id)?Data[i.Id]:"-";}
    public void Write(Item i,string v){
        if(Fail)throw new IOException();
        if(!Load().Any(e=>e.Active&&e.Id==i.Id))throw new Exception("Sin respaldo");
        Data[i.Id]=v;Writes++;
        if(Crash)throw new IOException();
    }
    public string Execute(Item i,string value){Writes++;return "OK";}
}
partial class Test {
    static int n;
    static void Check(bool good,string label){
        if(!good)throw new Exception("Error · "+label);
        n++;Console.WriteLine("OK "+label);
    }
    static bool Fails(Action a){try{a();return false;}catch{return true;}}
    static void Main(string[] args){
        Compatibility(args);
        TestFiles();BatchChecks();
        var c=new Catalog();var mem=new Memory();var engine=new Engine(mem,mem);
        var x=c.FindId("ads");
        Check(c.Select(i=>i.Id).Distinct().Count()==c.Count,"Identificadores únicos");
        Check(c.Where(i=>i.Type==Kind.Reg).Select(i=>i.Key+i.Name).Distinct().Count()==c.Count(i=>i.Type==Kind.Reg),"Un solo ajuste por destino");
        Check(c.All(i=>i.Valid(i.Target)),"Valores de catálogo");
        Check(c.Recommended().Length==10&&c.Recommended().Distinct().Count()==10&&c.Recommended().All(id=>c.FindId(id).Reversible&&c.FindId(id).Type==Kind.Reg&&!c.FindId(id).Admin),"10 ajustes únicos, reversibles y sin elevación");
        Check(c.Where(i=>i.Type==Kind.Service).Count()==17&&c.Where(i=>i.Type==Kind.Service).All(i=>Details.Describe(i).Length>80),"Ayuda para los 17 servicios");
        Check(Details.Match(c.FindId("lfsvc"),"ubicacion")&&Details.Match(c.FindId("wisvc"),"WISVC")&&Details.Match(c.FindId("XboxGipSvc"),"mandos"),"Búsqueda por descripción, identificador y acentos");
        Check(c.Where(i=>i.Type==Kind.Package).All(i=>typeof(View).Assembly.GetManifestResourceNames().Contains(View.LogoName(i.Id)+".png")),"Logos de los 14 paquetes incrustados");
        Check(new Usage{Total=50,Free=10}.Percent==80&&!new Usage().Valid,"Lectura de uso y sin lectura disponible");
        var m2=new Memory();var e2=new Engine(m2,m2);
        var options=c.Recommended().Select(id=>e2.Prepare(c.FindId(id))).ToList();
        Check(options.Count==10&&m2.Writes==0&&m2.Load().Count==0,"Vista previa de optimización sin escrituras");
        foreach(var option in options)e2.Apply(option);
        Check(m2.Writes==10&&m2.Load().Count==10&&options.All(o=>e2.Prepare(o.X)==null),"Se omiten ajustes recomendados ya aplicados");
        foreach(var r in m2.Load())e2.Apply(e2.Prepare(c.FindId(r.Id),r));
        Check(m2.Load().All(r=>!r.Active)&&m2.Data.Values.All(v=>v=="-"),"Deshacer la selección recomendada en el modelo");
        mem.Data["otro"]="valor ajeno";
        var step=engine.Prepare(x);
        Check(step.Before=="-"&&mem.Entries.Count==0&&mem.Writes==0,"Revisión sin escrituras");
        engine.Apply(step);
        Check(mem.Load().Count==1&&mem.Load()[0].Before=="-"&&mem.Data["otro"]=="valor ajeno","Solo el ajuste cambiado");
        Check(engine.Prepare(x)==null&&mem.Load().Count==1,"No duplica si ya estaba aplicado");
        var undo=engine.Prepare(x,mem.Load()[0]);engine.Apply(undo);
        Check(mem.Read(x)=="-"&&!mem.Load()[0].Active&&mem.Load()[0].Before=="","Restauración de valor ausente y descarte del respaldo");
        mem.Data[x.Id]="1";step=engine.Prepare(x);mem.Data[x.Id]="0";
        Check(Fails(()=>engine.Apply(step))&&mem.Entries.Count==1,"Cambio externo tras revisión");
        mem.Data[x.Id]="1";mem.Block=true;
        Check(Fails(()=>engine.Apply(step))&&mem.Data[x.Id]=="1","Sin permiso para respaldar, no se aplica");
        mem.Block=false;mem.Fail=true;
        Check(Fails(()=>engine.Apply(step))&&mem.Entries.Count==1,"Fallo sin modificación no conserva copia");
        mem.Fail=false;mem.Crash=true;
        Check(Fails(()=>engine.Apply(step))&&mem.Load().Any(r=>r.Active&&r.Before=="1"),"Respaldo disponible tras interrupción");
        mem.Crash=false;var record=mem.Load().First(r=>r.Active);mem.Data[x.Id]="-";
        Check(Fails(()=>engine.Prepare(x,record)),"No sobrescribe ajustes posteriores");
        mem.Data[x.Id]="0";engine.Apply(engine.Prepare(x,record));
        Check(mem.Data[x.Id]=="1","Recuperación de valor DWORD");
        var perm=c.FindId("permcontacts");mem.Data[perm.Id]="Allow";
        engine.Apply(engine.Prepare(perm));engine.Apply(engine.Prepare(perm,mem.Load().First(e=>e.Active)));
        Check(mem.Data[perm.Id]=="Allow","Restauración de permiso de texto");
        var service=c.FindId("MapsBroker");mem.Data[service.Id]="2d";
        engine.Apply(engine.Prepare(service));engine.Apply(engine.Prepare(service,mem.Load().First(e=>e.Active)));
        Check(mem.Data[service.Id]=="2d","Inicio automático retrasado");
        mem.Data[service.Id]="0";
        Check(Fails(()=>engine.Prepare(service)),"Evita estado de servicio no admitido");
        foreach(string id in new[]{"temp","xbox"}){
            var item=c.FindId(id);mem.Data[id]="ejemplo";
            engine.Apply(engine.Prepare(item));
            var line=mem.Load().First(e=>e.Id==id);
            Check(!line.Active&&line.Before==""&&line.After=="","Sin copia de datos · "+id);
        }
        mem.Data["glass"]="1";var rc=c.FindId("glass");
        engine.Apply(engine.Prepare(rc));var old=mem.Load().First(e=>e.Active);undo=engine.Prepare(rc,old);
        mem.Drop(old);Check(Fails(()=>engine.Apply(undo)),"No restaura un respaldo obsoleto");
        var ui=new View{Cat=c,Installed=new HashSet<string>(c.Where(i=>i.Type==Kind.Package).Select(i=>i.Key)),History=mem.Load(),Build="19045",Plan=options};
        ui.Machine.Ram=Environment.Is64BitProcess?new Usage{Total=32L<<30,Free=21367462297}:new Usage{Total=3L<<30,Free=1234746229};
        ui.Machine.Disk=new Usage{Total=931L<<30,Free=401L<<30};
        ui.Machine.Cpu=Environment.Is64BitProcess?"AMD Ryzen 7 5700G":"Intel Core 2 Duo";ui.Machine.Drive="C:";
        ui.Machine.Startup.Add(new StartupRow{Name="OneDrive",Source="Registro",Scope="Tu cuenta"});
        foreach(var i in c)ui.Current[i.Id]=i.Type==Kind.Service?"3":"-";
        ui.Current["DiagTrack"]="2";ui.Current["MapsBroker"]="2d";ui.Current["RetailDemo"]="4";
        foreach(int width in new[]{868,1140,1400}){
            using(var image=new Bitmap(width,width==868?550:780))
            using(var g=Graphics.FromImage(image)){
                foreach(var page in ui.Pages.Concat(new[]{"Revisar cambios","Resultados"})){
                    ui.Page=page;ui.Scroll=0;ui.Hover="";ui.Pinned="";ui.Selected.Clear();ui.Search="";
                    if(page=="Revisar cambios")ui.Mode="Optimización";else ui.Mode="Personalizado";
                    if(page=="Aplicaciones")ui.Selected.Add("clip");
                    if(page=="Servicios")ui.Selected.Add("MapsBroker");
                    ui.Draw(g,image.Width,image.Height);
                    if(page=="Configuración")Check(ui.Hits.Any(h=>h.Key=="checkpc"),"Diagnóstico accesible a "+width);
                    if(page=="Inicio"){
                        Check(ui.Hits.Count(a=>a.Key=="optimize"||a.Key=="custom")==2&&!ui.Hits.Any(a=>a.Key.StartsWith("profile:")),"Dos modos de inicio a "+width);
                        if(width==1140)Check(ui.Maximum==0,"Inicio completo sin desplazamiento a 1140");
                    }
                    if(page=="Servicios"){
                        var info=ui.Hits.First(a=>a.Key=="info:MapsBroker");
                        Check(!ui.Hits.Any(a=>a.Key.Contains("set:")&&a.Box.IntersectsWith(info.Box)),"Ayuda separada del interruptor a "+width);
                        ui.Hover="info:DiagTrack";ui.Draw(g,image.Width,image.Height);
                        Check(ui.Selected.Count==1&&ui.Selected.Contains("MapsBroker"),"La ayuda no altera la selección a "+width);
                    }
                    if(width!=1400)image.Save(page+width+".png",System.Drawing.Imaging.ImageFormat.Png);
                    foreach(int scroll in new[]{0,ui.Maximum}){
                        ui.Scroll=scroll;ui.Draw(g,image.Width,image.Height);
                        foreach(var hit in ui.Hits)
                            if(hit.Box.Left<0||hit.Box.Right>width||hit.Box.Bottom>image.Height||hit.Box.Top<0)throw new Exception(page+" "+hit.Key+" fuera de ventana");
                    }
                }
                Check(true,"11 pantallas a "+width+" px");
                ui.Page="Servicios";ui.Hover="";ui.Selected.Clear();
                foreach(var i in c.Where(j=>j.Type==Kind.Service)){
                    ui.Search=i.Name;ui.Scroll=0;ui.Pinned="info:"+i.Id;ui.Draw(g,width,image.Height);
                    if(!ui.Hits.Any(h=>h.Key==ui.Pinned))throw new Exception(i.Id+" sin ayuda");
                    if(ui.HelpBounds.IsEmpty||ui.HelpBounds.Bottom>image.Height-79||ui.HelpBounds.Left<178||ui.HelpBounds.Top<94)throw new Exception(i.Id+" ayuda fuera del contenido");
                }
                Check(ui.Selected.Count==0,"Se pueden abrir 17 fichas sin marcar cambios a "+width);
                Check(true,"Las 17 fichas respetan el pie de ventana a "+width);
                ui.Pinned=ui.Search="";ui.Page="Aplicaciones";ui.Busy="Revisando";ui.Draw(g,width,image.Height);
                Check(ui.Hits.Count==0,"Interacciones bloqueadas durante la revisión a "+width);
                ui.Busy="";
            }
        }
        ui.Dispose();
        Console.WriteLine(n+" pruebas superadas.");
    }
}
