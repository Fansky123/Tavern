using System.IO;
using System.Windows;
using System.Text.Json;

namespace Tavern;
class Program {
 [STAThread]
 static int Main(string[] args){
  if(args.Length>=3&&args[0]=="--audit"){
   var result=new List<object>();
   foreach(var file in args.Skip(2)){
    var tail=new Tail(file);while(tail.Poll()){}
    tail.Data.Commit();
    foreach(var g in tail.Data.Games){
     result.Add(new{file=Path.GetFileName(file),g.Hero,g.Truncated,count=g.Frames.Count,buys=g.Buys.Count,matched=g.Buys.Count(b=>b.Matched),last=g.Frames.LastOrDefault()});
    }
   }
   File.WriteAllText(args[1],JsonSerializer.Serialize(result));return 0;
  }
  var app=new Application();
  return app.Run(new MainWindow(args.Length==2&&args[0]=="--preview"?args[1]:null));
 }
}
