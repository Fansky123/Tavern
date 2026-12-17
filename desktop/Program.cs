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
  if(args.Length==2&&args[0]=="--preview")return app.Run(new MainWindow(args[1]));
  // Launching the shortcut again should restore the tray window, never start a second coach.
  using var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\TavernCompanion.Show",out bool first);
  if(!first){wake.Set();return 0;}
  var window=new MainWindow();
  var listener=ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>{
   if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(window.ShowMain);
  },null,Timeout.Infinite,false);
  try{return app.Run(window);}
  finally{listener.Unregister(null);}
 }
}
