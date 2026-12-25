using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
[assembly: TargetFramework(".NETFramework,Version=v4.6",FrameworkDisplayName=".NET Framework 4.6")]

namespace Elsebasbro {
static class Win10 {
    public static string Edition{get{return Environment.Is64BitProcess?"Windows 10 x64":"Windows 10 x86";}}
    public static string ArchitectureError(bool os64,bool process64){
        if(os64==process64)return "";
        return os64?"Tu Windows es de 64 bits. Abre la edición x64 de Elsebasbro para leer las dos vistas del Registro.":
                    "Tu Windows es de 32 bits. Abre la edición x86 de Elsebasbro.";
    }
    public static int ClientBuild(string type,string number){
        int n;
        return string.Equals(type,"Client",StringComparison.OrdinalIgnoreCase)&&int.TryParse(number,out n)&&
            n>=10240&&n<=19045?n:0;
    }
    public static bool HasHighlights(int build,int revision){
        return build>=19045||(build>=19042&&revision>=1620);
    }
    // HKCU\Software se comparte. HKLM\Software tiene dos vistas en Windows x64.
    public static IEnumerable<bool> StartupViews(bool user,bool os64){
        yield return false;
        if(!user&&os64)yield return true;
    }
}
class AppInventory {
    public HashSet<string> Present=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Protected=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public static AppInventory Parse(string text){
        var list=new AppInventory();
        foreach(string row in text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            if(row.Length<=2||row[1]!='|'||(row[0]!='P'&&row[0]!='U'))continue;
            string family=row.Substring(2).Trim();
            if(family.Length==0)continue;
            list.Present.Add(family);
            if(row[0]=='P')list.Protected.Add(family);
        }
        return list;
    }
}
}
