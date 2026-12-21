using System.Text;
namespace Tavern;

record Pivot(string Direction,string Lead,string Action,string Watch,string Prompt){
 static IEnumerable<string> Tribes(Piece p)=>Catalog.Find(p.Code).Races.Split('/').Where(x=>x!="ALL"&&Catalog.Races.ContainsKey(x));
 static Dictionary<string,int> Counts(IEnumerable<Piece> list)=>list.Where(x=>Catalog.Find(x.Code).Minion)
   .SelectMany(Tribes).GroupBy(x=>x).ToDictionary(g=>g.Key,g=>g.Count());
 public static string Line(Piece[] board){
  var counts=Counts(board).OrderByDescending(x=>x.Value).ToArray();
  if(board.Length==0)return "";
  if(counts.Length==0||counts[0].Value<3||counts[0].Value==counts.ElementAtOrDefault(1).Value)return "混合";
  return Catalog.RaceName(counts[0].Key);
 }
 public static Pivot Plan(Frame f){
  var board=Counts(f.Board);var hand=Counts(f.Hand);var shop=Counts(f.Shop);
  var source=Line(f.Board);
  bool Growth(Piece p){
   var text=Catalog.Find(p.Code).Text;
   return text.Contains("每当")||text.Contains("回合结束")||text.Contains("永久")||text.Contains("在你")&&text.Contains("获得");
  }
  // The shop is only a signal, never a reason to sell a working board by itself.
  var leaders=board.Keys.Concat(hand.Keys).Concat(shop.Keys).Distinct().Select(k=>{
   int own=board.GetValueOrDefault(k),reserve=hand.GetValueOrDefault(k),now=shop.GetValueOrDefault(k);
   var target=f.Hand.Concat(f.Shop).Where(x=>Tribes(x).Contains(k)).OrderByDescending(Growth).ThenByDescending(x=>Catalog.Find(x.Code).Tier).FirstOrDefault();
   int value=2*own+2*reserve+Math.Min(2,now)+(target!=null&&Growth(target)?3:0);
   return new {Race=k,Own=own,Reserve=reserve,Now=now,Target=target,Value=value};
  }).OrderByDescending(x=>x.Value).ThenByDescending(x=>x.Own).ToArray();
  var current=leaders.FirstOrDefault(x=>Catalog.RaceName(x.Race)==source);
  var candidate=leaders.FirstOrDefault(x=>x!=current&&x.Target!=null&&x.Own+x.Reserve>=1&&x.Value>=5);
  bool risk=f.Life.HasValue&&f.Life+(f.Armor??0)<=12;
  bool commit=!risk&&candidate!=null&&candidate.Value>=(current?.Value??3)+2&&Growth(candidate.Target!);
  var pick=commit?candidate:current??leaders.FirstOrDefault(x=>x.Own+x.Reserve>0);
  string direction=pick==null?"先稳场":Catalog.RaceName(pick.Race);
  string title=risk?"先保血，暂缓转型":commit?(current!=null?$"{source} → {direction}":$"试走{direction}"):
    current!=null?$"保留{source}主力":"留好过渡牌";
  string lead=pick==null?"缺少同族或成长信号，先补场面。":
   $"{direction}   场上 {pick.Own}  ·  手牌 {pick.Reserve}  ·  商店 {pick.Now}";
  string move;
  if(risk)move="优先补即时攻血，别为了找核心连续刷新。嘲讽与成长核心隔开。";
  else if(pick?.Target is {} key){
   var from=f.Hand.Contains(key)?"手中":"商店";
   string buy=from=="手中"?"先比较手里的牌，":f.Gold is null or <3?"先核对费用，买不起就比较冻结的代价。":"确认价格和剩余金币后再考虑，";
   move=$"关注{from}的「{Catalog.Name(key)}」。"+buy+(commit?"留住原有战力，先换一个过渡位，见到第二张配合牌再继续。":"保留最大的即战力，先补空位或替换收益最低的过渡牌。");
  }else move="当前没有合适的转型起点。保留已有成长和对子，先强化场上最弱的一格。";
  string watch=commit?"下轮没补到配合牌就停，别一次卖掉原有体系。":
   candidate?.Target is {} other&&candidate!=pick?$"备选{Catalog.RaceName(candidate.Race)}。见到「{Catalog.Name(other)}」的配合牌再评估。":
   "等到手里有能持续成长的牌、场上也有配合再转。";
  string prompt=$"请判断第{f.Round}回合是否转型。当前{(source==""?"还没成型":source)}，本机提示「{title}」，{lead}。请独立比较留阵和转型，点名先留谁、先换谁、商店买或冻哪张，列出金币、下一轮接什么和何时停止转型。不要编造未知牌或费用。";
  return new(title,lead,move,watch,prompt);
 }
}

