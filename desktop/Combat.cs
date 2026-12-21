namespace Tavern;

record Odds(int Win,int Tie,int Loss){
 public int Total=>Win+Tie+Loss;
 public int WinPct=>(int)Math.Round(100d*Win/Total);
 public int TiePct=>(int)Math.Round(100d*(Win+Tie)/Total)-WinPct;
 public int LossPct=>100-WinPct-TiePct;
 public string Summary=>$"胜 {WinPct}%   平 {TiePct}%   负 {LossPct}%";
}
record Threat(Fight? Source,bool Historical,string Warning,Odds? Estimate,string Note){
 public string Label=>Source==null?"暂无交手记录":Historical?$"上次交手 · 第 {Source.Round} 回合":"本轮开战记录";
 public const string Limits="仅按公开攻血、嘲讽、圣盾、风怒和毒性模拟。未计召唤、亡语、复生和英雄技能等效果，不代表实际胜率。";
}

// A bounded local experiment. Never replace a missing buffed stat by a card's
// base stat or take a unit seen during an attack as part of the starting board.
sealed class Combat {
 public const int Samples=800;
 struct Unit(Piece p){
  public int Attack=p.Attack!.Value,Health=p.Health!.Value;
  public bool Shield=p.Shield,Taunt=p.Taunt,Venom=p.Venom,Poison=p.Poison,Wind=p.DoubleHit;
 }
 static bool Complete(Piece[] cards)=>cards.Length is >0 and <=7&&
  cards.Select(x=>x.Pos).Order().SequenceEqual(Enumerable.Range(1,cards.Length))&&
  cards.All(x=>x.Attack is >=0&&x.Health is >0&&x.Code.Length>0);
 static int Attacker(Span<Unit> row,ref int next){
  for(int i=0;i<row.Length;i++){
   int slot=next;next=(next+1)%row.Length;
   if(row[slot].Health>0&&row[slot].Attack>0)return slot;
  }
  return -1;
 }
 static int Target(Span<Unit> row,Random random){
  int pick=-1,count=0;bool taunt=false;
  for(int i=0;i<row.Length;i++){
   ref var x=ref row[i];
   if(x.Health<=0||taunt&&!x.Taunt)continue;
   if(!taunt&&x.Taunt){taunt=true;count=0;}
   if(random.Next(++count)==0)pick=i;
  }
  return pick;
 }
 static void Damage(ref Unit from,ref Unit to){
  if(from.Attack==0)return;
  if(to.Shield){to.Shield=false;return;}
  if(from.Poison||from.Venom){to.Health=0;from.Venom=false;return;}
  to.Health-=from.Attack;
 }
 static int Battle(ReadOnlySpan<Unit> a,ReadOnlySpan<Unit> b,Random random){
  Span<Unit> left=stackalloc Unit[a.Length],right=stackalloc Unit[b.Length];
  a.CopyTo(left);b.CopyTo(right);
  int l=a.Length,r=b.Length,i=0,j=0,passes=0;
  bool ours=l>r||l==r&&random.Next(2)==0;
  // Every successful hit removes a shield or HP. Bound even malicious
  // replay values; unresolved combat is not reported as a draw.
  for(int turn=0;turn<256;turn++){
   if(l==0||r==0)return l==0?r==0?0:-1:1;
   var allies=ours?left:right;var enemies=ours?right:left;
   int at=ours?Attacker(allies,ref i):Attacker(allies,ref j);
   if(at<0){
    if(++passes==2)return 0;
   }else{
    passes=0;ref Unit source=ref allies[at];
    for(int swing=0;swing<(source.Wind?2:1)&&source.Health>0;swing++){
     int k=Target(enemies,random);
     if(k<0)break;
     ref Unit enemy=ref enemies[k];
     Damage(ref source,ref enemy);Damage(ref enemy,ref source);
     if(source.Health<=0){if(ours)l--;else r--;}
     if(enemy.Health<=0){if(ours)r--;else l--;}
    }
   }
   ours=!ours;
  }
  return -2;
 }
 Piece[]? previousA,previousB;
 Odds? last;
 public Odds? Estimate(Piece[] mine,Piece[] enemy){
  if(!Complete(mine)||!Complete(enemy))return null;
  if(previousA!=null&&previousB!=null&&mine.SequenceEqual(previousA)&&enemy.SequenceEqual(previousB))return last;
  var a=mine.OrderBy(x=>x.Pos).Select(x=>new Unit(x)).ToArray();
  var b=enemy.OrderBy(x=>x.Pos).Select(x=>new Unit(x)).ToArray();
  var rng=new Random(75491);
  int w=0,t=0,d=0;
  for(int n=0;n<Samples;n++){
   switch(Battle(a,b,rng)){
    case 1:w++;break;
    case -1:d++;break;
    case 0:t++;break;
    default:return null;
   }
  }
  previousA=[..mine];previousB=[..enemy];last=new(w,t,d);
  return last;
 }
 public Threat Evaluate(MatchData g,Frame f,bool opening=false,int seat=0){
  int target=seat>0?seat:f.NextSeat;
  Fight? actual=opening?g.Fights.GetValueOrDefault(f.Round):null;
  bool past=actual==null||!actual.Started||seat>0&&actual.Seat!=seat;
  var hit=past?g.Encounter(target,f.Round):actual;
  if(hit==null)return new(null,true,"首次交手时，开战后再查看公开阵容。",null,"等待双方开战阵容。");
  var units=hit.Observed;
  string warning=Warning(units,f.Board);
  if(!hit.Started||hit.Lineup.Length==0)return new(hit,past,warning,null,"只记录到部分随从，暂不估算。");
  var odds=Estimate(f.Board,hit.Lineup);
  string note=odds==null?"阵容、攻血不全或超出模拟范围，暂不估算。":
      (past?$"假设对方自第 {hit.Round} 回合后未换阵。":"我方按最后一次招募快照。")+$"本机模拟 {odds.Total} 次。";
  return new(hit,past,warning,odds,note);
 }
 static string Warning(Piece[] enemy,Piece[] mine){
  if(enemy.Length==0)return "对方的阵容尚未记录。";
  var cleave=enemy.FirstOrDefault(x=>{
   var text=Catalog.Find(x.Code).Text;
   return (text.Contains("相邻")||text.Contains("邻近"))&&text.Contains("伤害")&&text.Contains("攻击");
  });
  if(cleave!=null)return $"{Catalog.Name(cleave)} 可能波及相邻随从，把嘲讽放在边缘，核心与它隔开。";
  var shield=enemy.FirstOrDefault(x=>x.Shield&&x.Taunt)??enemy.FirstOrDefault(x=>x.Shield);
  if(shield!=null){
   var chip=mine.Where(x=>x.Attack>0&&!x.Venom&&!x.Poison).MinBy(x=>x.Attack);
   return $"{Catalog.Name(shield)} 带圣盾，"+(chip!=null?$"可让{Catalog.Name(chip)}靠前破盾，后接高攻。":"先用低攻随从尝试破盾。");
  }
  if(enemy.Any(x=>x.Venom||x.Poison))return "见过毒性随从，把低价值嘲讽与主力错开，保护高血量核心。";
  return Strategy.Compare(mine,enemy);
 }
}
