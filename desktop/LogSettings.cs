using System.Text;
using System.IO;
using System.Security.Cryptography;

namespace Tavern;

static class LogSettings {
 public static string? GameDir(string root){
  try{
   var dir=new DirectoryInfo(root);
   if(dir.Name.StartsWith("Hearthstone_",StringComparison.OrdinalIgnoreCase))dir=dir.Parent;
   if(dir?.Name.Equals("Logs",StringComparison.OrdinalIgnoreCase)!=true||dir.Parent==null)return null;
   var install=dir.Parent.FullName;
   return File.Exists(Path.Combine(install,"Hearthstone.exe"))?install:null;
  }catch{return null;}
 }
 public static bool HasPower(){
  try{
   var text=File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Blizzard","Hearthstone","log.config"));
   var section=false;var values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   foreach(var l in text.Split('\n')){
    var row=l.Trim();if(row.StartsWith('[')){section=row.Equals("[Power]",StringComparison.OrdinalIgnoreCase);continue;}
    if(!section)continue;
    var pair=row.Split('=',2);if(pair.Length==2)values[pair[0].Trim()]=pair[1].Trim().ToLowerInvariant();
   }
   return values.GetValueOrDefault("fileprinting")=="true"&&values.GetValueOrDefault("loglevel")=="1"&&values.GetValueOrDefault("verbose")=="true";
  }catch{return false;}
 }
 public static string Patch(string text,out bool unlimited){
  unlimited=false;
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
    setting=i;unlimited=line.Split('=',2)[1].Trim()=="-1";
   }
  }
  const string limit="FileSizeLimit.Int=-1";
  if(unlimited)return text;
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
 static byte[] Build(byte[] original,out bool enabled){
  var utf=new UTF8Encoding(false,true);
  var s=utf.GetString(original);
  if(s.Contains('\0'))throw new InvalidDataException("无法确认配置文件编码。");
  bool bom=s.StartsWith('\uFEFF');
  return utf.GetBytes((bom?"\uFEFF":"")+Patch(bom?s[1..]:s,out enabled));
 }
 public static (bool Enabled,bool Restore) State(string install){
  string path=Path.Combine(install,"client.config");
  Build(Existing(path),out bool enabled);
  return (enabled,File.Exists(path+".tavern.sha256"));
 }
 public static void Toggle(string install,bool restore){
  string path=Path.Combine(install,"client.config"),backup=path+".tavern.bak",stamp=path+".tavern.sha256";
  var before=Existing(path);
  bool existed=File.Exists(path);
  var after=Build(before,out bool active);
  static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data));
  static void Create(string file,byte[] data){
   using var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
   f.Write(data);f.Flush(true);
  }
  string temp=path+".tavern-"+Guid.NewGuid().ToString("N");
  if(restore){
   var parts=Encoding.ASCII.GetString(Existing(stamp)).Split('|');
   if(!existed||parts.Length!=3||parts[0]!=Hash(before))throw new IOException("配置在设置后发生了变化，为保护其他改动，已取消还原。");
   var saved=Existing(backup);
   if(!File.Exists(backup)||Hash(saved)!=parts[1])throw new IOException("备份校验失败，已保留原文件。");
   if(parts[2]=="new")File.Delete(path);
   else if(parts[2]=="old"){Create(temp,saved);File.Move(temp,path,true);}
   else throw new IOException("备份状态不明，已保留原文件。");
   File.Delete(stamp);File.Delete(backup);
  }else{
   if(active)return;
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
