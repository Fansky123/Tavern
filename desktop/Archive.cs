using System.IO;
using System.Text;
using System.Text.Json;
using System.IO.Compression;
using System.Security.Cryptography;

namespace Tavern;

record SavedMatch(DateTime When,MatchData Game);
record MatchIndex(string Id,DateTime When,string Hero,int Round,int Count,int Bought,bool Cut,bool Ended){
 public DateTime? Started {get;init;}
 public int? Place {get;init;}
 public string Line {get;init;}="";
 public int? Score {get;init;}
 public int GoldFlags {get;init;}
 public int SpaceFlags {get;init;}
 public int LossFlags {get;init;}
}

static class Archive {
 static string Root=>Path.Combine(Preferences.DirectoryPath,"Replays");
 public static DateTime StartTime(DateTime written,string stamp){
  if(!TimeSpan.TryParseExact(stamp,@"hh\:mm\:ss",System.Globalization.CultureInfo.InvariantCulture,out var time))return written;
  var start=written.Date.Add(time);
  return start>written?start.AddDays(-1):start;
 }
 public static string Key(DateTime date,MatchData game){
  var signature=string.Join('/',date.ToString("yyyyMMdd"),game.Start,game.Hero,game.Sequence,game.Frames[0].Time,Catalog.List(game.Frames[0].Shop));
  return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signature)))[..28];
 }
 public static void Put(DateTime date,MatchData game){
  if(game.Frames.Count==0)return;
  Directory.CreateDirectory(Root);
  string id=Key(date,game),prefix=Path.Combine(Root,id);
  var meta=new MatchIndex(id,date,game.Hero,game.Frames[^1].Round,game.Frames.Count,game.Buys.Count,game.Truncated,game.Closed){Started=StartTime(date,game.Start)};
  if(game.Closed&&!game.Truncated){
   var recap=Debrief.Analyze(game);
   meta=meta with {Place=game.Placement,Line=recap.Line,Score=recap.Score,GoldFlags=recap.GoldFlags,SpaceFlags=recap.SpaceFlags,LossFlags=recap.LossFlags};
  }
  if(File.Exists(prefix+".json")){
   var prev=ReadIndex(prefix+".json");
   if(prev!=null&&(prev.Count>meta.Count||prev.Count==meta.Count&&
      (prev.Place!=null&&meta.Place==null||prev.Ended&&!meta.Ended)))return;
  }
  string tmp=prefix+"."+Environment.ProcessId+".tmp";
  using(var file=File.Create(tmp))
  using(var zip=new GZipStream(file,CompressionLevel.Fastest))JsonSerializer.Serialize(zip,new SavedMatch(date,game));
  File.Move(tmp,prefix+".gz",true);
  File.WriteAllText(tmp,JsonSerializer.Serialize(meta));
  File.Move(tmp,prefix+".json",true);
 }
 static MatchIndex? ReadIndex(string file){
  try{
   var x=JsonSerializer.Deserialize<MatchIndex>(File.ReadAllText(file));
   if(x==null||x.Id!=Path.GetFileNameWithoutExtension(file)||!x.Id.All(char.IsAsciiHexDigit)||!File.Exists(Path.ChangeExtension(file,".gz")))return null;
   return x;
  }catch{return null;}
 }
 public static List<MatchIndex> Read(){
  if(!Directory.Exists(Root))return [];
  return Directory.GetFiles(Root,"*.json").Select(ReadIndex).OfType<MatchIndex>().OrderByDescending(x=>x.Started??x.When).ToList();
 }
 public static SavedMatch Get(MatchIndex index){
  if(!index.Id.All(char.IsAsciiHexDigit))throw new InvalidDataException();
  using var file=File.OpenRead(Path.Combine(Root,index.Id+".gz"));
  using var input=new GZipStream(file,CompressionMode.Decompress);
  var record=JsonSerializer.Deserialize<SavedMatch>(input)??throw new InvalidDataException();
  if(record.Game.Frames.Count==0||record.Game.Frames.Count!=index.Count)throw new InvalidDataException();
  return record;
 }
 public static string Summary(MatchData game){
  var text=new StringBuilder();
  text.AppendLine($"# {Catalog.Name(game.Hero)}的酒馆手记").AppendLine();
  text.AppendLine($"{game.Start} 开局，共记录 {game.Frames.Count} 个招募局面，匹配 {game.Buys.Count(x=>x.Matched)} / {game.Buys.Count} 次购买。");
  if(game.Truncated)text.AppendLine("日志已达到上限，以下是截断前的部分记录。");
  else if(game.Closed){
   var recap=Debrief.Analyze(game);
   if(game.Placement!=null)text.AppendLine($"最终第 {game.Placement} 名（{game.PlaceSource}）。");
   if(recap.Score!=null)text.AppendLine($"节奏参考分 {recap.Score}/100。{Debrief.Rule}");
   foreach(var x in recap.Events.Take(6))text.AppendLine($"- 第 {x.Round} 回合 · {x.Evidence}{x.Advice}");
  }
  foreach(var group in game.Frames.GroupBy(x=>x.Round)){
   int round=group.Key;var f=group.Last();
   var buys=game.Buys.Where(x=>x.Frame>=0&&x.Frame<game.Frames.Count&&game.Frames[x.Frame].Round==round).Select(x=>Catalog.Name(x.Code));
   text.AppendLine().AppendLine($"## 第 {round} 回合").AppendLine();
   text.AppendLine($"- 最后记录在 {f.Time}，{f.Tier} 本，约 {f.Gold?.ToString()??"未知"} 金");
   if(buys.Any())text.AppendLine("- 购入 "+string.Join("、",buys));
   if(f.Board.Length>0)text.AppendLine("- 场上 "+string.Join("、",f.Board.Select(x=>$"{Catalog.Name(x)}（{Catalog.Stats(x)}）")));
   if(f.Hand.Length>0)text.AppendLine("- 手牌 "+Catalog.List(f.Hand));
   if(game.Fights.TryGetValue(round,out var fight)&&fight.Observed.Length>0)
    text.AppendLine($"- 与{Catalog.Name(fight.Hero)}交手时见到 "+Catalog.List(fight.Observed));
  }
  text.AppendLine().AppendLine("仅还原日志中已公开的记录。曾见随从可能包含临时单位，不能用于确定共享卡池余量。");
  return text.ToString();
 }
}