record ReviewEvent(int Round,int Frame,string Tag,string Evidence,string Advice);
record Debrief(int? Score,int Rounds,int GoldFlags,int SpaceFlags,int LossFlags,ReviewEvent[] Events,string Line,string Prompt){
 public const string Rule="节奏参考分从 100 起算。关键回合末至少 3 金未用每次减 5（最多 25），场上有空位且手中有随从每次减 5（最多 25），两轮间生命和护甲合计减少至少 8 每次减 10（最多 30）。三连线索不扣分。";
 public static Debrief Analyze(MatchData g){
  var rounds=g.Frames.Select((f,i)=>(f,i)).GroupBy(x=>x.f.Round).OrderBy(x=>x.Key).ToArray();
  var buys=g.Buys.ToLookup(x=>x.Frame);
  var issues=new List<ReviewEvent>();
  int coins=0,space=0,loss=0,observed=0;
  for(int j=0;j<rounds.Length;j++){
   var group=rounds[j];var (end,last)=group.Last();int r=end.Round;
   bool battle=g.Fights.TryGetValue(r,out var fought)&&fought.Started;
   var next=j+1<rounds.Length&&rounds[j+1].Key==r+1?rounds[j+1].First().f:null;
   if(r<1||!battle&&next==null)continue;
   observed++;
   if(next!=null&&end.Life.HasValue&&next.Life.HasValue&&end.Armor.HasValue&&next.Armor.HasValue){
    long drop=(long)end.Life.Value+end.Armor.Value-next.Life.Value-next.Armor.Value;
    if(drop>=8){
     var rival=fought!=null&&Catalog.Find(fought.Hero).Type=="HERO"?"遇到"+Catalog.Name(fought.Hero)+"后，":"到下一轮，";
     string check=group.First().f.Tier<end.Tier?$"本轮升到 {end.Tier} 本，比较延后升本能否补强战队。":
       fought?.Lineup.Any(x=>x.Shield)==true?"开战时对方有圣盾，回看首攻能否先破盾。":
       fought?.Lineup.Any(x=>x.Taunt)==true?"回看最左侧的随从能否越过对方嘲讽，保护后排核心。":
       end.Board.Length<7?"回看战队空位，当时能否先下手中随从。":"回看这轮的站位与购买顺序，比较补即时战力的方案。";
     issues.Add(new(r,last,"掉血",$"{rival}生命和护甲合计少了 {drop} 点。",check));loss++;
    }
   }
   // A logged purchase after the last snapshot invalidates it as evidence of
   // leftover gold/slots. Do not infer outcomes from a special shop.
   if(r>=3&&!end.Alternate&&!buys[last].Any()){
    if(end.Gold is >=3 and <=100){
     issues.Add(new(r,last,"金币",$"末次招募快照仍有 {end.Gold} 金。","核对是否来得及补战力或升本，保留资源也可能是主动选择。"));coins++;
    }
    if(r>=5&&end.Board.Length<7&&end.Hand.FirstOrDefault(x=>Catalog.Find(x.Code).Minion) is {} benched){
     issues.Add(new(r,last,"空位",$"场上 {end.Board.Length}/7，手中有「{Catalog.Name(benched)}」。","检查是否可以先补场面，需要留召唤空间时例外。"));space++;
    }
   }
   var bought=group.SelectMany(x=>buys[x.i]).Where(x=>x.Matched).Select(x=>Catalog.Name(x.Code)).ToHashSet();
   foreach(var (f,i) in group){
    if(f.Gold is null or <3||f.Alternate||!buys[i].Any(x=>x.Matched))continue;
    var possible=f.Shop.FirstOrDefault(p=>Catalog.Find(p.Code) is {Minion:true,Golden:false}&&!bought.Contains(Catalog.Name(p))&&
       f.Board.Concat(f.Hand).Count(x=>!Catalog.Find(x.Code).Golden&&Catalog.Name(x)==Catalog.Name(p))==2);
    if(possible==null)continue;
    issues.Add(new(r,i,"三连",$"购买前可见「{Catalog.Name(possible)}」和已有对子。","对照实际花费，复查拿第三张是否比当时的选择更好。"));break;
   }
  }
  int? score=g.Closed&&!g.Truncated&&observed>=3&&g.Frames.Count>0?
    100-Math.Min(25,coins*5)-Math.Min(25,space*5)-Math.Min(30,loss*10):null;
  string line=g.Frames.Count>0?Pivot.Line(g.Frames[^1].Board):"";
  var sorted=issues.OrderBy(x=>x.Tag=="掉血"?0:x.Tag=="三连"?1:2).ThenByDescending(x=>x.Round).ToArray();
  var evidence=sorted.DistinctBy(x=>x.Tag).Concat(sorted).Distinct().ToArray();
  var facts=new StringBuilder();
  foreach(var x in evidence.Take(4)){
   var buysThere=g.Buys.Where(b=>b.Matched&&b.Frame>=0&&b.Frame<g.Frames.Count&&g.Frames[b.Frame].Round==x.Round)
     .Take(2).Select(b=>Catalog.Name(b.Code));
   string names=string.Join("、",buysThere);
   string item=$"第{x.Round}轮"+(names==""?"":"买过"+names+"，")+x.Evidence;
   if(facts.Length+item.Length<=195)facts.Append(item);
  }
  var route=string.Join("、",rounds.Select(x=>x.Last().f).Where(x=>x.Tier>0).GroupBy(x=>x.Tier).Take(6).Select(x=>$"第{x.First().Round}轮见{x.Key}本"));
  var summary=$"赛后复盘，{(g.Placement is >=1 and <=8?$"第{g.Placement}名":"未确认名次")}，{observed}轮可核对，末阵{(line!=""?line:"未知")}。{route}。{facts}"+
   "请按100分独立评分，指出最重要的回合、错过的机会、替代操作和下一局练习。末次快照未必是最终操作，区分推测和事实。";
  return new(score,observed,coins,space,loss,evidence,line,summary);
 }
}

