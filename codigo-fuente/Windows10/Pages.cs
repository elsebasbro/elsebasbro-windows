using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;

namespace Elsebasbro {
partial class View {
    void HelpIcon(Item item,int x,int y){
        string k="info:"+item.Id;
        bool hot=k==Hover||k==Pinned||k==FocusKey;
        if(hot)Box(x,y,32,32,Cream,16);
        Glyph("info",x+6,y+6,20,hot?Bg:Gray);
        Add(k,"Información de "+item.Title,x,y,32,32);
    }
    public Rectangle HelpBounds;
    void HelpPanel(){
        string k=Pinned!=""?Pinned:Hover.StartsWith("info:")?Hover:FocusKey;
        if(!k.StartsWith("info:"))return;
        var hit=Hits.Find(btn=>btn.Key==k);
        Item item=Cat.FindId(k.Substring(5));
        if(hit==null||item==null)return;
        bool service=item.Type==Kind.Service;
        string sub=service?"Servicio  /  "+item.Name+"  /  "+(Current.ContainsKey(item.Id)?item.Format(Current[item.Id]):"Sin lectura"):item.Type==Kind.Package?item.Name:item.Section;
        string tail=service?"Cambia el inicio para todo el equipo. Puedes revertirlo en Historial.":item.Type==Kind.Package?"Quitar la app puede borrar datos locales. Esta acción no se puede deshacer desde el panel.":item.Type==Kind.Temp?"El borrado de temporales es permanente.":"El valor anterior se guardará en Historial.";
        if(item.Type==Kind.Startup)tail=item.Boot.Locked?"Esta entrada está protegida.":"Cambia el próximo inicio de sesión. No cierra la aplicación abierta.";
        if(item.Caution)tail="Advertencia. Revisa el efecto de desactivarlo antes de continuar.";
        int w=Math.Min(404,hit.Box.Left-X-15);
        var bodyLines=Wrap(Details.Describe(item),w-38,14);
        var footLines=Wrap(tail,w-38,13);
        var titleLines=Wrap(item.Title,w-38,16,true).Take(2).ToArray();
        int h=78+titleLines.Length*23+bodyLines.Length*21+footLines.Length*19;
        int x=hit.Box.Left-w-12;
        int y=Math.Max(96,Math.Min(bottom-h-11,hit.Box.Top+16-h/2));
        HelpBounds=new Rectangle(x,y,w,h);
        for(int i=6;i>0;--i)Box(x-i,y+4-i,w+2*i,h+2*i,Color.FromArgb(15,0,0,0),14+i);
        Box(x,y,w,h,C(0x383633),13,true);
        using(var outline=Shape(new RectangleF(x+.5f,y+.5f,w-1,h-1),13))
        using(var pen=new Pen(C(0x76695C)))g.DrawPath(pen,outline);
        int z=y+14;
        foreach(var s in titleLines){Txt(s,x+18,z,w-36,23,16,Cream,true);z+=23;}
        Txt(sub,x+18,z,w-36,23,12,Warm);z+=32;
        foreach(var s in bodyLines){Txt(s,x+18,z,w-36,21,14,Ink);z+=21;}
        Box(x+18,z+9,w-36,1,C(0x57534F),0);z+=18;
        foreach(var s in footLines){Txt(s,x+18,z,w-36,19,13,Cream);z+=19;}
    }
    bool Match(Item x){return Details.Match(x,Search);}
    void LogoRow(){
        Box(X,Y,B,68,Tile,10,true);
        Logo("onedrive",X+18,Y+17,34);
        Txt("OneDrive",X+68,Y+8,B-278,27,15,Ink,true);
        Txt("Comprueba que tus archivos estén sincronizados.",X+68,Y+33,B-278,25,13,Gray);
        Button("settings:appsfeatures","Abrir Windows",X+B-187,Y+14,170,40);
        Y+=75;
    }
    void HistoryPage(){
        Note("Puedes deshacer ajustes individuales. Las desinstalaciones y los borrados son permanentes.");
        var seen=new HashSet<string>();
        int n=0;
        foreach(var e in History){
            var i=Cat.FindId(e.Id);if(i==null)continue;
            bool can=e.Active&&i.Reversible&&seen.Add(e.Id);
            if(!Details.Contains(i.Title+" "+e.Status+" "+e.Date,Search))continue;
            n++;
            Line(i.Title,e.Date+"   ·   "+e.Status+(e.Active?"   ·   "+i.Format(e.Before)+" → "+i.Format(e.After):""),can?"restore:"+e.Stamp:"","Deshacer");
        }
        if(n==0)Line(Search==""?"Aún no hay cambios":"No hay coincidencias",Search==""?"Los ajustes guardados aparecerán aquí.":"Busca otro nombre o borra el filtro.","","","Historial");
    }
    void Body(){
        if(Page=="Inicio"){Home();return;}
        if(BatchPage){Listing();return;}
        if(Page=="Historial"){HistoryPage();return;}
        if(Page=="Configuración"){
            Heading("Elsebasbro 4.2   /   "+Win10.Edition);
            Note("Compilación "+Build+"   ·   "+(Admin?"Administrador":"Usuario actual"));
            Line("Compatibilidad del equipo","Consulta las funciones disponibles sin aplicar cambios.","checkpc","Comprobar","Servicios");
            Line("Acceso de administrador","Servicios, arranque del equipo y Temp de Windows.",Admin?"":"admin","Elevar permisos","Privacidad");
            Line("Aplicaciones","Actualiza la lista de paquetes de tu cuenta.","inventory","Actualizar","Aplicaciones");
            Line("Aplicaciones en segundo plano","Revisa el permiso general en Privacidad.","settings:privacy-backgroundapps","Abrir Windows","Privacidad");
            Line("Copia selectiva","Se guarda el valor anterior de cada ajuste que cambie.","open:Historial","Ver historial","Historial");
            Note(@"Historial local en HKCU\Software\Elsebasbro\3.1\Historial");
            Note("Usa Tab y Entrar para navegar. Pulsa Esc para cerrar una ficha de ayuda o salir de la revisión.");
            return;
        }
        if(Page=="Limpieza"){CleanupPage();return;}
        if(Page=="Revisar cambios"||Page=="Resultados"){
            if(Page=="Revisar cambios"){
                if(Notes.Count>0&&Plan.Count!=0)Note(Notes.Count+(Notes.Count==1?" elemento sin cambios.":" elementos sin cambios.")+" Consulta los motivos al final de la lista.",true);
                if(Plan.Count==0)Note("No hay cambios para aplicar. Revisa los motivos a continuación.");
                if(Plan.Count>0){
                    string summary=Plan.Any(p=>!p.X.Reversible)?
                    "Se guarda el valor anterior de los ajustes reversibles. Las aplicaciones desinstaladas no se recuperan aquí.":
                    "Se guardará el valor anterior de cada ajuste. Podrás recuperarlo desde el historial.";
                    Line(Undo?"Restaurar el ajuste anterior":Mode=="Optimización"?"Optimización recomendada":"Cambios personalizados",
                    Undo?"Se comprobará de nuevo el valor antes de restaurarlo.":summary,"","","Privacidad");
                }
                foreach(var s in Plan){
                    Line(s.X.Title+"   ·   "+s.Action,s.Detail,"","","",s.X.Reversible?Gray:Warn);
                    if(!Undo&&(s.X.Type==Kind.Package||s.X.Admin||s.X.Type==Kind.Background||s.X.Caution&&s.X.Enabled(s.After)==false))Note(s.X.Hint,true);
                }
                if(Notes.Count>0&&Plan.Count>0)Heading("Sin cambios");
            }
            foreach(var n in Notes)Note(n,n.Contains("Error")||n.Contains("No se"));
            if(Page=="Resultados"){
                Note("Algunos ajustes requieren cerrar sesión o reiniciar para que surtan efecto.");
                Button("open:Historial","Ver historial",X,Y+9,170,40);Y+=64;
            }
            return;
        }
    }
}
}
