using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Tavern;

class Reader {
 public readonly List<MatchData> Games=[];
 public MatchData? Current=>game;
 public bool Truncated {get;private set;}
 MatchData? game;
 sealed class Entity(string key){
  public readonly string Id=key;
  public string? Zone,Pos,Player;
  public string Code="",Kind="";
  public int Seat,Damage,Triples;
  public int? Attack,Health,Cost,Armor,Rank,Tier;
  public bool Shield,Taunt,Frozen,CombatHero,Dead;
  public int? Life=>Health==null?null:Math.Max(0,Health.Value-Damage);
  public Piece Card(int n,string code)=>new(n,Id,code,Attack,Life,Cost,Shield,Taunt,Frozen);
  public void Set(string tag,string val){
   int.TryParse(val,out var n);
   switch(tag){
    case "ZONE":Zone=val;break;
    case "ZONE_POSITION":Pos=val;break;
    case "CONTROLLER":Player=val;break;
    case "CARDTYPE":Kind=val;break;
    case "HEALTH":Health=n;break;
    case "ATK":Attack=n;break;
    case "DAMAGE":Damage=n;break;
    case "COST":Cost=n;break;
    case "ARMOR":Armor=n;break;
    case "DIVINE_SHIELD":Shield=n>0;break;
    case "TAUNT":Taunt=n>0;break;
    case "FROZEN":Frozen=n>0;break;
    case "PLAYER_ID":Seat=n;break;
    case "PLAYER_TECH_LEVEL":Tier=n;break;
    case "PLAYER_LEADERBOARD_PLACE":Rank=n;break;
    case "PLAYER_TRIPLES":Triples=n;break;
    case "BACON_COMBAT_PHASE_HERO":CombatHero=n>0;break;
    case "BACON_IS_KEL_THUZAD":Dead=n>0;break;
    case "PLAYSTATE":Dead=val is "LOST" or "CONCEDED";break;
   }
  }
 }
 readonly Dictionary<string,Entity> state=[];
 readonly HashSet<Entity> heroes=[],buttons=[];
 Entity Get(string id){
  if(!state.TryGetValue(id,out var e))state[id]=e=new(id);
  return e;
 }
 string? me,bob,slot,owner,stamp,choiceTime;
 Entity? current,hero;
 int turn,round,tier,used,temp,next;
 int? total;
 bool alternate;
 readonly SortedDictionary<int,Piece>[] areas=[new(),new(),new()];
 readonly List<string> choiceList=[];
 readonly List<Entity> combatants=[];
 readonly Dictionary<string,Piece> contact=[];
 bool combatStarted,enemyEntered;
 int fighting;
 string combatHero="";
 int provisional=-1;
 static Regex Pattern(string s)=>new(s,RegexOptions.Compiled|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(500));
 static readonly Regex entity=Pattern(@"\bid=(\d+) zone=(\w+) zonePos=(\d+) cardId=([\w-]+) player=(\d+)\]");
 static readonly Regex create=Pattern(@"^(?:FULL|SHOW|CHANGE)_ENTITY - (?:Creating ID=|Updating (?:Entity=)?(?:\[.*? id=)?)(\d+).*? CardID=([\w-]*)");
 static readonly Regex update=Pattern(@"^(?:TAG_CHANGE|HIDE_ENTITY -) Entity=(?:\[.*? id=)?(\d+)(?:\s[^]]*\])? tag=([A-Z_]+) value=(-?\w+)");
 static readonly Regex player=Pattern(@"^Player EntityID=\d+ PlayerID=(\d+)");
 static readonly Regex tag=Pattern(@"^TAG_CHANGE Entity=(.+?) tag=(TURN|RESOURCES|RESOURCES_USED|TEMP_RESOURCES|PLAYER_TECH_LEVEL|PLAYSTATE|STATE|NEXT_OPPONENT_PLAYER_ID|BACON_ALT_TAVERN_IN_PROGRESS|BACON_CURRENT_COMBAT_PLAYER_ID) value=(-?\w+)");
 void Attributes(Entity e,string key,string value){
  e.Set(key,value);
  if(key=="CARDTYPE"){
   if(value=="HERO")heroes.Add(e);
   if(value=="GAME_MODE_BUTTON"||e.Code.Contains("TechUp")||e.Code.Contains("Reroll_Button"))buttons.Add(e);
   if(value=="MINION"&&enemyEntered&&!combatStarted&&!combatants.Contains(e))combatants.Add(e);
  }
  if(key=="NEXT_OPPONENT_PLAYER_ID"&&e.Player==me)int.TryParse(value,out next);
  if(key=="BACON_COMBAT_PHASE_HERO"&&e.CombatHero&&e.Player==bob){
   enemyEntered=true;combatHero=e.Code;
   if(e.Seat>0)fighting=e.Seat;
  }
 }
 Rival[] Lobby(){
  return heroes.Where(x=>x.Player==bob&&x.Zone=="SETASIDE"&&x.Seat>0&&x.Code!=""&&!x.CombatHero&&x.Rank>0&&x.Code!="TB_BaconShopBob")
   .GroupBy(x=>x.Seat).Select(g=>g.Last()).Select(x=>new Rival(x.Seat,x.Code,x.Tier,x.Life,x.Armor??0,x.Rank,x.Triples,x.Dead||x.Life==0))
   .OrderBy(x=>x.Rank).ToArray();
 }
 void Battle(bool started=false){
  if(game==null||round<=0||turn%2!=0)return;
  if(started)combatStarted=true;
  if(!enemyEntered&&contact.Count==0)return;
  var prev=game.Fights.GetValueOrDefault(round);
  var line=prev is {Started:true}?prev.Lineup:combatants
    .Where(x=>x.Player==bob&&x.Zone=="PLAY"&&x.Code!=""&&int.TryParse(x.Pos,out var n)&&n is >=1 and <=7)
    .GroupBy(x=>x.Pos).Select(g=>g.Last()).Select(x=>x.Card(int.Parse(x.Pos!),x.Code)).OrderBy(x=>x.Pos).ToArray();
  if(line.Length==0&&prev?.Lineup.Length>0)line=prev.Lineup;
  game.Fights[round]=new(round,fighting,combatHero,line,[..contact.Values],combatStarted);
 }
 void CommitChoice(bool final){
  if(game==null||choiceTime==null)return;
  if(choiceList.Count>0){
   var c=new Choice(round,game.Frames.Count-1,choiceTime,[..choiceList]);
   if(game.Choices.LastOrDefault() is {} last&&last.Time==c.Time&&last.After==c.After&&last.Options[0]==c.Options[0])game.Choices[^1]=c;
   else game.Choices.Add(c);
   game.Choosing=true;
  }
  if(final){choiceTime=null;choiceList.Clear();}
 }
 public void Commit(bool final=true){
  CommitChoice(final);
  if(!final)Battle();
  if(stamp==null||game==null)return;
  if(provisional>=0&&provisional==game.Frames.Count-1)game.Frames.RemoveAt(provisional);
  provisional=-1;
  string time=stamp;if(final)stamp=null;
  if(areas.All(x=>x.Count==0))return;
  hero=heroes.LastOrDefault(x=>x.Player==me&&x.Zone=="PLAY"&&!x.CombatHero&&x.Code!=""&&!x.Code.EndsWith("_PH"))??hero;
  if(hero!=null)game.Hero=hero.Code;
  int? ButtonCost(string code)=>buttons.LastOrDefault(x=>x.Zone=="PLAY"&&x.Player==me&&x.Code.Contains(code))?.Cost;
  var f=new Frame(round,tier,total+temp-used,time,[..areas[0].Values],[..areas[1].Values],[..areas[2].Values]){
   Life=hero?.Life,Armor=hero==null?null:hero.Armor??0,Rank=hero?.Rank,Triples=hero?.Triples??0,NextSeat=next,
   Rivals=Lobby(),LevelCost=ButtonCost("TechUp"),RollCost=ButtonCost("Reroll_Button"),Alternate=alternate
  };
  var a=game.Frames.LastOrDefault();
  if(a!=null&&a.Round==round&&a.Tier==tier&&a.Gold==f.Gold&&a.LevelCost==f.LevelCost&&a.NextSeat==next&&a.Alternate==alternate
    &&a.Shop.SequenceEqual(f.Shop)&&a.Board.SequenceEqual(f.Board)&&a.Hand.SequenceEqual(f.Hand))return;
  if(!final)provisional=game.Frames.Count;
  game.Frames.Add(f);
 }
 void Option(string q,string time){
  if(game==null||turn%2==0||me==null||bob==null||owner==null||round==0)return;
  if(q.StartsWith("id=")){
   Commit();game.Choosing=false;stamp=time;foreach(var a in areas)a.Clear();
   return;
  }
  if(stamp==null)return;
  foreach(Match m in entity.Matches(q)){
   var a=m.Groups;
   string id=a[1].Value,z=a[2].Value,pos=a[3].Value,code=a[4].Value,p=a[5].Value;
   var loc=Get(id);
   if(loc is {Zone:not null,Pos:not null,Player:not null})(z,pos,p)=(loc.Zone,loc.Pos,loc.Player);
   if(!int.TryParse(pos,out var n)||n<1||n>15)continue;
   int k=p==me?(z=="HAND"?2:z=="PLAY"?1:-1):p==bob&&z=="PLAY"?0:-1;
   if(k>=0)areas[k][n]=loc.Card(n,code);
  }
 }
 void Begin(string time){
  Truncated=false;
  if(game!=null)game.Closed=true;
  Games.Add(game=new(){Start=time,Sequence=Games.Count+1});state.Clear();heroes.Clear();buttons.Clear();
  me=bob=slot=owner=stamp=choiceTime=null;current=hero=null;
  turn=round=tier=temp=used=next=0;total=null;alternate=false;provisional=-1;
  ClearFight();
 }
 void ClearFight(){
  combatants.Clear();contact.Clear();combatHero="";fighting=0;enemyEntered=combatStarted=false;
 }
 public void Read(string t){
  const string op="GameState.DebugPrintOptions() - ",power="GameState.DebugPrintPower() - ",choices="GameState.DebugPrintEntityChoices() - ";
  int i=t.IndexOf(op,StringComparison.Ordinal);
  if(i>=0){Option(t[(i+op.Length)..].Trim(),t.Substring(2,8));return;}
  i=t.IndexOf(choices,StringComparison.Ordinal);
  if(i>=0&&game!=null&&bob!=null){
   var text=t[(i+choices.Length)..].Trim();
   if(text.StartsWith("id=")){Commit();choiceTime=t.Substring(2,8);}
   else if(choiceTime!=null&&text.StartsWith("Entities[")&&entity.Match(text) is {Success:true} pick)
    choiceList.Add(pick.Groups[4].Value);
   return;
  }
  if(stamp!=null||choiceTime!=null)Commit();
  if(t.Contains("Truncating log",StringComparison.Ordinal)){
   Truncated=true;
   if(game!=null)game.Truncated=true;
   return;
  }
  i=t.IndexOf(power,StringComparison.Ordinal);if(i<0)return;
  string q=t[(i+power.Length)..].Trim();
  if(q=="CREATE_GAME"){Begin(t.Substring(2,8));return;}
  if(game==null)return;
  if(q.StartsWith("tag=")){
   int sep=q.IndexOf(" value=",StringComparison.Ordinal);if(sep<4)return;
   string key=q[4..sep],value=q[(sep+7)..];
   if(current!=null)Attributes(current,key,value);
   if(slot!=null){
    if(slot==me&&key=="PLAYER_TECH_LEVEL")int.TryParse(value,out tier);
    if(slot==me&&key=="NEXT_OPPONENT_PLAYER_ID")int.TryParse(value,out next);
    if(key=="BACON_DUMMY_PLAYER"&&value=="1")bob=slot;
   }
   return;
  }
  current=null;slot=null;
  if(create.Match(q) is {Success:true} cr){
   current=Get(cr.Groups[1].Value);
   if(cr.Groups[2].Length>0)current.Code=cr.Groups[2].Value;
   return;
  }
  if(player.Match(q) is {Success:true} pl){slot=pl.Groups[1].Value;me??=slot;return;}
  if(update.Match(q) is {Success:true} u){
   var e=Get(u.Groups[1].Value);
   if(e.Code.Length==0&&entity.Match(q) is {Success:true} visible)e.Code=visible.Groups[4].Value;
   Attributes(e,u.Groups[2].Value,u.Groups[3].Value);return;
  }
  if(q.Contains("HERO_")&&q.Contains("zone=PLAY zonePos=0")&&game.Hero==""){
   foreach(Match h in entity.Matches(q))if(h.Groups[5].Value==me&&h.Groups[3].Value=="0"&&h.Groups[4].Value.Contains("HERO_")&&!h.Groups[4].Value.EndsWith("_PH")&&!h.Groups[4].Value.EndsWith("p")){game.Hero=h.Groups[4].Value;break;}
  }
  if(tag.Match(q) is {Success:true} change){
   var a=change.Groups;string who=a[1].Value,key=a[2].Value,v=a[3].Value;
   if(who=="GameEntity"&&key=="STATE"&&v=="COMPLETE"||who==owner&&key=="PLAYSTATE"&&v is "WON" or "LOST" or "TIED" or "CONCEDED"){Battle();game.Closed=true;}
   if(!int.TryParse(v,out var n))return;
   if(who=="GameEntity"&&key=="TURN"){
    if(n!=turn){Battle();ClearFight();}
    turn=n;game.InCombat=turn>0&&turn%2==0;
    if(game.InCombat){fighting=next;game.Choosing=false;}
    return;
   }
   if(owner==null&&turn==1&&key=="TURN"&&n==1)owner=who;
   if(key=="BACON_CURRENT_COMBAT_PLAYER_ID"&&who!=owner&&n>0)fighting=n;
   if(key=="BACON_ALT_TAVERN_IN_PROGRESS"&&(who==owner||who=="GameEntity"))alternate=n>0;
   if(who==owner)switch(key){
    case "TURN":round=n;break;case "RESOURCES":total=n;break;case "RESOURCES_USED":used=n;break;
    case "TEMP_RESOURCES":temp=n;break;case "PLAYER_TECH_LEVEL":tier=n;break;case "NEXT_OPPONENT_PLAYER_ID":next=n;break;
   }
   return;
  }
  if(round==0||bob==null)return;
  if(turn%2==1&&q.StartsWith("BLOCK_START BlockType=PLAY ")&&q.Contains("cardId=TB_BaconShop_DragBuy")){
   var b=entity.Match(q.Split(" Target=").ElementAtOrDefault(1)??"");
   var f=game.Frames.LastOrDefault();
   bool ok=b.Success&&b.Groups[5].Value==bob&&f?.Round==round&&f.Shop.Any(x=>x.Id==b.Groups[1].Value&&x.Code==b.Groups[4].Value);
   game.Buys.Add(new(game.Frames.Count-1,b.Groups[4].Value,ok));
  }
  if(turn%2==0&&q.StartsWith("BLOCK_START BlockType=ATTACK ")){
   foreach(Match hit in entity.Matches(q)){
    var b=hit.Groups;if(b[5].Value!=bob||b[2].Value!="PLAY"||!int.TryParse(b[3].Value,out int n)||n==0)continue;
    contact.TryAdd(b[1].Value,Get(b[1].Value).Card(n,b[4].Value));
   }
   Battle(true);
  }
 }
}