record Standing(string Name,int N,int Wins,int Tops,double Mean){
 public string WinRate=>N==0?"—":$"{100d*Wins/N:0.#}%";
 public string TopRate=>N==0?"—":$"{100d*Tops/N:0.#}%";
 public string Average=>N==0?"—":$"{Mean:0.00}";
 public static Standing For(string name,IEnumerable<MatchIndex> source){
  var rows=source.Select(x=>x.Place!.Value).ToArray();
  return new(name,rows.Length,rows.Count(x=>x==1),rows.Count(x=>x<=4),rows.Length>0?rows.Average():0);
 }
}
record Career(Standing Total,Standing[] Heroes,Standing[] Lines,int Excluded){
 public static Career Create(IEnumerable<MatchIndex> history){
  var all=history.DistinctBy(x=>x.Id).ToArray();
  var rows=all.Where(x=>x.Ended&&!x.Cut&&x.Place is >=1 and <=8).ToArray();
  Standing[] Groups(Func<MatchIndex,string> split)=>rows.GroupBy(split).Where(g=>g.Key!="")
   .Select(g=>Standing.For(g.Key,g)).OrderByDescending(x=>x.N).ThenBy(x=>x.Mean).ThenBy(x=>x.Name).ToArray();
  return new(Standing.For("全部",rows),Groups(x=>x.Hero==""?"":Catalog.Name(x.Hero)),Groups(x=>x.Line),all.Length-rows.Length);
 }
}
record Habits(int Count,string Text,string Tip){
 public static Habits? From(IEnumerable<MatchIndex> history,DateTime after,DateTime before,string? exclude){
  var rows=history.Where(x=>x.Id!=exclude&&x.Ended&&!x.Cut&&x.Score!=null&&(x.Started??x.When)>after&&(x.Started??x.When)<before)
   .OrderByDescending(x=>x.Started??x.When).DistinctBy(x=>x.Id).Take(30).ToArray();
  if(rows.Length<3)return null;
  int gold=rows.Count(x=>x.GoldFlags>0),space=rows.Count(x=>x.SpaceFlags>0),loss=rows.Count(x=>x.LossFlags>0);
  string tip=loss>0&&loss>=Math.Max(gold,space)?"升本前先看对手，血量吃紧时补即战力。":
    gold>0&&gold>=space?"回合末提前检查金币，用完前先决定是否要冻结。":
    space>0?"进战斗前检查空位，留召唤位置时再保留手牌。":"节奏较稳，下一步练习根据对手调整站位。";
  return new(rows.Length,$"近 {rows.Length} 局，{gold} 局出现末次快照余金，{space} 局留随从空位，{loss} 局单轮损失至少 8 点生命或护甲。",tip);
 }
 public static string Append(string question,Habits? data){
  if(data==null)return question;
  string enriched=question+"\n本机历史（仅作参考）："+data.Text+data.Tip;
  return Encoding.UTF8.GetByteCount(enriched)<=1800?enriched:question;
 }
}
