namespace Tavern;

record Target(string Code,string Why);
record CountedCard(string Code,int Mine,int Golden,int Shop,int Seen);

static class Strategy {
 // Each seat contributes at most one earlier observation. A historic board is not a pool subtraction.
 public static CountedCard[] Counts(MatchData g,Frame f){
  var past=g.Fights.Values.Where(x=>x.Round<f.Round&&x.Seat>0)
   .GroupBy(x=>x.Seat).Select(group=>group.MaxBy(x=>x.Round)!)
   .SelectMany(x=>x.Observed).ToArray();
  var my=f.Board.Concat(f.Hand).ToArray();
  var seen=my.Concat(f.Shop).Concat(past).Where(x=>Catalog.Find(x.Code).Minion)
   .GroupBy(x=>Catalog.Name(x)).Select(group=>{
    bool Same(Piece p)=>Catalog.Name(p)==group.Key;
    var regular=group.FirstOrDefault(p=>!Catalog.Find(p.Code).Golden)??group.First();
    return new CountedCard(regular.Code,my.Count(p=>Same(p)&&!Catalog.Find(p.Code).Golden),
      my.Count(p=>Same(p)&&Catalog.Find(p.Code).Golden),f.Shop.Count(Same),past.Count(Same));
   });
  return seen.OrderByDescending(x=>x.Mine>=2&&x.Shop>0).ThenByDescending(x=>x.Mine)
   .ThenByDescending(x=>x.Golden).ThenByDescending(x=>x.Shop).ThenByDescending(x=>x.Seen).ThenBy(x=>Catalog.Name(x.Code)).ToArray();
 }
 public static Target[] LookFor(Frame f,string race){
  if(string.IsNullOrWhiteSpace(race))return [];
  var held=f.Board.Concat(f.Hand).Select(p=>Catalog.Find(p.Code)).ToArray();
  bool Has(string text)=>held.Any(c=>c.Text.Contains(text));
  var candidates=Catalog.Pool.Where(x=>x.Value.Minion&&x.Value.IsRace(race)&&!x.Value.Golden).Select(x=>{
   var c=x.Value;int score=0;
   string why=c.Tier>f.Tier?"升本后再找":"同族补位";
   void Fit(bool trigger,int priority,string reason){
    if(trigger&&priority>score){score=priority;why=reason;}
   }
   int copies=held.Count(v=>!v.Golden&&v.Name==c.Name);
   Fit(copies==2,100,"可凑三连");Fit(copies==1,20,"可组成对子");
   Fit(c.Text.Contains("每当")||c.Text.Contains("回合结束")||c.Text.Contains("在你"),14,"持续成长");
   Fit(c.Text.Contains("获得")&&c.Text.Contains(Catalog.RaceName(race)),22,"同族增益");
   Fit(held.Any(v=>v.Type=="BATTLEGROUND_SPELL")&&c.Text.Contains("酒馆法术"),32,"配合手中法术");
   Fit(Has("上锁宝箱")&&c.Text.Contains("上锁宝箱"),34,"配合宝箱");
   Fit(Has("发现")&&c.Text.Contains("发现"),32,"配合发现");
   Fit(Has("召唤")&&(c.Text.Contains("复仇")||c.Text.Contains("召唤")),28,"配合召唤");
   Fit(Has("鲜血宝石")&&c.Text.Contains("鲜血宝石"),30,"配合鲜血宝石");
   Fit(Has("塑造法术")&&c.Text.Contains("塑造法术"),30,"配合塑造法术");
   if(c.Tier>f.Tier)score-=Math.Max(0,c.Tier-f.Tier-1)*3;
   return new{Code=x.Key,Card=c,Score=score,Reason=why};
  }).OrderByDescending(c=>c.Score).ThenByDescending(c=>c.Card.Tier).ToArray();
  var low=candidates.Where(x=>x.Card.Tier<=f.Tier).Take(2);
  var high=candidates.Where(x=>x.Card.Tier>f.Tier).Take(1);
  return low.Concat(high).Select(x=>new Target(x.Code,x.Reason)).ToArray();
 }
 public static string Compare(Piece[] mine,Piece[] seen){
  if(seen.Length==0||mine.Length==0)return "目前缺少可对比的公开场面。";
  int shields=seen.Count(c=>c.Shield);
  string s=shields>=2?"对面当时有多张圣盾，可先用低攻随从破盾。":
   seen.Any(c=>Catalog.Find(c.Code).Text is string t&&t.Contains("相邻")&&t.Contains("伤害")&&t.Contains("攻击"))?"对面曾有相邻伤害，把重要随从与嘲讽隔开。":
   seen.Any(c=>c.Taunt)?"优先检查先攻随从能否处理上次的嘲讽。":"对面当时没有明显的嘲讽保护，注意保护自己的成长核心。";
  var wall=seen.Where(x=>x.Taunt&&x.Health>0).OrderByDescending(x=>x.Health).FirstOrDefault();
  if(wall!=null){
   var attacker=mine.Where(x=>x.Attack>=wall.Health).OrderBy(x=>x.Attack).FirstOrDefault();
   if(wall.Shield)return s+"「"+Catalog.Name(wall)+"」带圣盾，先破盾再接高攻。";
   if(attacker!=null)return s+$"「{Catalog.Name(attacker)}」的 {attacker.Attack} 点攻击可覆盖「{Catalog.Name(wall)}」当时的 {wall.Health} 点生命。";
  }
  return s;
 }
}