class Tail(string path){
 public Reader Data {get;private set;}=new();
 public long Offset {get;private set;}
 byte[] pending=[];
 long created;
 public bool Poll(){
  using FileStream f=new(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
  long now=File.GetCreationTimeUtc(path).Ticks;
  bool reset=f.Length<Offset||created!=now;
  if(reset){Offset=0;Data=new();pending=[];created=now;}
  if(Offset==f.Length)return reset;
  f.Position=Offset;
  var bytes=new byte[(int)Math.Min(f.Length-Offset,4*1024*1024)+pending.Length];
  pending.CopyTo(bytes,0);
  int n=f.Read(bytes,pending.Length,bytes.Length-pending.Length);
  int finish=pending.Length+n,start=0;
  for(int k=0;k<finish;k++)if(bytes[k]==10){
   Data.Read(Encoding.UTF8.GetString(bytes,start,k-start).TrimEnd('\r'));start=k+1;
  }
  if(finish-start>1024*1024)throw new InvalidDataException("日志格式错误");
  pending=bytes[start..finish];Offset+=n;
  return n>0;
 }
 public List<MatchData>? Pump(){
  bool changed=false;
  while(Poll())changed=true;
  if(!changed)return null;
  Data.Commit(false);
  return Data.Games.Where(x=>x.Frames.Count>0||x.Choices.Count>0).Select(x=>x.Snapshot()).ToList();
 }
}
