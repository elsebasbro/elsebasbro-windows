using System;
using System.Collections.Generic;
using System.Linq;

namespace Elsebasbro {
partial class View {
    public HashSet<string> Marked=new HashSet<string>();
    public HashSet<string> Enabling=new HashSet<string>();
    public string Feedback="";
    public TempLocation UserTemp,WindowsTemp;
    public bool IncludeWindows=true,IncludeUser=true;
    public CleanResult LastClean;
    public List<TempLocation> Chosen(){
        return Cleanup.Unique(new[]{IncludeUser?UserTemp:null,IncludeWindows?WindowsTemp:null});
    }
    public bool BatchPage {get{return Page=="Aplicaciones"||Page=="Servicios"||Page=="Arranque"||Page=="Privacidad"||Page=="Efectos";}}
    public bool InPage(Item item){
        switch(Page){
            case "Aplicaciones":return item.Type==Kind.Package;
            case "Servicios":return item.Type==Kind.Service;
            case "Arranque":return item.Type==Kind.Startup;
            case "Privacidad":return item.Section=="Anuncios"||item.Section=="Privacidad"||item.Section=="Permisos";
            case "Efectos":return item.Section=="Efectos"||item.Section=="Adicionales";
        }
        return false;
    }
    public bool Available(Item x){
        if(x.Type==Kind.Package)return Installed!=null&&Installed.Contains(x.Key);
        if(x.Type==Kind.Startup&&(x.Boot==null||x.Boot.Locked))return false;
        return Current.ContainsKey(x.Id)&&x.Valid(Current[x.Id]);
    }
    public List<Item> Scope(string category=""){
        return Cat.Where(i=>InPage(i)&&(category==""||i.Section==category)&&Match(i)&&Available(i)).ToList();
    }
    public void UpdateStartup(){
        Machine.RefreshStartup();
        foreach(var a in Cat.Where(i=>i.Type==Kind.Startup).ToList()){
            Current.Remove(a.Id);Cat.Remove(a);
        }
        foreach(var row in Machine.Startup){
            try{
                Item it=row.ToItem();
                if(Cat.FindId(it.Id)==null)Cat.Add(it);
            }catch{Machine.Partial=true;}
        }
        var gone=Selected.Where(id=>id.StartsWith("start_")&&Cat.FindId(id)==null).ToList();
        if(gone.Count>0)Feedback=gone.Count+" entradas cambiaron o desaparecieron. Se retiraron de la selección.";
        foreach(var id in gone)ClearOne(id);
        Marked.RemoveWhere(id=>Cat.FindId(id)==null);
    }
    public string Pending(Item row){
        if(row.Type==Kind.Package&&Selected.Contains("bg_"+row.Id))return "bg_"+row.Id;
        if(row.Id=="recall"&&Selected.Contains("removeRecall"))return "removeRecall";
        return Selected.Contains(row.Id)?row.Id:"";
    }
    public string Label(Item row){
        string id=Pending(row);
        if(id=="")return "Elegir";
        if(id=="removeRecall"||row.Type==Kind.Package&&id==row.Id)return "Desinstalar";
        return Enabling.Contains(id)?"Activar":"Desactivar";
    }
    public void ClearOne(string id){Selected.Remove(id);Enabling.Remove(id);}
    public void ResetAll(){
        Selected.Clear();Enabling.Clear();Marked.Clear();Feedback="";Mode="Personalizado";
    }
    public void MarkGroup(string category){
        var list=Scope(category);
        bool all=list.All(x=>Marked.Contains(x.Id));
        foreach(var row in list){
            if(all)Marked.Remove(row.Id);else Marked.Add(row.Id);
        }
        Feedback="";
    }
    public void Mark(string id){
        var row=Cat.FindId(id);
        if(row==null||!Available(row))return;
        if(!Marked.Add(id))Marked.Remove(id);
        Feedback="";
    }
    public void Assign(IEnumerable<Item> rows,string verb){
        int changed=0,same=0,missing=0;
        Mode="Personalizado";
        foreach(var row in rows.ToList()){
            if(row==null)continue;
            Marked.Remove(row.Id);
            string old=Pending(row);
            if(verb=="keep"){
                if(old!=""){ClearOne(old);changed++;}
                continue;
            }
            if(row.Id=="recall"){
                if(old!="")ClearOne(old);
                if(verb=="off"||verb=="remove"){Selected.Add(verb=="remove"?"removeRecall":"recall");changed++;}
                continue;
            }
            if(!Available(row)){missing++;continue;}
            bool enable=verb=="on";
            var target=row;
            if(row.Type==Kind.Package&&verb!="remove")target=Cat.FindId("bg_"+row.Id);
            if(old!="")ClearOne(old);
            if(target==null||!Available(target)){missing++;continue;}
            if(verb=="remove"&&target.Type!=Kind.Package){missing++;continue;}
            if(target.Binary&&target.Enabled(Current[target.Id])==enable){same++;continue;}
            Selected.Add(target.Id);
            if(enable)Enabling.Add(target.Id);
            changed++;
        }
        Feedback=(verb=="keep"?"Acciones retiradas · ":"Cambios preparados · ")+changed;
        if(same>0)Feedback+="     Ya configurados · "+same;
        if(missing>0)Feedback+="     Sin soporte · "+missing;
    }
    public void Bulk(string verb){Assign(Scope().Where(i=>Marked.Contains(i.Id)),verb);}
    public string[] PassSelection(){
        return Selected.Where(id=>id!="temp"&&Cat.FindId(id)!=null).Select(id=>(Enabling.Contains(id)?"+":"-")+id).ToArray();
    }
    public void LoadSelection(IEnumerable<string> tokens){
        foreach(string token in tokens){
            if(token.Length<2)continue;
            string id=token.Substring(1);
            Item x=Cat.FindId(id);
            if(x==null||id=="temp"||x.Type==Kind.Startup&&x.Boot.Locked)continue;
            if(token[0]!='-'&&(token[0]!='+'||!x.Binary))continue;
            if(id=="removeRecall")ClearOne("recall");
            if(id=="recall")ClearOne("removeRecall");
            if(x.Type==Kind.Background)ClearOne(id.Substring(3));
            if(x.Type==Kind.Package)ClearOne("bg_"+id);
            ClearOne(id);Selected.Add(id);
            if(token[0]=='+')Enabling.Add(id);
        }
    }
}
}
