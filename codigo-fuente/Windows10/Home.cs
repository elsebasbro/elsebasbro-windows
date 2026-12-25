using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
namespace Elsebasbro {
partial class View {
    void Hero(int h){
        var state=g.Save();
        using(var clip=Shape(new RectangleF(X+.5f,Y+.5f,B-1,h-1),18)){
            g.SetClip(clip,CombineMode.Intersect);
            using(var bg=new LinearGradientBrush(new Rectangle(X,Y,B,h),C(0x2D2B2A),C(0x252424),4f))g.FillRectangle(bg,X,Y,B,h);
            // La ilustración se traza con curvas, sin recursos externos ni animación.
            int left=X+Math.Max(306,(int)(B*.37f)),len=X+B-left;
            for(int i=0;i<40;i++){
                float t=i/39f;
                float phase=(float)Math.Cos(t*Math.PI);
                var path=new GraphicsPath();
                path.AddBezier(left,Y+h*(.53f+.53f*t),left+len*.29f,Y+h*(.48f+.63f*t),
                    left+len*.35f,Y+h*(.85f-.46f*t),left+len*.57f,Y+h*(.45f+.14f*phase));
                path.AddBezier(left+len*.57f,Y+h*(.45f+.14f*phase),
                    left+len*.79f,Y+h*(.05f+.28f*phase+.46f*t),left+len*.83f,Y+h*(.73f+.38f*t),left+len*1.12f,Y+h*(.42f-.42f*t));
                using(path)
                using(var brush=new LinearGradientBrush(new Rectangle(left,Y,len+2,h),Color.Transparent,Cream,0f)){
                    int a=(int)(225-118*t);
                    brush.InterpolationColors=new ColorBlend{Positions=new[]{0f,.19f,.43f,.66f,1f},
                        Colors=new[]{Color.FromArgb(0,Warm),Color.FromArgb(0,Warm),Color.FromArgb(a/2,Warm),Color.FromArgb(a,Cream),Color.FromArgb(85,Warm)}};
                    using(var p=new Pen(brush,1.1f))g.DrawPath(p,path);
                }
            }
            g.Restore(state);
            using(var pen=new Pen(C(0x47413C)))g.DrawPath(pen,clip);
        }
        int ax=X+(B>735?31:22),mid=Y+h/2,sz=B>735?32:27;
        Txt("Optimiza tu equipo",ax,mid-75,B-55,49,sz,Cream,true);
        Txt("Revisa "+Cat.Recommended().Length+" ajustes recomendados o elige los tuyos.",ax,mid-24,B-42,28,B>735?15:14,Ink);
        int bw=B>735?174:162;
        Button("optimize","Optimización",ax,mid+26,bw,47,true,true,"rayo");
        Button("custom","Personalizado",ax+bw+12,mid+26,bw+4,47,false,true,"Servicios");
        Y+=h;
    }
    void Meter(string title,string glyph,Usage usage,int x,int w,int h){
        Box(x,Y,w,h,Tile,13,true);
        Glyph(glyph,x+20,Y+19,21,Cream);
        Txt(title,x+51,Y+13,w-130,31,15,Ink,true);
        Txt(usage.Valid?usage.Percent+" %":"—",x+w-82,Y+10,78,34,18,Cream,true,true);
        Txt(usage.Text,x+19,Y+h-66,w-40,29,14,Gray);
        Box(x+20,Y+h-28,w-40,6,C(0x444342),3);
        if(usage.Valid&&usage.Percent>0)Box(x+20,Y+h-28,Math.Max(6,(w-40)*usage.Percent/100),6,Cream,3);
    }
    static string ShortName(Item item){
        switch(item.Id){
            case "feedback":return "Opiniones";
            case "todo":return "To Do";
            case "sol":return "Solitaire";
            case "speech":return "Voz de Xbox";
            case "tcui":return "Xbox TCUI";
            case "companion":return "Consola Xbox";
            default:return item.Title;
        }
    }
    void Home(){
        int span=Math.Min(180,Math.Max(0,H-640));
        Hero(188+span/4);
        Y+=17+span/20;
        Txt("Recursos del sistema",X,Y,B,40,18,Cream,true);
        if(B>728&&Machine.Cpu!=""){
            using(var f=FontAt(13,false)){
                int tw=Math.Min(B-235,(int)Math.Ceiling(g.MeasureString(Machine.Cpu,f).Width)+4);
                Txt(Machine.Cpu,X+B-tw,Y,tw,40,13,Gray);
            }
        }
        Y+=49;
        int w=(B-15)/2,ht=113+span/10;
        Meter("Memoria RAM","ram",Machine.Ram,X,w,ht);
        Meter("Disco "+Machine.Drive,"disk",Machine.Disk,X+w+15,B-w-15,ht);
        Y+=ht+17+span/20;
        Txt("Aplicaciones",X,Y,B-160,40,18,Cream,true);
        Txt("Ver todas",X+B-100,Y,77,40,14,Hover=="open:Aplicaciones"?Warm:Cream,true);
        Glyph("go",X+B-20,Y+11,18,Cream);
        Add("open:Aplicaciones","Ver todas las aplicaciones",X+B-111,Y,111,40);
        Y+=49;
        int count=B<735?5:B<950?6:7, gap=10;
        string[] order={"xbox","clip","sol","copilot","weather","todo","news","feedback","maps","skype","tips","companion","speech","tcui"};
        var group=order.Select(id=>Cat.FindId(id)).Where(i=>i!=null).OrderByDescending(i=>Installed!=null&&Installed.Contains(i.Key)).Take(count).ToList();
        int card=93+span/10;
        for(int j=0;j<group.Count;j++){
            int x=X+(B+gap)*j/count,wd=X+(B+gap)*(j+1)/count-gap-x;
            var item=group[j];string key="locate:"+item.Id;
            Box(x,Y,wd,card,Hover==key?Over:Tile,12,true);
            int sz=card>97?37:33;
            Logo(item.Id,x+(wd-sz)/2,Y+(card-sz-25)/2,sz);
            Txt(ShortName(item),x+2,Y+card-37,wd-4,27,13,Ink,false,true);
            Add(key,item.Title,x,Y,wd,card);
        }
        Y+=card+12;
        if(Selected.Count==0){
            Glyph("Privacidad",X,Y+9,17,Gray);
            Txt("Los cambios se aplican solo cuando los confirmas.",X+25,Y,B-29,36,13,Gray);
            Y+=36;
        }
    }
}
}
