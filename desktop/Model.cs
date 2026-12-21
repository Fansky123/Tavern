using System.IO;
using System.Text.Json;

namespace Tavern;

// Only public board data crosses the reader boundary. No account or player names.
record Piece(int Pos,string Id,string Code,int? Attack=null,int? Health=null,int? Cost=null,
             bool Shield=false,bool Taunt=false,bool Frozen=false){
 public bool Venom {get;init;}
 public bool Poison {get;init;}
 public bool DoubleHit {get;init;}
}
record Rival(int Seat,string Code,int? Tier,int? Life,int? Armor,int? Rank,int Triples,bool Out);
record Frame(int Round,int Tier,int? Gold,string Time,Piece[] Shop,Piece[] Board,Piece[] Hand){
 public int? LevelCost {get;init;}
 public int? RollCost {get;init;}
 public int? Life {get;init;}
 public int? Armor {get;init;}
 public int? Rank {get;init;}
 public int Triples {get;init;}
 public int NextSeat {get;init;}
 public bool Alternate {get;init;}
 public Rival[] Rivals {get;init;}=[];
 public Rival? Next=>Rivals.FirstOrDefault(x=>x.Seat==NextSeat);
}
record Purchase(int Frame,string Code,bool Matched);
record Choice(int Round,int After,string Time,string[] Options){
 public string Id {get;init;}="";
 public string Source {get;init;}="";
 public string PreviousPick {get;init;}="";
 [System.Text.Json.Serialization.JsonIgnore]
 public bool Heroes=>Round==0&&After<0;
 [System.Text.Json.Serialization.JsonIgnore]
 public string Kind=>Heroes?"选择英雄":
  Source.StartsWith("TB_BaconShop_Triples",StringComparison.Ordinal)?"三连发现":
  Source=="BG34_BlackMarket"||Options.Any(x=>Catalog.Name(x).StartsWith("时空扭曲",StringComparison.Ordinal))?"时空扭曲":"发现选牌";
 [System.Text.Json.Serialization.JsonIgnore]
 public string Key=>Id!=""?Id:$"{Round}/{After}/{Time}/{string.Join(',',Options)}";
 public Frame Context(Frame? last){
  // The API numbers turns from one. Hero selection precedes turn one.
  if(Heroes)return new Frame(1,1,null,Time,[],[],[]);
  if(last==null)throw new InvalidOperationException("缺少选牌前的阵容");
  if(last.Round==Round)return last with{Time=Time,Shop=[]};
  // A new turn can begin in a choice dialog, before the first shop snapshot.
  // Only carry forward the known lineup. Do not reuse last turn's economy.
  return new Frame(Round,last.Tier,null,Time,[],last.Board,last.Hand){Triples=last.Triples};
 }
}
record Fight(int Round,int Seat,string Hero,Piece[] Lineup,Piece[] Seen,bool Started){
 public Piece[] Observed=>Lineup.Length>0?Lineup:Seen;
}
class MatchData {
 public List<Frame> Frames {get;set;}=[];
 public List<Purchase> Buys {get;set;}=[];
 public Dictionary<int,Fight> Fights {get;set;}=[];
 public List<Choice> Choices {get;set;}=[];
 public string Hero {get;set;}="";
 public string Start {get;set;}="";
 public int Sequence {get;set;}
 public bool Closed {get;set;}
 public int? Placement {get;set;}
 public string PlaceSource {get;set;}="";
 public bool Truncated {get;set;}
 public bool InCombat {get;set;}
 public bool Choosing {get;set;}
 public bool WaitingForShop {get;set;}
 public MatchData Snapshot()=>new(){
  Frames=[..Frames],Buys=[..Buys],Fights=new(Fights),Choices=[..Choices],Hero=Hero,Start=Start,
  Sequence=Sequence,Closed=Closed,Placement=Placement,PlaceSource=PlaceSource,Truncated=Truncated,InCombat=InCombat,Choosing=Choosing,WaitingForShop=WaitingForShop
 };
 public Fight? Encounter(int seat,int before)=>seat==0?null:Fights.Values
  .Where(x=>x.Seat==seat&&x.Round<before&&x.Observed.Length>0).MaxBy(x=>x.Round);
}
record Card(string Name,string Text,bool Golden,string Type,int Tier,string Race,int? Attack=null,int? Health=null,
            int? Cost=null,string Races="",bool Pool=false,string Art="",string Artist="",string Power=""){
 public bool Minion=>Type=="MINION";
 [System.Text.Json.Serialization.JsonIgnore]
 public string Kind=>Type switch{
  "MINION"=>Races.Length==0?"中立":string.Join("/",Races.Split('/').Select(Catalog.RaceName)),
  "BATTLEGROUND_SPELL"=>"酒馆法术","HERO"=>"英雄","HERO_POWER"=>"英雄技能","SPELL"=>"法术",
  "BATTLEGROUND_TRINKET"=>"饰品",_=>"特殊牌"};
 public bool IsRace(string race)=>Races.Split('/').Contains(race);
}
static class Catalog {
 static readonly Dictionary<string,Card> all=JsonSerializer.Deserialize<Dictionary<string,Card>>(
  typeof(Catalog).Assembly.GetManifestResourceStream("Tavern.cards.json")!)!;
 public static readonly Dictionary<string,string> Races=new(){
  ["BEAST"]="野兽",["DEMON"]="恶魔",["DRAGON"]="龙",["ELEMENTAL"]="元素",["MECHANICAL"]="机械",
  ["MURLOC"]="鱼人",["NAGA"]="纳迦",["PIRATE"]="海盗",["QUILBOAR"]="野猪人",["UNDEAD"]="亡灵",
  ["ALL"]="全部种族",["ABERRATION"]="畸变",["DRAENEI"]="德莱尼"};
 public static string RaceName(string race)=>Races.GetValueOrDefault(race,race);
 public static Card Find(string id)=>all.GetValueOrDefault(id)??new(string.IsNullOrEmpty(id)?"未知卡牌":id,"本地卡库尚无对应文本",false,"",0,"");
 public static string Name(string id)=>Find(id).Name;
 public static string Name(Piece card)=>Name(card.Code);
 public static IEnumerable<KeyValuePair<string,Card>> Pool=>all.Where(x=>x.Value.Pool);
 public static string List(IEnumerable<Piece> cards)=>string.Join("、",cards.Select(Name));
 public static string Stats(Piece p){
  var c=Find(p.Code);
  return c.Minion?$"{p.Attack??c.Attack}/{p.Health??c.Health}":c.Kind;
 }
}
