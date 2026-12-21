using Tavern;
using System.Text;
static class InsightTests {
 public static void Check(){
  int n=0;
  void Expect(bool yes,string label){if(!yes)throw new Exception("Insights: "+label);n++;}
  Piece Unit(int a,int h,int pos=1)=>new(pos,$"{a}-{h}-{pos}","BG35_814",a,h);
  var sim=new Combat();
  var strong=Unit(9,12);var small=Unit(1,1);var zero=Unit(0,4);
  Expect(sim.Estimate([strong],[small]) is {Win:Combat.Samples},"win");
  Expect(sim.Estimate([small],[strong]) is {Loss:Combat.Samples},"loss");
  Expect(sim.Estimate([zero],[zero]) is {Tie:Combat.Samples}&&sim.Estimate([small],[small]) is {Tie:Combat.Samples},"draws");
  Expect(sim.Estimate([small with {Shield=true}],[small]) is {Win:Combat.Samples},"divine shield");
  Expect(sim.Estimate([small with {Venom=true}],[strong]) is {Tie:Combat.Samples}&&
   sim.Estimate([small with {Venom=true}],[strong with {Shield=true}]) is {Loss:Combat.Samples},"venom vs shield");
  Expect(sim.Estimate([small with {Health=null}],[small])==null&&sim.Estimate([small,small],[small])==null&&
   sim.Estimate([small with {Pos=2}],[strong])==null&&sim.Estimate([],[strong])==null,"unknown, partial, no board");
  var first=Unit(10,2);var second=Unit(1,5,2);
  var mixed=sim.Estimate([first,second],[Unit(7,8),Unit(3,3,2)]);
  Expect(mixed!=null&&mixed.Total==Combat.Samples&&mixed==new Combat().Estimate([first,second],[Unit(7,8),Unit(3,3,2)]),"repeatable bounded sampling");
  var f=new Frame(4,2,3,"10:00:00",[small],[strong],[]){NextSeat=2};
  var game=new MatchData();
  game.Fights[4]=new(4,2,"",[small],[],true);
  Expect(sim.Evaluate(game,f).Source==null&&sim.Evaluate(game,f,true).Estimate!=null,"no future replay leaks");
  game.Fights[1]=new(1,2,"",[],[small],true);
  Expect(sim.Evaluate(game,f).Estimate==null,"observations are not a lineup");
  game.Fights[2]=new(2,2,"",[small with {Shield=true}],[],true);
  var before=sim.Evaluate(game,f);
  Expect(before.Historical&&before.Source?.Round==2&&before.Warning.Contains("圣盾")&&before.Note.Contains("第 2 回合"),"source and danger warning");
  var m=new MatchData{Closed=true};
  for(int r=1;r<=6;r++)m.Frames.Add(f with {Round=r,Gold=r==4?3:0,Armor=0,Life=r<=3?30:20,Hand=r==5?[small]:[]});
  var review=Debrief.Analyze(m);
  Expect(review.Score==80&&review.GoldFlags==1&&review.SpaceFlags==1&&review.LossFlags==1,"transparent score and turn evidence");
  m.Buys.Add(new(3,"X",true));m.Buys.Add(new(4,"Y",true));
  Expect(Debrief.Analyze(m).Score==90,"purchase after snapshot cancels currency and space inferences");
  m.Truncated=true;Expect(Debrief.Analyze(m).Score==null,"truncated match excluded");m.Truncated=false;
  var race=Catalog.Pool.First(x=>x.Value.Minion&&x.Value.IsRace("BEAST")&&!x.Value.Golden&&x.Value.Races=="BEAST").Key;
  Piece[] beasts=[small with {Code=race},small with {Code=race,Pos=2},small with {Code=race,Pos=3}];
  Expect(Pivot.Line(beasts)=="野兽"&&Pivot.Plan(f with {Life=8,Board=beasts}).Direction.Contains("保血"),"dominant line and avoid risky pivot");
  var now=DateTime.Now;
  Expect(Archive.StartTime(now.Date.AddMinutes(30),"23:59:55")==now.Date.AddSeconds(-5),"midnight match uses original start time");
  MatchIndex Record(int k,int? p)=>new($"{k}",now.AddMinutes(-k),"",10,100,20,false,true){Place=p,Score=80,Line="野兽",GoldFlags=1};
  MatchIndex[] rows=[Record(1,1),Record(2,4),Record(3,7),Record(4,null),Record(5,1) with {Cut=true},Record(6,1) with {Ended=false},Record(1,1)];
  var stats=Career.Create(rows);
  Expect(stats.Total is {N:3,Tops:2,Wins:1,Mean:4}&&stats.Excluded==3&&stats.Lines.Single().N==3,"career excludes duplicates, unconfirmed and incomplete results");
  Expect(mixed!.WinPct+mixed.TiePct+mixed.LossPct==100,"displayed chances add to 100");
  var habits=Habits.From(rows,default,now,"1");
  Expect(habits is {Count:3}&&habits.Tip.Contains("金币")&&Habits.From(rows,now.AddMinutes(-2),now,null)==null&&
   Habits.From(rows,default,now.AddMinutes(-3),null)==null,"habits omit current game, stale and future rows");
  var longText=new string('中',590);
  Expect(Habits.Append(longText,habits)==longText&&Habits.Append("ask",null)=="ask"&&
         Encoding.UTF8.GetByteCount(Habits.Append(new string('问',450),habits))<=1800,"manual question wire budget");
  var cue=new VoiceCue();
  Expect(cue.Take(false,true,"1","测试")==null&&cue.Take(true,false,"1","测试")==null&&
   cue.Take(true,true,"1","先补一张随从。然后升级。")=="先补一张随从。"&&cue.Take(true,true,"1","重复")==null&&
   cue.Take(true,true,"2","<skip>第二条")=="skip第二条","speech disabled, replay, dedup, markup and length");
  Console.WriteLine($"{n} insight checks passed");
 }
 public static void Inspect(MatchData g){
  var sim=new Combat();int total=0,done=0,past=0;
  foreach(var group in g.Frames.GroupBy(x=>x.Round)){
   var f=group.Last();
   if(sim.Evaluate(g,f).Estimate!=null)past++;
   if(!g.Fights.TryGetValue(f.Round,out var hit)||!hit.Started||hit.Lineup.Length==0)continue;
   total++;
   if(sim.Evaluate(g,f,true) is {Historical:false,Estimate:not null})done++;
  }
  var log=Debrief.Analyze(g);
  Console.WriteLine($"insights: closed={g.Closed}, cut={g.Truncated}, place={g.Placement} {g.PlaceSource}, score={log.Score}, flags={log.Events.Length}, actual combat models={done}/{total}, prior opponents={past}, tribe={log.Line}");
 }
}
