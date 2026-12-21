using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Tavern;

record Pick(int Index,string Label,string Why,int? Cost,int Score);
record Route(string Name,string Race,string Goal,int Count);
record Advice(string Title,string Reason,string Economy,string Position,string Risk,string Answer,
              Pick[] Picks,Pick[] Choices,Route[] Routes,string[] Notes);

class Preferences {
 public const string LocalPlatform="http://127.0.0.1:17790";
 public const string ProductionPlatform="https://tavern.fanapi.cc";
 public string Platform {get;set;}=Environment.GetEnvironmentVariable("TAVERN_PLATFORM")??ProductionPlatform;
 public bool ExplicitPlatform {get;set;}
 public string Session {get;set;}="";
 public string Root {get;set;}=Environment.GetEnvironmentVariable("TAVERN_LOGS")??@"D:\Hearthstone\Logs";
 public string Endpoint {get;set;}=Environment.GetEnvironmentVariable("MIDCODE_BASE_URL")??"https://midcode.cc/v1";
 public string Model {get;set;}=Environment.GetEnvironmentVariable("MIDCODE_MODEL")??"";
 public string ProtectedKey {get;set;}="";
 public double Opacity {get;set;}=.96;
 public double? Left {get;set;}
 public double? Top {get;set;}
 public bool Compact {get;set;}
 public bool AutoOverlay {get;set;}
 public bool MinimizeToTray {get;set;}=true;
 public bool CloseToTray {get;set;}
 public string MemberAutoFor {get;set;}="";
 public string DecisionAutoFor {get;set;}="";
 public string LastMemberChoice {get;set;}="";
 public string LastMemberTurn {get;set;}="";
 public static string Fingerprint(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 public string AccountKey(long id)=>Fingerprint(Platform.TrimEnd('/')+"|"+id);
 public bool Archive {get;set;}=true;
 public bool Remember {get;set;}=true;
 public bool ShareHabits {get;set;}
 public DateTime ForgetBefore {get;set;}
 public bool Speak {get;set;}
 [System.Text.Json.Serialization.JsonIgnore] public string SessionKey {get;set;}="";
 [System.Text.Json.Serialization.JsonIgnore] public bool AutoAI {get;set;}
 public static string DirectoryPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TavernCompanion");
 static string FileName=>Path.Combine(DirectoryPath,"preferences.json");
 public static Preferences Load(){
  Preferences p;
  try{p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FileName))??new();}catch{p=new();}
  p.Opacity=Math.Clamp(p.Opacity,.5,1);
  if(!p.ExplicitPlatform&&p.Platform==LocalPlatform&&string.IsNullOrEmpty(p.Session)){
   p.Platform=Environment.GetEnvironmentVariable("TAVERN_PLATFORM")??ProductionPlatform;
  }
  if(!string.IsNullOrEmpty(p.ProtectedKey)){
   try{p.SessionKey=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(p.ProtectedKey),Encoding.UTF8.GetBytes(p.Endpoint),DataProtectionScope.CurrentUser));}
   catch{p.ProtectedKey="";}
  }
  if(string.IsNullOrEmpty(p.SessionKey)&&p.Endpoint.TrimEnd('/')==(Environment.GetEnvironmentVariable("MIDCODE_BASE_URL")??"https://midcode.cc/v1").TrimEnd('/'))
    p.SessionKey=Environment.GetEnvironmentVariable("MIDCODE_API_KEY")??"";
  return p;
 }
 public void Configure(string endpoint,string model,string key,bool save){
  var encrypted=save&&key!=""?Convert.ToBase64String(ProtectedData.Protect(
     Encoding.UTF8.GetBytes(key),Encoding.UTF8.GetBytes(endpoint),DataProtectionScope.CurrentUser)):"";
  Endpoint=endpoint;Model=model;ProtectedKey=encrypted;SessionKey=key;
 }
 public bool Save(){
  try{
   Directory.CreateDirectory(DirectoryPath);
   string tmp=FileName+"."+Environment.ProcessId;
   File.WriteAllText(tmp,JsonSerializer.Serialize(this));
   File.Move(tmp,FileName,true);return true;
  }catch{return false;}
 }
}
sealed class Coach:IDisposable {
 readonly HttpClient http=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(45)};
 Process? server;
 bool disposed;
 public bool AI{get;private set;}
 public bool Ready{get;private set;}
 public async Task Start(Preferences settings){
  var start=new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"coach.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true};
  start.Environment["MIDCODE_API_KEY"]=settings.SessionKey;
  start.Environment["MIDCODE_MODEL"]=settings.Model;
  start.Environment["MIDCODE_BASE_URL"]=settings.Endpoint;
  server=Process.Start(start)??throw new IOException();
  var hello=await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(10));
  if(disposed)return;
  string[] s=(hello??"").Split(' ');
  if(s.Length!=3||!s[0].StartsWith("127.0.0.1:")||!int.TryParse(s[0][10..],out _))throw new IOException();
  http.BaseAddress=new Uri("http://"+s[0]);http.DefaultRequestHeaders.Authorization=new("Bearer",s[1]);
  AI=bool.Parse(s[2]);Ready=true;
 }
 public static object Payload(Frame f,string hero,Fight? opponent,string question,string[]? options){
  object CardInfo(Piece p){
   var c=Catalog.Find(p.Code);
   return new{c.Name,Text=c.Type=="HERO"&&c.Power!=""?c.Power:c.Text,c.Type,c.Golden,c.Tier,Race=c.Races,Attack=p.Attack??c.Attack??0,Health=p.Health??c.Health??0,
      Cost=c.Minion?c.Cost:p.Cost??c.Cost,p.Shield,p.Taunt};
  }
  return new{f.Round,f.Gold,f.Tier,f.LevelCost,f.RollCost,f.Life,f.Armor,f.Alternate,Hero=hero==""?"":Catalog.Name(hero)+" "+Catalog.Find(hero).Power,
    Shop=f.Shop.Select(CardInfo),Board=f.Board.Select(CardInfo),Hand=f.Hand.Select(CardInfo),
    Opponent=f.Next==null?"":Catalog.Name(f.Next.Code),LastMet=opponent?.Round??0,Enemy=opponent?.Observed.Select(CardInfo)??[],
    Options=(options??[]).Select((id,i)=>CardInfo(new(i+1,"",id))),Question=question};
 }
 public async Task<Advice> Analyze(object data,CancellationToken token){
  using var r=await http.PostAsJsonAsync("v1/plan",data,token);
  r.EnsureSuccessStatusCode();
  return await r.Content.ReadFromJsonAsync<Advice>(cancellationToken:token)??throw new IOException();
 }
 public async Task<string> Ask(object data,CancellationToken token){
  using var r=await http.PostAsJsonAsync("v1/review",data,token);
  var text=await r.Content.ReadAsStringAsync(token);
  return r.IsSuccessStatusCode?text:"请求未完成，"+text;
 }
 public void Dispose(){
  if(disposed)return;disposed=true;Ready=AI=false;
  http.Dispose();try{server?.StandardInput.Close();}catch(InvalidOperationException){}
  server?.Dispose();
 }
}
