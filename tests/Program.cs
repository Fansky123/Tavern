using Tavern;
using System.Text.Json;
if(OperatingSystem.IsWindows()){
 LaunchChecks.Run((ok,name)=>{if(!ok)throw new Exception(name);});
 Console.WriteLine("Game launcher checks passed");
}
if(args is ["--launcher"])return;
static void CheckDecisions(){
 var reader=new Reader();
 void Line(string method,string body)=>reader.Read($"D 11:15:21.0000000 GameState.{method}() - {body}");
 void Power(string body)=>Line("DebugPrintPower",body);
 void Offer(string body)=>Line("DebugPrintEntityChoices",body);
 string Entity(int id,string card)=>$"[entityName=card id={id} zone=SETASIDE zonePos=1 cardId={card} player=1]";
 Power("CREATE_GAME");
 Power("Player EntityID=5 PlayerID=1");
 Power("Player EntityID=6 PlayerID=2");
 Power("tag=BACON_DUMMY_PLAYER value=1");
 var g=reader.Current!;
 Offer("id=1 ChoiceType=GENERAL");
 Offer("Entities[0]="+Entity(11,"TB_BaconShop_HERO_62"));
 reader.Commit(false);
 if(g.Choosing||g.Choices.Count!=0)throw new Exception("Partial choices leaked");
 Offer("Entities[1]="+Entity(12,"TB_BaconShop_HERO_35"));
 Line("ChoiceCardMgr","ready");
 if(!g.Choosing||g.Choices.Single() is not {Heroes:true,Options.Length:2} heroes||heroes.Context(null).Shop.Length!=0)throw new Exception("Hero choices");
 var snapshot=g.Snapshot();
 Line("SendChoices","id=1");
 if(!g.WaitingForShop||g.Choosing||!snapshot.Choosing)throw new Exception("Hero selection not cleared");
 Power("TAG_CHANGE Entity=GameEntity tag=TURN value=1");
 Power("TAG_CHANGE Entity=Local tag=TURN value=1");
 Power("TAG_CHANGE Entity=GameEntity tag=TURN value=11");
 Power("TAG_CHANGE Entity=Local tag=TURN value=6");
 void Present(int id,string source){
  Offer("id="+id);
  Offer("Source="+Entity(15,source));
  Offer("Entities[0]="+Entity(21,"BGS_115"));
  Offer("Entities[1]="+Entity(22,"BGS_004"));
  Line("ChoiceCardMgr","ready");
 }
 var previous=new Frame(5,3,0,"11:13:00",[new(1,"1","A")],[new(1,"2","B")],[new(1,"3","C")]);
 g.Frames.Add(previous);
 Present(2,"BG34_BlackMarket");Present(2,"BG34_BlackMarket");
 if(!g.Choosing||g.Choices.Count!=2||g.Choices[^1].Kind!="时空扭曲")throw new Exception("Duplicate event");
 var choice=g.Choices[^1].Context(previous);
 if(choice is not {Round:6,Gold:null,Shop.Length:0,Board.Length:1,Hand.Length:1})throw new Exception("Stale shop in decision");
 Line("SendChoices","id=2");
 Line("SendChoices","m_chosenEntities[0]="+Entity(21,"BGS_115"));
 Present(2,"BG34_BlackMarket");
 if(g.Choosing)throw new Exception("Reopened confirmed choice");
 Present(3,"TB_BaconShop_Triples_01");
 Line("DebugPrintEntitiesChosen","id=2");
 if(!g.Choosing||g.Choices.Count!=3||g.Choices[^1].Key==g.Choices[^2].Key||g.Choices[^1] is not {Kind:"三连发现",PreviousPick:"BGS_115"})throw new Exception("Lost second selection");
 Line("DebugPrintEntitiesChosen","id=3");
 if(g.Choosing||!g.WaitingForShop)throw new Exception("Expected a fresh shop");
 Line("DebugPrintOptions","id=6");
 Line("DebugPrintOptions","option 0 "+Entity(24,"BGS_115").Replace("SETASIDE","PLAY").Replace("player=1","player=2"));
 reader.Commit();
 if(g.WaitingForShop||g.Frames[^1].Round!=6)throw new Exception("Recruitment did not resume");
 Power("TAG_CHANGE Entity=GameEntity tag=TURN value=12");
 if(!g.InCombat||g.Choosing)throw new Exception("Combat");
 Console.WriteLine("Split, duplicate and consecutive decisions, choice context, returning to shop and combat OK");
}
CheckDecisions();
InsightTests.Check();
if(args is ["--insights"])return;
var all=new List<MatchData>();
foreach(string path in args.Skip(1)){
 var reader=new Tail(path);
 var games=reader.Pump()??[];
 if(games.Count==0)throw new Exception("Empty test log");
 if(reader.Pump()!=null)throw new Exception("Unchanged input");
 foreach(var game in games){
  InsightTests.Inspect(game);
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
// File size alone is not a cutoff. The game's marker can arrive in a later read.
cleanup.SetLength(0);cleanup.Position=0;cleanup.Flush();test.Pump();
var pad=System.Text.Encoding.UTF8.GetBytes(new string(' ',1023)+"\n");
for(int i=0;i<10001;i++)cleanup.Write(pad);
cleanup.Flush();
if(test.Pump()?.Count!=0||test.Data.Truncated)throw new Exception("False size limit");
var boundary=System.Text.Encoding.UTF8.GetBytes("Truncating log, which has reached the size limit of 10000KB\r\n");
int marker=bytes.AsSpan().IndexOf("Truncating log"u8);
cleanup.Write(bytes.AsSpan(0,marker<0?bytes.Length:marker));cleanup.WriteByte(10);cleanup.Flush();
var longGames=test.Pump();
if(longGames==null||longGames.Count==0||longGames[0].Frames.Count!=sample.Frames.Count||test.Data.Truncated)
 throw new Exception("Failed to read beyond 10000 KB");
cleanup.Write(boundary[..8]);cleanup.Flush();test.Pump();
if(test.Data.Truncated)throw new Exception("Incomplete marker");
cleanup.Write(boundary[8..]);cleanup.Flush();
if(test.Pump()?.LastOrDefault()?.Truncated!=true||!test.Data.Truncated||longGames[^1].Truncated)
 throw new Exception("Truncation or saved snapshot mismatch");
cleanup.SetLength(0);cleanup.Position=0;cleanup.Flush();
if(test.Pump()?.Count!=0||test.Data.Truncated)throw new Exception("Limit survived file reset");
cleanup.Write(boundary);cleanup.Flush();
if(test.Pump()?.Count!=0||!test.Data.Truncated)throw new Exception("Cutoff before first playable frame");
Console.WriteLine("Long log, split limit marker, snapshot isolation and reset OK");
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
foreach(string? given in new string?[]{null,"[Other]\r\nPath=D:\\Foo\r\n","[Log]\nOld=1\nFileSizeLimit.Int=10000\n[General]\nFlag=true",
 "\uFEFF[Log]\r\nFileSizeLimit.Int=-1\r\n[Extra]\r\nKeep=1\r\n","[Log]\nFileSizeLimit.Int=1048576\n"}){
 if(given!=null)File.WriteAllText(config,given);
 LogSettings.Toggle(folder,false);
 if(LogSettings.State(folder)!=new LogSettings.Limit(524288,true)||
    !File.ReadAllText(config).Contains("FileSizeLimit.Int=524288"))throw new Exception("Cannot enable 512 MB");
 LogSettings.Toggle(folder,false);
 LogSettings.Toggle(folder,true);
 if(given==null?File.Exists(config):!File.ReadAllBytes(config).SequenceEqual(System.Text.Encoding.UTF8.GetBytes(given)))throw new Exception("Rollback mismatch");
}
var cap=new LogSettings.Limit(524288,true);
const long MB=1024L*1024;
if(cap.Warning(384*MB-1,false)!=""||!cap.Warning(384*MB,false).Contains("128 MB")||
   !cap.Warning(512*MB,true).Contains("下一局前")||!cap.Warning(513*MB,false).Contains("不足")||
   new LogSettings.Limit(-1,false).Warning(513*MB,false)!=""||!new LogSettings.Limit(null,false).Small)
 throw new Exception("Capacity warning thresholds");
static string Sum(byte[] data)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data));
foreach(bool existed in new[]{false,true}){
 var old=existed?"[Other]\nKeep=1\n"u8.ToArray():Array.Empty<byte>();
 var unlimited=old.Concat("[Log]\nFileSizeLimit.Int=-1\n"u8.ToArray()).ToArray();
 File.WriteAllBytes(config,unlimited);File.WriteAllBytes(config+".tavern.bak",old);
 File.WriteAllText(config+".tavern.sha256",Sum(unlimited)+"|"+Sum(old)+"|"+(existed?"old":"new"));
 LogSettings.Toggle(folder,false);
 if(LogSettings.State(folder)!=cap||!File.ReadAllBytes(config+".tavern.bak").SequenceEqual(old))throw new Exception("Before migration backup lost");
 LogSettings.Toggle(folder,true);
 if(existed?!File.ReadAllBytes(config).SequenceEqual(old):File.Exists(config))throw new Exception("Migration restore failed");
}
Console.WriteLine("512 MB, 128 MB remaining warning and unlimited-to-bounded migration OK");
string logPreferences=Path.Combine(folder,"log.config");
foreach(string? original in new string?[]{null,"\uFEFF[Other]\r\nKeep=1\r\n[Power]\r\nLogLevel=0\r\nVerbose=false\r\n[Next]\r\nSetting=a\r\n"}){
 if(original!=null)File.WriteAllText(logPreferences,original);
 LogSettings.SetPower(folder,false);
 if(!LogSettings.HasPower(folder)||original!=null&&!File.ReadAllText(logPreferences).Contains("Setting=a"))throw new Exception("Power setup");
 LogSettings.SetPower(folder,true);
 if(original==null?File.Exists(logPreferences):!File.ReadAllBytes(logPreferences).SequenceEqual(System.Text.Encoding.UTF8.GetBytes(original)))throw new Exception("Power restore");
}
const string baseline="[Graphics]\nKeep=1\n";
File.WriteAllText(config,baseline);
foreach(var size in new[]{256,128,512,1024,512}){
 LogSettings.Toggle(folder,false,size);
 if(LogSettings.State(folder).KB!=size*1024||File.ReadAllText(config+".tavern.bak")!=baseline)throw new Exception("Log size selection");
}
try{LogSettings.Toggle(folder,false,-1);throw new Exception("Unbounded value accepted");}catch(ArgumentOutOfRangeException){}
LogSettings.Toggle(folder,true);
if(File.ReadAllText(config)!=baseline)throw new Exception("Lost original during repeated edits");
Console.WriteLine("All four limits, repeated edits, Power and exact restore OK");
LogSettings.Toggle(folder,false);File.AppendAllText(config,"\nThirdParty=True");
try{LogSettings.Toggle(folder,false);throw new Exception("Should preserve changes on upgrade");}catch(IOException){}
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
