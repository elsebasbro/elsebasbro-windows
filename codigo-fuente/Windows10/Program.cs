using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Security.Principal;

[assembly:AssemblyTitle("Elsebasbro 4.2 para Windows 10")]
[assembly:AssemblyProduct("Elsebasbro")]
[assembly:AssemblyVersion("4.2.0.0")]
[assembly:AssemblyFileVersion("4.2.0.0")]

namespace Elsebasbro {
static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args){
        try {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string error=Win10.ArchitectureError(Environment.Is64BitOperatingSystem,Environment.Is64BitProcess);
            if(error!=""){MessageBox.Show(error,"Elsebasbro 4.2");return;}
            int revision;
            int build=Win.Build(out revision);
            if(build==0){MessageBox.Show("Esta edición requiere Windows 10 de escritorio. Comprueba la versión con winver.","Elsebasbro 4.2");return;}
            Application.Run(new Window(build,revision,args));
        }catch(Exception e){MessageBox.Show(e.Message,"Elsebasbro 4.2",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
class MenuColors : ProfessionalColorTable {
    public override Color MenuItemSelected {get{return Color.FromArgb(64,59,54);}}
    public override Color MenuItemBorder {get{return View.Cream;}}
    public override Color MenuBorder {get{return View.Edge;}}
    public override Color ToolStripDropDownBackground {get{return View.Tile;}}
}
class Window : Form {
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attr,ref int value,int size);
    protected override void OnHandleCreated(EventArgs e){
        base.OnHandleCreated(e);
        try{int dark=1;DwmSetWindowAttribute(Handle,20,ref dark,4);}catch{}
    }
    protected override void OnFormClosed(FormClosedEventArgs e){
        v.Dispose();base.OnFormClosed(e);
    }
    View v=new View();
    Win sys=new Win();
    Engine engine;
    TextBox search=new TextBox();
    float scale;
    readonly int osBuild,osRevision;
    bool dragging,changing;
    const string AppName="Elsebasbro 4.2";
    public Window(int build,int revision,string[] args){
        osBuild=build;osRevision=revision;
        v.Admin=Win.IsAdmin;v.Build=build.ToString();
        v.Cat=new Catalog(build,revision);
        engine=new Engine(sys,new Journal());
        BackColor=View.Bg;Text=AppName+"   ·   "+Win10.Edition+(v.Admin?"   ·   Administrador":"");
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var area=Screen.PrimaryScreen.WorkingArea;
        using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,Math.Min((area.Width-26)/868f,(area.Height-68)/550f));
        scale=Math.Max(.65f,scale);
        MinimumSize=new Size(Px(864)+16,Px(550)+40);
        ClientSize=new Size(Math.Min(area.Width-40,Px(1140)),Math.Min(area.Height-79,Px(780)));
        DoubleBuffered=true;ResizeRedraw=true;KeyPreview=true;
        search.Visible=false;search.BorderStyle=BorderStyle.None;
        search.Font=new Font("Segoe UI",14*scale,FontStyle.Regular,GraphicsUnit.Pixel);
        search.BackColor=View.Tile;search.AccessibleName="Buscar en esta sección";search.ForeColor=View.Ink;
        search.TextChanged+=(s,e)=>{v.Search=search.Text;v.Scroll=0;v.Marked.Clear();v.Feedback="";v.Pinned=v.Hover=v.FocusKey="";Invalidate();};
        search.LostFocus+=(s,e)=>{if(search.Text=="")search.Visible=false;Invalidate();};
        Controls.Add(search);
        bool direct=args.Length>=3&&args[0]=="--abrir-limpieza"&&v.Admin;
        if(args.Length>=2&&(args[0]=="--revisar"||direct)&&v.Admin){
            if(WindowsIdentity.GetCurrent().User.Value!=args[1])throw new Exception("Usa la misma cuenta para revisar estos cambios.");
            v.UpdateStartup();v.LoadSelection(args.Skip(direct?3:2));
            if(direct){
                if(args[2]!="ambas"&&args[2]!="windows")throw new Exception("Selección de limpieza no reconocida.");
                v.IncludeUser=args[2]=="ambas";v.IncludeWindows=true;v.Page="Limpieza";
            }
        }
        Shown+=(s,e)=>{
            v.Machine.Refresh();RefreshLocal();Inventory();
            if(direct){ShowLocations();BeginInvoke(new Action(CleanNow));}
        };
        var clock=new System.Windows.Forms.Timer{Interval=5000};
        clock.Tick+=(s,e)=>{if(v.Page=="Inicio"&&v.Busy==""&&WindowState!=FormWindowState.Minimized){v.Machine.Refresh();Invalidate();}};
        clock.Start();FormClosed+=(s,e)=>clock.Dispose();
        FormClosing+=(s,e)=>{if(v.Busy!=""&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
    }
    int Px(int i){return (int)Math.Round(i*scale);}
    void Inform(string msg){MessageBox.Show(this,msg,AppName,MessageBoxButtons.OK,MessageBoxIcon.Information);}
    bool Confirm(string msg){return MessageBox.Show(this,msg,AppName,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void RefreshLocal(){
        v.Current.Clear();
        try{v.GlobalOff=Background.GloballyOff();}catch{v.GlobalOff=false;}
        foreach(var x in v.Cat.Where(i=>i.Binary)){
            try{v.Current[x.Id]=sys.Read(x);}catch{}
        }
        try{v.History=engine.Log.Load();}catch(Exception e){Inform("No se pudo leer el historial. "+e.Message);}
    }
    async void Inventory(){
        if(changing)return;
        changing=true;
        v.PackageStatus="Consultando aplicaciones…";v.Installed=null;Invalidate();
        try{
            var snapshot=await Task.Run(()=>Win.Inventory());
            v.Installed=snapshot.Present;v.ProtectedApps=snapshot.Protected;v.PackageStatus="";
            foreach(var a in v.Cat.Where(i=>i.Type==Kind.Package&&v.ProtectedApps.Contains(i.Key)))v.ClearOne(a.Id);
            foreach(var a in v.Cat.Where(i=>i.Type==Kind.Package&&!v.Installed.Contains(i.Key))){v.ClearOne(a.Id);v.ClearOne("bg_"+a.Id);v.Marked.Remove(a.Id);}}
        catch{v.PackageStatus="No se pudo consultar Appx con PowerShell. Puedes usar el resto de las funciones.";}
        finally{changing=false;if(!IsDisposed)Invalidate();}
    }
    protected override void OnPaint(PaintEventArgs e){
        if(scale<=0)return;
        e.Graphics.ScaleTransform(scale,scale);
        int width=(int)(ClientSize.Width/scale),height=(int)(ClientSize.Height/scale);
        v.Draw(e.Graphics,width,height);
        if(v.Scroll>v.Maximum){v.Scroll=v.Maximum;v.Draw(e.Graphics,width,height);}
        var r=v.SearchBox;
        if(r.IsEmpty||v.Busy!="")search.Visible=false;
        else{
            search.Bounds=new Rectangle(Px(r.X),Px(r.Y+2),Px(r.Width),Px(r.Height));
            if(search.Text.Length>0)search.Visible=true;
        }
    }
    Hit At(Point pt){return v.Hits.LastOrDefault(h=>h.Box.Contains((int)(pt.X/scale),(int)(pt.Y/scale)));}
    void MoveScroll(int n){v.Scroll=Math.Max(0,Math.Min(n,v.Maximum));v.Pinned=v.Hover=v.FocusKey="";Invalidate();}
    void ScrollTo(int y){
        var bar=v.Hits.FirstOrDefault(i=>i.Key=="scroll");if(bar==null)return;
        MoveScroll((int)((y/scale-bar.Box.Top)*v.Maximum/bar.Box.Height));
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(dragging){ScrollTo(e.Y);return;}
        Hit hit=At(e.Location);string k=hit==null?"":hit.Key;
        if(k!=v.Hover){v.Hover=k;Cursor=k==""?Cursors.Default:Cursors.Hand;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){
        base.OnMouseLeave(e);v.Hover="";Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        if(v.Busy!="")return;
        var h=At(e.Location);
        if(v.Pinned!=""&&(h==null||h.Key!=v.Pinned)){v.Pinned=v.Hover=v.FocusKey="";Invalidate();return;}
        if(h==null||h.Key!="search")ActiveControl=null;
        if(h==null)return;
        if(h.Key=="scroll"){dragging=true;Capture=true;ScrollTo(e.Y);}
        else ClickHit(h);
    }
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)dragging=false;}
    protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);if(v.Busy=="")MoveScroll(v.Scroll-e.Delta*3/4);}
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(v.Busy!="")return true;
        if(key==Keys.Escape){
            if(v.Pinned!=""||v.Hover.StartsWith("info:")||v.FocusKey.StartsWith("info:")){v.Pinned=v.Hover=v.FocusKey="";Invalidate();}
            else if(search.Focused||search.Text!=""){search.Clear();ActiveControl=null;search.Hide();}
            else if(v.Page=="Revisar cambios")Go(v.Back);
            return true;
        }
        if(key==(Keys.Control|Keys.A)&&v.BatchPage&&!search.Focused){v.MarkGroup("");Invalidate();return true;}
        if(key==(Keys.Control|Keys.F)&&v.Searchable){FindInPage();return true;}
        if(search.Focused&&(key==Keys.Enter||key==Keys.Tab)){ActiveControl=null;return true;}
        if(search.Focused)return base.ProcessCmdKey(ref msg,key);
        if(key==Keys.PageDown||key==Keys.PageUp){MoveScroll(v.Scroll+(key==Keys.PageDown?250:-250));return true;}
        var hits=v.Hits.Where(h=>h.Key!="scroll"&&!h.Key.StartsWith("toggle:")).ToList();
        int at=hits.FindIndex(h=>h.Key==v.FocusKey);
        if(hits.Count>0&&(key==Keys.Tab||key==(Keys.Shift|Keys.Tab)||key==Keys.Down||key==Keys.Up)){
            int dir=key==Keys.Up||key==(Keys.Shift|Keys.Tab)?-1:1;
            v.Pinned=v.Hover="";
            v.FocusKey=hits[(at+dir+hits.Count)%hits.Count].Key;Invalidate();return true;
        }
        if((key==Keys.Space||key==Keys.Enter)&&at>=0){ClickHit(hits[at]);return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    void FindInPage(){v.Pinned=v.Hover=v.FocusKey="";search.Show();search.Focus();search.SelectAll();}
    void Go(string page){
        v.Page=page;v.Marked.Clear();v.Feedback="";v.Pinned=v.Hover=v.FocusKey="";v.Scroll=0;search.Clear();search.Hide();
        if(page=="Arranque"||page=="Historial")v.UpdateStartup();
        if(page=="Historial"||v.BatchPage)RefreshLocal();
        if(page=="Inicio")v.Machine.Refresh();
        if(page=="Limpieza")ShowLocations();
        if(page!="Inicio"&&page!="Revisar cambios"&&page!="Resultados")v.Mode="Personalizado";
        if(page!="Revisar cambios")v.Plan.Clear();
        Invalidate();
    }
    void Popup(Hit h,string id){
        Item item=v.Cat.FindId(id);
        if(item==null)return;
        var menu=new ContextMenuStrip{Font=new Font("Segoe UI",10),BackColor=View.Tile,ForeColor=View.Cream,
            ShowImageMargin=false,Renderer=new ToolStripProfessionalRenderer(new MenuColors())};
        Action<string> pick=verb=>{v.Assign(new[]{item},verb);Invalidate();};
        menu.Items.Add("Sin cambios",null,(s,e)=>pick("keep"));
        {
            bool app=item.Type==Kind.Package;
            bool support=!app||v.Available(v.Cat.FindId("bg_"+id));
            string suffix=app?" en segundo plano":"";
            menu.Items.Add("Activar"+suffix,null,(s,e)=>pick("on")).Enabled=support;
            menu.Items.Add("Desactivar"+suffix,null,(s,e)=>pick("off")).Enabled=support;
            if(app)menu.Items.Add("Desinstalar",null,(s,e)=>pick("remove")).Enabled=v.CanRemove(item);
        }
        menu.Closed+=(s,e)=>BeginInvoke(new Action(()=>menu.Dispose()));
        menu.Show(this,new Point(Px(h.Box.Right-176),Px(h.Box.Bottom)));
    }
    void Settings(string page){
        try{Process.Start(new ProcessStartInfo("ms-settings:"+page){UseShellExecute=true});}
        catch(Exception e){Inform(e.Message);}
    }
    void Elevate(){
        if(v.Admin)return;
        if(!Confirm("Se volverá a abrir Elsebasbro como administrador con tu selección. Revisa de nuevo antes de aplicar. Para restaurar, vuelve al historial."))return;
        var info=new ProcessStartInfo(Application.ExecutablePath,"--revisar "+WindowsIdentity.GetCurrent().User.Value+" "+string.Join(" ",v.PassSelection())){Verb="runas",UseShellExecute=true};
        if(info.Arguments.Length>30000){Inform("Demasiadas entradas para elevar permisos juntas. Abre el programa como administrador o divide el lote.");return;}
        if(Process.Start(info)!=null)Close();
    }
    void ClickHit(Hit hit){
        if(v.Busy!="")return;
        v.FocusKey="";
        if(hit.Key.StartsWith("info:")){v.Pinned=v.Pinned==hit.Key?"":hit.Key;v.Hover="";Invalidate();return;}
        v.Pinned=v.Hover="";
        string action=hit.Key.StartsWith("toggle:")?hit.Key.Substring(7):hit.Key;
        string[] args=action.Split(new char[] { ':' }, StringSplitOptions.None);string arg=args.Length>1?args[1]:"";
        try{
            switch(args[0]){
                case "open":case "page": Go(arg);break;
                case "undo":Go("Historial");if(!v.History.Any(e=>e.Active))Inform("No hay ajustes pendientes de restauración.");break;
                case "settings":Settings(arg);break;
                case "admin":Elevate();break;
                case "checkpc":CheckComputer();break;
                case "inventory":RefreshLocal();Inventory();break;
                case "startup":if(v.Page=="Arranque")v.UpdateStartup();RefreshLocal();break;
                case "taskmgr":Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"Taskmgr.exe")){UseShellExecute=true});break;
                case "performance":Process.Start(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"SystemPropertiesPerformance.exe")){UseShellExecute=true});break;
                case "markall":v.MarkGroup("");break;
                case "mark":v.Mark(arg);break;
                case "group":v.MarkGroup(arg);break;
                case "bulk":v.Bulk(arg);break;
                case "choose":Popup(hit,arg);break;
                case "refresh":if(v.Page=="Limpieza")ShowLocations();else{v.Machine.Refresh();RefreshLocal();Inventory();}break;
                case "clear":search.Clear();search.Hide();ActiveControl=null;break;
                case "locate":Go("Aplicaciones");search.Text=v.Cat.FindId(arg).Title;break;
                case "search":FindInPage();break;
                case "optimize":
                    if(v.Selected.Count>0&&!Confirm("¿Sustituir la selección pendiente por los ajustes recomendados? Podrás revisarlos antes de aplicar."))return;
                    v.ResetAll();v.Selected.UnionWith(v.Cat.Recommended());v.Mode="Optimización";Review(null);break;
                case "custom":
                    if(v.Mode=="Optimización")v.ResetAll();
                    Go("Aplicaciones");break;
                case "reset":v.ResetAll();break;

                case "tempUser":v.IncludeUser=!v.IncludeUser;v.LastClean=null;break;
                case "tempWin":v.IncludeWindows=!v.IncludeWindows;v.LastClean=null;break;
                case "cleanNow":CleanNow();break;
                case "review":Review(null);break;
                case "restore":Review(v.History.First(i=>i.Stamp==arg));break;
                case "back":Go(v.Back);break;
                case "apply":Apply();break;
                case "finish":Go("Inicio");break;
            }
            if(!IsDisposed)Invalidate();
        }catch(Exception e){Inform(e.Message);}
    }
    void Busy(string text){v.Busy=text;UseWaitCursor=text!="";Invalidate();}
    async void CheckComputer(){
        if(v.Busy!="")return;
        Busy("Comprobando la compatibilidad de este equipo…");
        try{
            string report=await Task.Run(()=>Compatibility.Check(osBuild,osRevision));
            if(!IsDisposed)MessageBox.Show(this,report,"Compatibilidad del equipo",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception e){Inform("No se pudo completar la comprobación. "+e.Message);}
        finally{if(!IsDisposed)Busy("");}
    }
    void ShowLocations(){
        v.UserTemp=Cleanup.Resolve(false);
        v.WindowsTemp=Cleanup.Resolve(true);
        v.LastClean=null;
    }
    async void CleanNow(){
        if(v.Page!="Limpieza"||v.Busy!="")return;
        try{
            var locations=v.Chosen();
            if(locations.Count==0){Inform("No hay carpetas disponibles.");return;}
            if(!v.Admin&&locations.Any(t=>t.SystemArea)){
                string args="--abrir-limpieza "+WindowsIdentity.GetCurrent().User.Value+" "+(v.IncludeUser?"ambas":"windows")+" "+string.Join(" ",v.PassSelection());
                if(args.Length>30000){Inform("Completa los cambios pendientes antes de elevar permisos.");return;}
                try{
                    var start=new ProcessStartInfo(Application.ExecutablePath,args){Verb="runas",UseShellExecute=true};
                    using(var elevated=Process.Start(start))if(elevated!=null)Close();
                }catch(System.ComponentModel.Win32Exception e){
                    if(e.NativeErrorCode!=1223)throw;
                    Inform("Se canceló la solicitud de permisos. No se borró ningún archivo.");
                }
                return;
            }
            string list=string.Join("\n",locations.Select(t=>"•  "+t.Path));
            if(!Confirm("¿Eliminar permanentemente todo el contenido de estas carpetas?\n\n"+list+
                "\n\nSe incluyen los archivos recientes y de cualquier extensión. Se omiten los archivos en uso y los enlaces. No se enviará nada a la Papelera."))return;
            v.LastClean=null;
            Busy("Eliminando temporales…");Update();
            try{
                var progress=new Progress<string>(msg=>{if(v.Busy!=""){v.Busy=msg;Invalidate();}});
                var result=await Task.Run(()=>{
                    using(var gate=new Mutex(false,@"Local\Elsebasbro42Clean")){
                        try{if(!gate.WaitOne(0))throw new Exception("Ya hay otra limpieza en ejecución.");}
                        catch(AbandonedMutexException){}
                        try{return Cleanup.Run(locations,msg=>((IProgress<string>)progress).Report(msg));}
                        finally{gate.ReleaseMutex();}
                    }
                });
                v.LastClean=result;
                try{
                    engine.Log.Save(new Entry{Stamp=DateTime.UtcNow.Ticks+"_"+Guid.NewGuid().ToString("N"),Id="temp",Status=result.Summary});
                }catch{result.Notices.Add("No se pudo guardar el resumen en el historial.");}
                v.Machine.Refresh();
                v.Scroll=1600;
            }finally{Busy("");}
        }catch(Exception e){Inform("No se completó la limpieza. "+e.Message);}
    }
    async void Review(Entry restore){
        var items=v.Cat.Where(x=>restore!=null?x.Id==restore.Id:v.Selected.Contains(x.Id)).ToList();
        if(items.Count==0)return;
        if(restore==null&&changing&&items.Any(i=>i.Type==Kind.Background||i.Type==Kind.Package)){
            Inform("Espera a que se complete la consulta de aplicaciones y vuelve a revisar.");return;
        }
        if(items.Any(i=>i.Admin)&&!v.Admin){Elevate();return;}
        v.Back=v.Page;v.Undo=restore!=null;
        var steps=new List<Step>();var notes=new List<string>();var alreadyDone=new List<string>();
        var enabling=new HashSet<string>(v.Enabling);
        var inventory=v.Installed;
        var progress=new Progress<string>(s=>{if(v.Busy!=""){v.Busy=s;Invalidate();}});
        Busy("Comprobando los valores actuales…");
        try{
            await Task.Run(()=>{
                int number=0;
                foreach(var item in items){
                    ((IProgress<string>)progress).Report("Revisando "+(++number)+" de "+items.Count+"  ·  "+item.Title);
                    if(item.Admin&&!v.Admin){notes.Add(item.Title+" · Revisa este cambio como administrador.");continue;}
                    try{
                        if(item.Type==Kind.Background&&restore==null&&(inventory==null||!inventory.Contains(item.Key)))
                            throw new Exception("La aplicación no está disponible. Actualiza el inventario.");
                        var step=engine.Prepare(item,restore,enabling.Contains(item.Id));
                        if(step==null){alreadyDone.Add(item.Id);notes.Add(item.Title+" · Ya está configurado o no está instalado.");}
                        else steps.Add(step);
                    }catch(Exception e){notes.Add(item.Title+" · "+e.Message);}
                }
            });
            if(restore==null)foreach(var id in alreadyDone)v.ClearOne(id);
            v.Plan=steps;v.Notes=notes;Go("Revisar cambios");
        }catch(Exception e){Inform(e.Message);}
        finally{Busy("");}
    }
    async void Apply(){
        if(v.Plan.Count==0||v.Page!="Revisar cambios")return;
        string msg=v.Undo?"¿Restaurar el ajuste anterior?":v.Plan.Count==1?"¿Aplicar el cambio revisado?":"¿Aplicar los "+v.Plan.Count+" cambios revisados?";
        if(v.Plan.Any(s=>s.X.Type==Kind.Package))msg+="\n\nSe desinstalarán "+string.Join(", ",v.Plan.Where(s=>s.X.Type==Kind.Package).Select(s=>s.X.Title))+". Pueden perderse datos locales. No se pueden restaurar desde aquí.";
        if(v.Plan.Any(s=>s.X.Admin))msg+="\n\nAfecta a todo el equipo. Puede requerir reinicio.";
        var warnings=v.Plan.Where(s=>s.X.Caution&&s.X.Enabled(s.After)==false).Select(s=>s.X.Title).ToList();
        if(warnings.Count>0)msg+="\n\nAdvertencia. Desactivar estas funciones puede afectar la experiencia de uso.\n"+string.Join(", ",warnings)+".";
        if(v.Plan.Any(a=>a.X.Type==Kind.Startup))msg+="\n\nLas entradas de arranque afectarán al próximo inicio de sesión. Verifica que reconoces los programas.";
        if(v.Plan.Any(a=>a.X.Section=="Permisos"&&a.After=="Allow"))msg+="\n\nSe permitirá el acceso a los recursos seleccionados en los permisos de la cuenta.";
        if(!Confirm(msg))return;
        var results=new List<string>();
        var applied=new List<string>();
        var plan=v.Plan.ToArray();
        var progress=new Progress<string>(s=>{if(v.Busy!=""){v.Busy=s;Invalidate();}});
        Busy("Aplicando cambios…");
        try{
            await Task.Run(()=>{
                using(var mutex=new Mutex(false,@"Local\Elsebasbro31Apply")){
                    try{if(!mutex.WaitOne(0))throw new Exception("Hay otra operación en curso.");}catch(AbandonedMutexException){}
                    try{
                        int number=0;
                        foreach(var step in plan){
                            ((IProgress<string>)progress).Report("Aplicando "+(++number)+" de "+plan.Length+"  ·  "+step.X.Title);
                            try{string answer=engine.Apply(step);applied.Add(step.X.Id);results.Add(step.X.Title+" · "+answer);}
                            catch(Exception e){results.Add(step.X.Title+" · Error. "+e.Message);}
                        }
                    }finally{mutex.ReleaseMutex();}
                }
            });
            if(!v.Undo){foreach(var id in applied)v.ClearOne(id);v.Mode="Personalizado";}
            v.Notes=results;RefreshLocal();Go("Resultados");
            if(plan.Any(s=>s.X.Type==Kind.Package))Inventory();
        }catch(Exception e){Inform(e.Message);}
        finally{Busy("");}
    }
}
}

