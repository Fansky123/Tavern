using Tavern;
using System.Text.Json;
var all=new List<MatchData>();
foreach(string path in args.Skip(1)){
 var reader=new Tail(path);
 var games=reader.Pump()??[];
 if(games.Count==0)throw new Exception("Empty test log");
 if(reader.Pump()!=null)throw new Exception("Unchanged input");
 foreach(var game in games){
  var f=game.Frames.Last();
  Console.WriteLine($"{game.Hero} R{f.Round} {game.Frames.Count} steps, buys {game.Buys.Count(x=>x.Matched)}/{game.Buys.Count}, fights {game.Fights.Values.Count(x=>x.Lineup.Length>0)}/{game.Fights.Count}, choices {game.Choices.Count} next {f.Next?.Code}, HP {f.Life}+{f.Armor}, {f.Rivals.Length} rivals");
  if(game.Frames.Any(x=>x.Board.Select(y=>y.Pos).Distinct().Count()!=x.Board.Length))throw new Exception("Duplicate slot");
  if(game.Buys.Any(x=>!x.Matched))throw new Exception("Unmatched purchase");
  if(game.Frames.Any(x=>x.Rivals.Length>7))throw new Exception("Invalid lobby");
  all.Add(game);
 }
}
File.WriteAllText(args[0],JsonSerializer.Serialize(all));
if(all.Count==0)throw new Exception("No sample given");
var sample=all[0];
Directory.CreateDirectory(Preferences.DirectoryPath);
var folder=Preferences.DirectoryPath;
var pathUnderTest=Path.Combine(folder,"Power.log");
using var cleanup=new FileStream(pathUnderTest,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.ReadWrite|FileShare.Delete,1,FileOptions.DeleteOnClose);
var bytes=File.ReadAllBytes(args[1]);
var test=new Tail(pathUnderTest);
List<MatchData>? latest=null;
int polls=0;
{
 var stream=cleanup;
 int offset=0;
 var random=new Random(27);
 while(offset<bytes.Length){
  int n=Math.Min(bytes.Length-offset,random.Next(26,91231));
  stream.Write(bytes,offset,n);stream.Flush();offset+=n;
  latest=test.Pump()??latest;polls++;
 }
}
if(latest==null||JsonSerializer.Serialize(latest[0])!=JsonSerializer.Serialize(sample))throw new Exception("Incremental replay mismatch");
Console.WriteLine($"Incremental: {polls} polls, last snapshot and full data agree");
cleanup.SetLength(0);cleanup.Position=0;cleanup.Flush();
if(test.Pump()?.Count!=0||test.Offset!=0)throw new Exception("Rotation reset");
cleanup.Write(bytes);cleanup.Flush();
if(test.Pump()?[0].Frames.Count!=sample.Frames.Count)throw new Exception("Restart failed");
Console.WriteLine("Rotation and restart OK");
var date=new DateTime(2026,12,16,18,01,49);
Archive.Put(date,sample);Archive.Put(date,sample);
var stored=Archive.Read().Single();
var replay=Archive.Get(stored);
if(JsonSerializer.Serialize(sample)!=JsonSerializer.Serialize(replay.Game))throw new Exception("Storage mismatch");
string report=Archive.Summary(replay.Game);
if(report.Contains("AccountId")||report.Contains("PlayerID")||report.Contains("GameState.")||report.Contains('#'+ "1234"))throw new Exception("Unexpected raw data in summary");
File.WriteAllText(Path.Combine(folder,"report.md"),report);
Console.WriteLine("Archive roundtrip and report OK");
string config=Path.Combine(folder,"client.config");
foreach(string? given in new string?[]{null,"[Other]\r\nPath=D:\\Foo\r\n","[Log]\nOld=1\nFileSizeLimit.Int=10000\n[General]\nFlag=true"}){
 if(given!=null)File.WriteAllText(config,given);
 LogSettings.Toggle(folder,false);
 if(LogSettings.State(folder)!=(true,true))throw new Exception("Cannot enable");
 LogSettings.Toggle(folder,true);
 if(given==null?File.Exists(config):File.ReadAllText(config)!=given)throw new Exception("Rollback mismatch");
}
LogSettings.Toggle(folder,false);File.AppendAllText(config,"\nThirdParty=True");
try{LogSettings.Toggle(folder,true);throw new Exception("Should preserve other changes");}catch(IOException){}
Console.WriteLine("Optional log config with verified backup and conflict preservation OK");
int frames=0,buys=0,contacts=0;
foreach(var game in all){
 buys+=game.Buys.Count;
 foreach(var f in game.Frames){
  frames++;
  if(game.Encounter(f.NextSeat,f.Round) is Fight previous&&previous.Round>=f.Round)throw new Exception("Future opponent");
  if(game.Fights.TryGetValue(f.Round,out var battle)&&battle.Seat>0&&f.NextSeat>0){
   contacts++;
   if(f.NextSeat!=battle.Seat)throw new Exception("Wrong opponent");
  }
  var visible=Strategy.Counts(game,f);
  if(f.Round==1&&visible.Any(x=>x.Seen>0))throw new Exception("Peek ahead");
  if(visible.Sum(x=>x.Mine+x.Golden)!=f.Board.Concat(f.Hand).Count(x=>Catalog.Find(x.Code).Minion))throw new Exception("Hold count");
 }
}
Console.WriteLine($"Coverage: {all.Count} matches, {frames} snapshots, {buys} buys, {contacts} observed seats");
if(Catalog.Find("BG35_814").Golden||!Catalog.Find("BG32_236").Golden)throw new Exception("Gold rule");
namespace Tavern{
 static class Preferences{
  public static string DirectoryPath{get;}=Path.Combine(Path.GetTempPath(),"Tavern-replay-tests-"+Guid.NewGuid().ToString("N"));
 }
}
