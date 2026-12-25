using System;using System.IO;using System.Reflection;using System.Linq;using System.Drawing;
class Verify {
 public static void Main(string[] args){
  var dll=Assembly.LoadFrom(args[0]);
  var cpu=IntPtr.Size==4?"x86":"x64";
  if(!args[0].EndsWith("-"+cpu+".exe")||dll.EntryPoint.Name!="Main")throw new Exception("CPU");
  var win=dll.GetType("Elsebasbro.Win10");
  if((string)win.GetProperty("Edition").GetValue(null,null)!="Windows 10 "+cpu)throw new Exception("Sistema");
  var catalog=dll.GetType("Elsebasbro.Catalog");
  var data=Activator.CreateInstance(catalog,new object[]{19045,1234});
  if(((string[])catalog.GetMethod("Recommended").Invoke(data,null)).Length!=10)throw new Exception("Catálogo");
  var view=dll.GetType("Elsebasbro.View");
  using(var v=(IDisposable)Activator.CreateInstance(view))
  using(var image=new Bitmap(1140,780))
  using(var g=Graphics.FromImage(image)){
    view.GetField("Cat").SetValue(v,data);
    view.GetField("Build").SetValue(v,"19045");
    view.GetField("Page").SetValue(v,"Configuración");
    view.GetMethod("Draw").Invoke(v,new object[]{g,1140,780});
    image.Save("PruebaEXE-"+cpu+".png",System.Drawing.Imaging.ImageFormat.Png);
  }
  Console.WriteLine("OK Lectura del ejecutable final "+cpu+", detección de edición, catálogo y dibujo de Configuración");
 }
}
