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
  public string CopiedFrom="";
  public bool LethalCopy;
  public int Seat,Damage,Triples;
  public int? Attack,Health,Cost,Armor,Rank,Tier;
  public bool Shield,Taunt,Frozen,CombatHero,Dead,Venom,Poison,DoubleHit;
  public int? Life=>Health==null?null:Math.Max(0,Health.Value-Damage);
  public Piece Card(int n,string code)=>new(n,Id,code,Attack,Life,Cost,Shield,Taunt,Frozen){Venom=Venom,Poison=Poison,DoubleHit=DoubleHit};
  public void Set(string tag,string val){
   int.TryParse(val,out var n);
   switch(tag){
    case "ZONE":Zone=val;break;
    case "ZONE_POSITION":Pos=val;break;
    case "CONTROLLER":Player=val;break;
    case "CARDTYPE":Kind=val;break;
    case "COPIED_FROM_ENTITY_ID":CopiedFrom=val;LethalCopy=Health>0&&Life==0;break;
    case "HEALTH":Health=n;break;
    case "ATK":Attack=n;break;
    case "DAMAGE":Damage=n;break;
    case "COST":Cost=n;break;
    case "ARMOR":Armor=n;break;
    case "DIVINE_SHIELD":Shield=n>0;break;
    case "TAUNT":Taunt=n>0;break;
    case "FROZEN":Frozen=n>0;break;
    case "VENOMOUS":Venom=n>0;break;
    case "POISONOUS":Poison=n>0;break;
    case "WINDFURY":DoubleHit=n>0;break;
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
 bool complete;
 string result="";
 // Only settlement tags, never the leaderboard from a recruiting frame.
 void FinishPlace(Entity? changed=null){
  if(game==null||!game.Closed||game.Truncated)return;
  if(result=="WON"&&complete){game.Placement=1;game.PlaceSource="胜利结算";return;}
  if(changed!=null&&changed==hero&&changed.Player==me&&changed.Rank is >=1 and <=8
    &&(complete||result=="LOST")&&(changed.Rank>1||result=="WON")){
   game.Placement=changed.Rank;game.PlaceSource="结算名次";return;
  }
  // Some versions only emit a defeated copy of our own hero. Require an
  // exact copy link, lethal damage, loss, graveyard and a completed game.
  if(!complete||result!="LOST"||game.Placement!=null||hero==null||hero.Zone!="GRAVEYARD")return;
  var fallen=heroes.LastOrDefault(x=>x.CopiedFrom==hero.Id&&x.Player==me&&x.Code==hero.Code
   &&x.Zone=="SETASIDE"&&x.LethalCopy&&x.Rank is >=2 and <=8);
  if(fallen!=null){game.Placement=fallen.Rank;game.PlaceSource="淘汰快照";}
 }
 readonly SortedDictionary<int,Piece>[] areas=[new(),new(),new()];
 readonly List<string> choiceList=[];
 string choiceId="",choiceSource="",sentId="",picked="";
 int pickedRound=-1;
 readonly HashSet<string> finishedChoices=[];
 static string ChoiceId(string text)=>text[3..].Split(' ',2)[0];
 void FinishChoice(string id){
  if(game==null||id==""||!game.Choosing||game.Choices.LastOrDefault()?.Id!=id)return;
  finishedChoices.Add(id);
  game.Choosing=false;game.WaitingForShop=true;
 }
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
  if(key=="PLAYER_LEADERBOARD_PLACE"&&game?.Closed==true)FinishPlace(e);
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
 // Some clients stop writing immediately after the last candidate. Only
 // accept a quiet block when no line is incomplete and a full poll elapsed.
 public bool FinishQuietChoice(){
  if(choiceTime==null||choiceList.Count<2)return false;
  CommitChoice(true);return true;
 }
 void CommitChoice(bool final){
  // A read can split even between two candidate lines. Wait for the end of
  // the block before publishing a billable choice.
  if(!final||game==null||choiceTime==null)return;
  if(choiceList.Count>0&&!finishedChoices.Contains(choiceId)){
   var c=new Choice(round,game.Frames.Count-1,choiceTime,[..choiceList]){
    Id=choiceId,Source=choiceSource,PreviousPick=pickedRound==round?picked:""
   };
   var last=game.Choices.LastOrDefault();
   if(last==null||last.Key!=c.Key)game.Choices.Add(c);
   else if(!last.Options.SequenceEqual(c.Options))game.Choices[^1]=c;
   game.Choosing=true;
  }
  choiceTime=null;choiceList.Clear();
 }
 public void Commit(bool final=true){
  CommitChoice(final);
  if(!final)Battle();
  if(stamp==null||game==null)return;
  if(provisional>=0&&provisional==game.Frames.Count-1)game.Frames.RemoveAt(provisional);
  provisional=-1;
  string time=stamp;if(final)stamp=null;
  if(areas.All(x=>x.Count==0))return;
  game.WaitingForShop=false;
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
   Commit();
   if(game.Choosing&&game.Choices.LastOrDefault() is {} choice)FinishChoice(choice.Id);
   game.Choosing=false;stamp=time;foreach(var a in areas)a.Clear();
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
  complete=false;result="";
  choiceList.Clear();finishedChoices.Clear();choiceId=choiceSource=sentId=picked="";pickedRound=-1;
  ClearFight();
 }
 void ClearFight(){
  combatants.Clear();contact.Clear();combatHero="";fighting=0;enemyEntered=combatStarted=false;
 }
 public void Read(string t){
  const string op="GameState.DebugPrintOptions() - ",power="GameState.DebugPrintPower() - ",choices="GameState.DebugPrintEntityChoices() - ";
  int i=t.IndexOf(op,StringComparison.Ordinal);
  if(i>=0){CommitChoice(true);Option(t[(i+op.Length)..].Trim(),t.Substring(2,8));return;}
  i=t.IndexOf(choices,StringComparison.Ordinal);
  if(i>=0&&game!=null&&bob!=null){
   var text=t[(i+choices.Length)..].Trim();
   if(text.StartsWith("id=")){
    Commit();choiceTime=t.Substring(2,8);choiceId=ChoiceId(text);choiceSource="";
    if(!finishedChoices.Contains(choiceId)&&game.Choices.LastOrDefault()?.Id!=choiceId){
     game.WaitingForShop=true;game.Choosing=false;
    }
   }
   else if(choiceTime!=null&&text.StartsWith("Source=")&&entity.Match(text) is {Success:true} source)
    choiceSource=source.Groups[4].Value;
   else if(choiceTime!=null&&text.StartsWith("Entities[")&&entity.Match(text) is {Success:true} pick)
    choiceList.Add(pick.Groups[4].Value);
   return;
  }
  if(stamp!=null||choiceTime!=null)Commit();
  const string sent="GameState.SendChoices() - ",confirmed="GameState.DebugPrintEntitiesChosen() - ";
  int sendAt=t.IndexOf(sent,StringComparison.Ordinal),confirmAt=t.IndexOf(confirmed,StringComparison.Ordinal);
  if(game!=null&&(sendAt>=0||confirmAt>=0)){
   var q0=t[(sendAt>=0?sendAt+sent.Length:confirmAt+confirmed.Length)..].Trim();
   if(q0.StartsWith("id=")){
    var id=ChoiceId(q0);if(sendAt>=0)sentId=id;
    FinishChoice(id);
   }else if(sendAt>=0&&q0.StartsWith("m_chosenEntities[")&&game.Choices.LastOrDefault() is {} c&&c.Id==sentId
     &&entity.Match(q0) is {Success:true} selection&&c.Options.Contains(selection.Groups[4].Value)){
    picked=selection.Groups[4].Value;pickedRound=c.Round;
   }
   return;
  }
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
   if(who=="GameEntity"&&key=="STATE"&&v=="COMPLETE"||who==owner&&key=="PLAYSTATE"&&v is "WON" or "LOST" or "TIED" or "CONCEDED"){
    if(key=="STATE")complete=true;else result=v;
    Battle();game.Closed=true;FinishPlace();
   }
   if(!int.TryParse(v,out var n))return;
   if(who=="GameEntity"&&key=="TURN"){
    if(n!=turn){Battle();ClearFight();game.WaitingForShop=n>0&&n%2==1;}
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
  if(!changed&&(pending.Length!=0||!Data.FinishQuietChoice()))return null;
  Data.Commit(false);
  return Data.Games.Where(x=>x.Frames.Count>0||x.Choices.Count>0).Select(x=>x.Snapshot()).ToList();
 }
}
