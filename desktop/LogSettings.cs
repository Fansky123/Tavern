using System.Text;
using System.IO;
using System.Security.Cryptography;

namespace Tavern;

static class LogSettings {
 public const int RecommendedMB=512,RecommendedKB=RecommendedMB*1024,ReserveKB=128*1024;
 public static string RecommendedLabel=>$"{RecommendedMB} MB";
 public readonly record struct Limit(int? KB,bool Restore){
  public bool Recommended=>KB==RecommendedKB;
  public bool Small=>KB==null||KB is >0 and <ReserveKB;
  public string Label=>KB switch{
   null=>"游戏默认（约 10 MB）",
   -1=>"不限大小",
   int n when n%1024==0=>$"{n/1024} MB",
   int n=>$"{n} KB"
  };
  public string Warning(long bytes,bool ended){
   if(Small)return $"日志上限较小，建议在设置中改为 {RecommendedLabel}。";
   if(KB is not >0)return "";
   long capacity=KB.Value*1024L;
   long remaining=capacity-bytes;
   if(remaining>Math.Min(ReserveKB*1024L,capacity/2))return "";
   var left=remaining<1024*1024?"不足 1 MB":$"约 {remaining/(1024*1024)} MB";
   return $"日志剩余{left}，"+(ended?"建议下一局前重启炉石。":"建议本局结束后重启炉石。");
  }
 }
 public static string? GameDir(string root){
  try{
   var dir=new DirectoryInfo(root);
   if(dir.Name.StartsWith("Hearthstone_",StringComparison.OrdinalIgnoreCase))dir=dir.Parent;
   if(dir?.Name.Equals("Logs",StringComparison.OrdinalIgnoreCase)!=true||dir.Parent==null)return null;
   var install=dir.Parent.FullName;
   return File.Exists(Path.Combine(install,"Hearthstone.exe"))?install:null;
  }catch{return null;}
 }
 public static readonly int[] Sizes=[128,256,512,1024];
 public static string PowerFolder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Blizzard","Hearthstone");
 public static bool HasPower(string? folder=null){
  try{
   var text=File.ReadAllText(Path.Combine(folder??PowerFolder,"log.config"));
   var section=false;var values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   foreach(var l in text.Split('\n')){
    var row=l.Trim();if(row.StartsWith('[')){section=row.Equals("[Power]",StringComparison.OrdinalIgnoreCase);continue;}
    if(!section)continue;
    var pair=row.Split('=',2);if(pair.Length==2)values[pair[0].Trim()]=pair[1].Trim().ToLowerInvariant();
   }
   return values.GetValueOrDefault("fileprinting")=="true"&&values.GetValueOrDefault("loglevel")=="1"&&values.GetValueOrDefault("verbose")=="true";
  }catch{return false;}
 }
 static string Patch(string text,out int? current,int target){
  current=null;
  var newline=text.Contains("\r\n")?"\r\n":"\n";
  var rows=text.Replace("\r\n","\n").Split('\n').ToList();
  bool active=false;int section=-1,setting=-1;
  for(int i=0;i<rows.Count;i++){
   var line=rows[i].Trim();
   if(line.StartsWith('[')){
    active=line.Equals("[Log]",StringComparison.OrdinalIgnoreCase);
    if(active){
     if(section!=-1)throw new InvalidDataException("检测到重复的 Log 配置段，请手动检查。");
     section=i;
    }
   }else if(active&&line.Contains('=')&&line.Split('=',2)[0].Trim().Equals("FileSizeLimit.Int",StringComparison.OrdinalIgnoreCase)){
    if(setting!=-1)throw new InvalidDataException("检测到重复的日志上限，请手动检查。");
    if(!int.TryParse(line.Split('=',2)[1].Trim(),System.Globalization.CultureInfo.InvariantCulture,out int kb)||kb< -1)
     throw new InvalidDataException("无法识别现有日志上限，已保留原配置。");
    setting=i;current=kb;
   }
  }
  string limit="FileSizeLimit.Int="+target.ToString(System.Globalization.CultureInfo.InvariantCulture);
  if(current==target)return text;
  if(setting!=-1)rows[setting]=limit;
  else if(section!=-1)rows.Insert(section+1,limit);
  else{
   if(rows.Count>0&&rows[^1]=="")rows.RemoveAt(rows.Count-1);
   rows.Add("[Log]");rows.Add(limit);rows.Add("");
  }
  return string.Join(newline,rows);
 }
 static byte[] Existing(string path){
  if(!File.Exists(path))return [];
  var file=new FileInfo(path);
  if(file.Length>1024*1024||(file.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("配置过大或目录为链接，保留原文件。");
  return File.ReadAllBytes(path);
 }
 static byte[] Build(byte[] original,out int? current,int target=RecommendedKB){
  var utf=new UTF8Encoding(false,true);
  var s=utf.GetString(original);
  if(s.Contains('\0'))throw new InvalidDataException("无法确认配置文件编码。");
  bool bom=s.StartsWith('\uFEFF');
  return utf.GetBytes((bom?"\uFEFF":"")+Patch(bom?s[1..]:s,out current,target));
 }
 public static Limit State(string install){
  string path=Path.Combine(install,"client.config");
  Build(Existing(path),out int? current);
  return new(current,File.Exists(path+".tavern.sha256"));
 }
 public static Limit? Read(string root){
  try{
   if(GameDir(root) is string dir)return State(dir);
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException){}
  return null;
 }
 public static void Toggle(string install,bool restore,int sizeMB=RecommendedMB){
  if(!Sizes.Contains(sizeMB))throw new ArgumentOutOfRangeException(nameof(sizeMB));
  Apply(Path.Combine(install,"client.config"),restore,bytes=>Build(bytes,out _,sizeMB*1024));
 }
 public static void SetPower(string folder,bool restore){
  Directory.CreateDirectory(folder);
  Apply(Path.Combine(folder,"log.config"),restore,bytes=>{
   var utf=new UTF8Encoding(false,true);
   string text=utf.GetString(bytes);
   if(text.Contains('\0'))throw new InvalidDataException("无法确认日志配置编码。");
   bool bom=text.StartsWith('\uFEFF');if(bom)text=text[1..];
   var nl=text.Contains("\r\n")?"\r\n":"\n";
   var rows=text.Replace("\r\n","\n").Split('\n').ToList();
   var needed=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"FilePrinting","true"},{"LogLevel","1"},{"Verbose","true"}};
   int section=-1;bool active=false;
   for(int i=0;i<rows.Count;i++){
    var line=rows[i].Trim();
    if(line.StartsWith('[')){
     active=line.Equals("[Power]",StringComparison.OrdinalIgnoreCase);
     if(!active)continue;
     if(section!=-1)throw new InvalidDataException("检测到重复的 Power 配置段，未作修改。");
     section=i;
    }else if(active&&line.Contains('=')){
     string key=line.Split('=',2)[0].Trim();
     if(needed.Remove(key,out string? val))rows[i]=key+"="+val;
     else if(new[]{"FilePrinting","LogLevel","Verbose"}.Contains(key,StringComparer.OrdinalIgnoreCase))
      throw new InvalidDataException("Power 日志存在重复配置项，未作修改。");
    }
   }
   if(section<0){
    if(rows[^1]=="")rows.RemoveAt(rows.Count-1);
    section=rows.Count;rows.Add("[Power]");rows.Add("");
   }
   rows.InsertRange(section+1,needed.Select(k=>k.Key+"="+k.Value));
   return utf.GetBytes((bom?"\uFEFF":"")+string.Join(nl,rows));
  });
 }
 static void Apply(string path,bool restore,Func<byte[],byte[]> build){
  string backup=path+".tavern.bak",stamp=path+".tavern.sha256";
  var before=Existing(path);
  bool existed=File.Exists(path);
  var after=restore?before:build(before);
  static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data));
  static void Create(string file,byte[] data){
   using var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
   f.Write(data);f.Flush(true);
  }
  string temp=path+".tavern-"+Guid.NewGuid().ToString("N");
  if(restore||File.Exists(stamp)){
   var proof=Existing(stamp);
   var parts=Encoding.ASCII.GetString(proof).Split('|');
   if(!existed||parts.Length is not (3 or 4)||parts[2] is not ("new" or "old")||
      (parts[0]!=Hash(before)&&(parts.Length!=4||parts[3]!=Hash(before))))
    throw new IOException("配置在设置后发生了变化，已保留原文件。");
   var saved=Existing(backup);
   if(!File.Exists(backup)||Hash(saved)!=parts[1])throw new IOException("备份校验失败，已保留原文件。");
   // Preserve the very first backup when upgrading a Tavern-managed unlimited log.
   // A temporary two-hash receipt permits recovery on either side of the file swap.
   void Replace(string file,byte[] expected,byte[] data){
    Create(temp,data);
    try{
     if(!File.Exists(file)||!Existing(file).SequenceEqual(expected))throw new IOException("配置刚刚发生变化，未覆盖。");
     File.Move(temp,file,true);
    }finally{if(File.Exists(temp))File.Delete(temp);}
   }
   if(!restore){
    if(after.SequenceEqual(before))return;
    string receipt=Hash(after)+"|"+parts[1]+"|"+parts[2];
    var transition=Encoding.ASCII.GetBytes(receipt+"|"+Hash(before));
    Replace(stamp,proof,transition);
    Replace(path,before,after);
    Replace(stamp,transition,Encoding.ASCII.GetBytes(receipt));
    return;
   }
   if(parts[2]=="new")File.Delete(path);
   else Replace(path,before,saved);
   File.Delete(stamp);File.Delete(backup);
  }else{
   if(after.SequenceEqual(before))return;
   if(File.Exists(stamp)||File.Exists(backup))throw new IOException("已有酒馆手记的备份，请先检查以前的改动。");
   Create(backup,before);
   bool ownStamp=false,ownTemp=false;
   try{
    Create(stamp,Encoding.ASCII.GetBytes(Hash(after)+"|"+Hash(before)+"|"+(existed?"old":"new")));ownStamp=true;
    Create(temp,after);ownTemp=true;
    if(existed!=File.Exists(path)||!before.SequenceEqual(Existing(path)))throw new IOException("配置刚刚发生变化，未写入。");
    File.Move(temp,path,existed);
   }catch{
    if(ownTemp)File.Delete(temp);
    if(ownStamp)File.Delete(stamp);
    File.Delete(backup);throw;
   }
  }
 }
}
