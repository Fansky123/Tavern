using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static Tavern.Ui;
namespace Tavern;
public partial class MainWindow {
 static string Num(int? x)=>x?.ToString()??"—";
 void RenderTable(){
  if(game==null||frame==null)return;
  var f=VisibleFrame;
  HeroName.Text=Catalog.Name(game.Hero);HeroName.ToolTip=HeroName.Text;
  HeroImage.Content=Portrait(game.Hero,70,true);
  HeroImage.ToolTip=Catalog.Find(game.Hero).Power;HeroImage.Cursor=Cursors.Hand;
  Vitals.Children.Clear();
  void Vital(string icon,int? value,string title){
   var a=Horizontal(Sigil(icon,21),One(" "+Num(value),14,Cream,true));a.ToolTip=title;a.Margin=new(0,0,12,0);Vitals.Children.Add(a);
  }
  Vital("life",f.Life,"生命值");Vital("armor",f.Armor,"护甲");
  if(f.Rank!=null)Vitals.Children.Add(One($"第 {f.Rank} 名",13,Soft));
  Economy.Children.Clear();
  void Money(string asset,string text,string sub){
   var icon=Sigil(asset,33);icon.Margin=new(0,0,7,0);
   var line=Vertical(One(text,17,Honey,true),One(sub,12.5,Cream));var k=Horizontal(icon,line);k.Margin=new(7,0,11,0);
   Economy.Children.Add(k);
  }
  Money("tier",$"{f.Tier} 本",f.Tier>=6?"常规满本":f.LevelCost==null?"升本费未知":$"升本 {f.LevelCost} 金");
  if(pendingOptions!=null)Money("coin",pendingOptions.Kind,"候选 "+pendingOptions.Options.Length+" 项");
  else Money("coin",f.Alternate?"特殊酒馆":$"约 {Num(f.Gold)} 金",f.RollCost==null?"刷新费未知":$"刷新 {f.RollCost} 金");
  string other=f.Next==null?"尚未公布":Catalog.Name(f.Next.Code);
  var sub=Vertical(One(f.Next?.Out==true?"下轮对手 · 残影":"下轮对手",12.5,"#DCC2A0"),One(other,15,Cream,true,120));
  sub.Margin=new(0,0,9,0);var right=Horizontal(sub,Portrait(f.Next?.Code??"",52));MatchNext.Content=right;
  MatchNext.ToolTip=other+"，点击查看上次交手";MatchNext.IsEnabled=f.Next!=null;
  UpdateRows();
 }
 void UpdateRows(){
  if(frame==null)return;
  var f=VisibleFrame;
  var candidate=plan?.Picks.FirstOrDefault();
  bool canPick=candidate!=null&&candidate.Score>=0&&candidate.Cost<=f.Gold&&f.Hand.Length<10&&!f.Alternate;
  bool choose=pendingOptions!=null;
  void Row(Grid host,string name,Piece[] items,string right,string empty,bool shop=false,bool hand=false){
   host.Children.Clear();
   var grid=new Grid();
   grid.RowDefinitions.Add(new(){Height=new GridLength(hand?29:32)});
   grid.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
   var edge=new Grid{Margin=new(1,3,1,0)};
   edge.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
   edge.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
   edge.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
   var label=Horizontal(Glyph(shop?"\uE719":hand?"\uE8C8":"\uE7FC",16,Honey),TitleText(" "+name,20));
   var line=Divider(0,0,"#AE93633D");line.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(line,1);line.Margin=new(12,2,12,0);
   var count=One(right,13.5,Cream);Grid.SetColumn(count,2);
   edge.Children.Add(label);edge.Children.Add(line);edge.Children.Add(count);grid.Children.Add(edge);
   var row=Horizontal();row.HorizontalAlignment=HorizontalAlignment.Center;
   for(int i=0;i<items.Length;i++){
    int j=i;var p=items[i];
    bool best=shop&&(choose?plan?.Choices.FirstOrDefault()?.Index==j:canPick&&candidate?.Index==j);
    string? marker=null;
    if(shop&&!choose&&plan?.Picks.FirstOrDefault(x=>x.Index==j) is Pick pick&&pick.Label is "三连" or "冻三连" or "凑对")marker=pick.Label;
    var card=Token(p,()=>Inspect(p),hand,best,marker);
    row.Children.Add(card);
   }
   if(items.Length==0){
    var text=One(empty,15,Soft);text.HorizontalAlignment=HorizontalAlignment.Center;Grid.SetRow(text,1);grid.Children.Add(text);
   }else{
    var box=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=row,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    Grid.SetRow(box,1);grid.Children.Add(box);
   }
   host.Children.Add(grid);
  }
  var shop=choose?pendingOptions!.Options.Select((id,i)=>new Piece(i+1,"",id)).ToArray():f.Shop;
  var extras=f.Shop.Where(x=>!Catalog.Find(x.Code).Minion).ToArray();
  string kind=extras.All(x=>Catalog.Find(x.Code).Type=="BATTLEGROUND_SPELL")?"法术":"其他牌";
  Row(RowShop,pendingOptions?.Kind??"鲍勃的酒馆",shop,choose?"按日志顺序":$"{f.Shop.Length-extras.Length} 个随从    {extras.Length} 张{kind}","当前没有可见的商店卡牌",true);
  Row(RowBoard,"我的战队",f.Board,$"{f.Board.Length} / 7    ·    {(f.Board.Length>=7?"已满场":"空位 "+(7-f.Board.Length))}","战队还没有随从");
  Row(RowHand,"手牌",f.Hand,$"{f.Hand.Length} / 10","手牌为空",hand:true);
 }
 void CoachTab(int n){pane=n;inspected=null;RenderSide();}
 void Inspect(Piece p){inspected=p;RenderSide();}
 void RenderSide(){
  if(frame==null||game==null)return;
  var f=VisibleFrame;Side.Children.Clear();CoachTabs.Children.Clear();SideScroll.ScrollToTop();
  string[] titles=["决策","阵容","记牌","问教练"];
  for(int i=0;i<titles.Length;i++){
   int n=i;bool yes=n==pane&&inspected==null;
   var b=PaperBtn(titles[i],()=>CoachTab(n),yes);b.Height=38;b.FontSize=14;
   b.FontWeight=yes?FontWeights.Bold:FontWeights.Normal;
   b.BorderThickness=new(0,0,0,yes?2:1);b.BorderBrush=B(yes?"#D69B41":"#8E664237");
   CoachTabs.Children.Add(b);
  }
  void Add(UIElement el)=>Side.Children.Add(el);
  if(inspected!=null){
   var close=PaperBtn("‹   返回教练建议",()=>CoachTab(pane));close.HorizontalAlignment=HorizontalAlignment.Left;Add(close);
   Add(Detail(inspected));return;
  }
  if(pane==2){CountPane();return;}
  if(Paused){ReviewPanel(Add,false);return;}
  if(pane==3){QuestionPane();return;}
  if(pane==0)ReviewPanel(Add,false);
  if(pane==1&&pendingOptions==null)AddPivot(Add,f);
  if(plan==null){
   if(planError!=""){
    Add(Tx(planError,14,Ink,false,0,12));Add(PaperBtn("重新连接",async()=>{await StartCoach();Analyze();},true));
   }else Add(Tx("正在分析当前牌桌…",14,Ink));
   return;
  }
  void Head(string name)=>Add(Tx(name,15,Tea,true,0,5));
  if(pane==0){
   Add(Tx(plan.Title,20,Pine,true,0,4));Add(Tx(plan.Reason,14,Ink));
   Add(Divider());
   bool choosing=pendingOptions!=null;
   var points=choosing?plan.Choices:plan.Picks;
   if(points.Length>0){
    var header=Split(Tx(choosing?"选择比较":"商店优先级",15,Tea,true),One("点牌看详情",12,Tea));header.Margin=new(0,0,0,4);Add(header);
    foreach(var p in points.Take(3)){
     var item=choosing?new Piece(p.Index+1,"",pendingOptions!.Options[p.Index]):f.Shop[p.Index];
     var icon=Portrait(item.Code,37,Catalog.Find(item.Code).Golden,!Catalog.Find(item.Code).Minion);icon.Margin=new(0,0,8,0);
     var tag=Box(One(p.Label,12,p.Index==points[0].Index?Cream:Tea,true),p.Index==points[0].Index?"#1D6059":"#1D895028","#00000000",0,3,0);
     tag.Padding=new(6,2,6,2);tag.VerticalAlignment=VerticalAlignment.Center;
     var line=Split(Horizontal(icon,One(Catalog.Name(item),14,Ink,true,127)),Horizontal(One(p.Cost==null?"":$"{p.Cost} 金  ",12,Tea),tag));
     var b=PaperBtn(line,()=>Inspect(item));b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
     b.Padding=new(0,3,2,3);b.ToolTip=p.Why;b.BorderThickness=new(0);b.Background=Brushes.Transparent;Add(b);
    }
    Add(Divider(8,8));
   }
   if(choosing)return;
   Head("升本与金币");Add(Tx(plan.Economy,14,Ink));
   if(plan.Notes.Length>0)Add(Tx(string.Join("\n",plan.Notes),13.5,Berry,false,5,0));
   Add(Divider());Head("站位建议");Add(Tx(plan.Position,14,Ink));
   Add(Divider());Head("下一位对手");Add(Tx(plan.Risk,14,Ink));
   AddCombat(Add,false);
   var gotoNext=PaperBtn("查看对手情报  ›",()=>NextRival(this,new()));gotoNext.Margin=new(0,10,0,4);Add(gotoNext);
   if(LocalHabits() is {} habits){Add(Divider());Head("根据最近 "+habits.Count+" 局");Add(Tx(habits.Tip,14,Pine,true));}
  }else{
   Head("根据手牌和场上随从推荐");Add(Tx("按已持有的普通与金色随从统计，双种族会同时计入两个方向。",13,Tea));
   foreach(var route in plan.Routes){
    Add(Divider(13,12));Add(Split(Tx(route.Name,19,Pine,true),One(route.Count>0?$"已持有 {route.Count} 张":"过渡",13,Tea,true)));
    Add(Tx(route.Goal,14,Ink,false,6,4));
    if(route.Race!=""){
     var same=f.Board.Concat(f.Hand).Where(x=>Catalog.Find(x.Code).IsRace(route.Race)).ToArray();
     var shop=f.Shop.Where(x=>Catalog.Find(x.Code).IsRace(route.Race)).ToArray();
     Add(Tx("已有 "+Catalog.List(same),13,Tea));
     if(shop.Length>0)Add(Tx("商店 "+Catalog.List(shop),13,Pine,true,4));
     var targets=Strategy.LookFor(f,route.Race);
     if(targets.Length>0)Add(Tx("可留意的随从",13,Tea,true,8,3));
     foreach(var target in targets){
      var c=Catalog.Find(target.Code);
      var label=Split(Horizontal(Portrait(target.Code,34),One("  "+c.Name,13,Ink,true,139)),One(c.Tier+" 星  "+target.Why,12,Pine,true));
      var choice=PaperBtn(label,()=>Inspect(new(0,"",target.Code)));
      choice.Padding=new(1,3,1,3);choice.HorizontalContentAlignment=HorizontalAlignment.Stretch;
      choice.Background=Brushes.Transparent;choice.BorderThickness=new(0);choice.ToolTip=c.Text;Add(choice);
     }
     var find=PaperBtn("查看"+route.Name+"随从  ›",()=>{libraryRace=route.Race;librarySearch="";libraryLevel=0;libraryMode=1;Navigate(3);});find.Margin=new(0,9,0,0);Add(find);
    }
   }
   Add(Divider());Head("站位建议");Add(Tx(plan.Position,14,Ink));
  }
 }
 FrameworkElement Detail(Piece piece){
  var card=Catalog.Find(piece.Code);
  var x=Vertical();void Add(UIElement e)=>x.Children.Add(e);
  var thumb=Portrait(piece.Code,116,card.Golden,!card.Minion,piece.Shield);thumb.Margin=new(0,12,0,8);Add(thumb);
  var heading=Tx(card.Name,21,Ink,true);heading.TextAlignment=TextAlignment.Center;Add(heading);
  var sub=Tx((card.Golden?"金色    ":"")+(card.Tier>0?$"{card.Tier} 星    ":"")+card.Kind+(card.Minion?"    "+Catalog.Stats(piece):card.Cost!=null?$"    {piece.Cost??card.Cost} 金":""),14,Pine,true,2,10);
  sub.TextAlignment=TextAlignment.Center;Add(sub);
  if(piece.Shield||piece.Taunt||piece.Frozen)Add(Tx((piece.Shield?"圣盾   ":"")+(piece.Taunt?"嘲讽   ":"")+(piece.Frozen?"冻结":""),14,Pine,true,0,4));
  Add(Tx(card.Power!=""?card.Power:card.Text.Length==0?"本地卡库未收录额外效果。":card.Text,15,Ink));
  if(frame!=null&&game!=null){
   var f=VisibleFrame;
   var pick=plan?.Picks.FirstOrDefault(p=>p.Index<f.Shop.Length&&f.Shop[p.Index]==piece);
   if(pick!=null){Add(Divider());Add(Tx(pick.Label,15,Berry,true));Add(Tx(pick.Why,14,Ink,false,2));}
   if(card.Minion||card.Type=="BATTLEGROUND_SPELL"){
    bool Same(Piece p)=>Catalog.Find(p.Code).Name==card.Name;
    var own=f.Board.Concat(f.Hand).Where(Same).ToArray();
    var regular=own.Count(p=>!Catalog.Find(p.Code).Golden);
    var enemies=game.Fights.Values.Where(s=>s.Round<f.Round&&s.Seat>0).GroupBy(o=>o.Seat).Select(g=>g.MaxBy(s=>s.Round)!).SelectMany(s=>s.Observed).Count(Same);
    Add(Divider());Add(Tx("可见数量",15,Tea,true,0,5));
    Add(Tx($"自己持有 {regular} 张普通版、{own.Length-regular} 张金色版\n当前商店 {f.Shop.Count(Same)} 张\n各对手上次交手合计见过 {enemies} 张",14,Ink));
    Add(Tx("对手记录可能过期或包含召唤物，无法据此推算公共卡池剩余张数。",12.5,Tea,false,7,0));
   }
  }
  Add(Divider());
  if(card.Minion)Add(Tx($"基础攻防    {Num(card.Attack)} / {Num(card.Health)}",13,Tea));
  if(card.Artist!="")Add(Tx("画师    "+card.Artist,12.5,Tea,false,4));
  Add(Tx(piece.Code,12,Tea,false,4));return x;
 }
 void CountPane(){
  if(game==null||frame==null)return;
  Side.Children.Add(Tx("牌桌记牌",19,Pine,true));
  Side.Children.Add(Tx("按当前局面和每位对手此前最后一次交手统计。对手阵容会变化，见过的牌不等于仍被占用的牌。",13,Tea,false,4,8));
  var entries=Strategy.Counts(game,frame);
  if(entries.Length==0){Side.Children.Add(Tx("暂无公开随从。",14,Ink));return;}
  var table=new Grid();
  foreach(int w in new[]{0,34,34,34,37})table.ColumnDefinitions.Add(new(){Width=w==0?new GridLength(1,GridUnitType.Star):new GridLength(w)});
  void Cell(UIElement el,int r,int col){Grid.SetRow(el,r);Grid.SetColumn(el,col);table.Children.Add(el);}
  table.RowDefinitions.Add(new(){Height=new GridLength(32)});
  int head=0;
  foreach(string label in new[]{"随从","自持","金色","商店","对手"})Cell(One(label,12.5,Tea,true),0,head++);
  int row=0;
  foreach(var c in entries){
   row++;table.RowDefinitions.Add(new(){Height=new GridLength(41)});
   var name=Horizontal(Portrait(c.Code,30),One(" "+Catalog.Name(c.Code),13,Ink,true,108));
   var btn=PaperBtn(name,()=>Inspect(new(0,"",c.Code)));btn.Padding=new(0);btn.BorderThickness=new(0);btn.Background=Brushes.Transparent;
   btn.HorizontalContentAlignment=HorizontalAlignment.Left;btn.ToolTip=Catalog.Name(c.Code);Cell(btn,row,0);
   int col=1;
   foreach(int n in new[]{c.Mine,c.Golden,c.Shop,c.Seen})
    Cell(One(n==0?"  –":"  "+n,13,n==0?Tea:c.Mine>=2&&c.Shop>0?Berry:Pine,true),row,col++);
  }
  Side.Children.Add(table);Side.Children.Add(Divider());
  Side.Children.Add(Tx("自持只统计场上和手中的普通随从。金色单列，不折算卡池余量。",13,Tea));
 }
 void QuestionPane(){
  void Add(UIElement e)=>Side.Children.Add(e);
  bool cloud=adviceSource!=AdviceSource.Local;
  bool staged=draft!=""&&seededQuestion==draft;
  Add(Tx(staged?(draft.StartsWith("赛后复盘")?"请教练复盘评分":"请教练分析转型"):"问这一手怎么打",18,Pine,true,0,7));
  Add(Tx(cloud?"发送时会把选中的局面和问题交给模型，可能产生费用。":"离线分析不联网。可直接问购买、升本、站位或阵容。",13,Tea,false,0,10));
  if(cloud&&prefs.ShareHabits&&LocalHabits() is {} memo)Add(Tx("将附上习惯摘要    "+memo.Text,12.5,Tea,false,0,9));
  var mode=new WrapPanel();
  void Mode(string name,AdviceSource target){
   var button=PaperBtn(name,()=>{
    if(target==AdviceSource.Member&&!membership.Available){Members(this,new());return;}
    adviceSource=target;answer="";RenderSide();
   },adviceSource==target);
   button.Padding=new(9,6,9,6);button.Margin=new(0,0,5,4);mode.Children.Add(button);
  }
  Mode("离线教练",AdviceSource.Local);
  Mode(membership.Available?"平台 AI":"我的钱包",AdviceSource.Member);
  if(coach.AI)Mode("个人接口",AdviceSource.Personal);
  mode.IsEnabled=!waiting;Add(mode);
  if(adviceSource==AdviceSource.Member)Add(Tx(membership.Available&&membership.Current is {} info?info.Model+(info.Metered?"   余额 "+Nano(info.User.BalanceNano):"   "+MemberName(info.User.Tier)):"平台 AI 暂不可用，前往我的钱包刷新。",13,Pine,true,5));
  var input=new TextBox{Text=draft,MaxLength=450,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=staged?155:86,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new(0,11,0,8),VerticalContentAlignment=VerticalAlignment.Top,IsEnabled=!waiting};
  input.Background=B("#82FFF3D3");input.Foreground=B(Ink);input.CaretBrush=B(Ink);
  var chips=new WrapPanel();
  foreach(string q in new[]{"这步买谁？","要升本吗？","怎么站位？","阵容方向？","对手情况？"}){
   var b=PaperBtn(q,()=>{input.Text=q;input.Focus();input.CaretIndex=q.Length;});b.Padding=new(7,4,7,4);b.Margin=new(0,0,6,6);chips.Children.Add(b);
  }
  var send=PaperBtn(waiting?"取消请求":cloud?"发送局面与问题":"分析这个问题",()=>Ask(),true);
   bool SendReady()=>!Reviewing&&(adviceSource==AdviceSource.Member?membership.Available&&!QuotaFull:coach.Ready)&&draft.Trim()!="";
   input.TextChanged+=(_,_)=>{draft=input.Text;send.IsEnabled=SendReady();};
  input.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control&&send.IsEnabled){Ask();e.Handled=true;}};
   send.IsEnabled=SendReady();
   if(Reviewing)Add(Tx("正在分析招募牌面，完成后即可提问。",13,Tea,false,2,6));
  chips.IsEnabled=!waiting;Add(input);Add(chips);Add(send);
  if(adviceSource==AdviceSource.Member&&membership.Current is {Metered:true} billed)Add(Tx(billed.PriceHint,12,Tea,false,6));
   if(answer.Length>0){
    Add(Divider());Add(Tx(answer,14,Ink));
    if(adviceSource==AdviceSource.Member&&membership.LastBill is {} receipt&&answer==receipt.Answer)
     Add(Tx($"本次 {Nano(receipt.FeeNano)}　{receipt.InputTokens+receipt.OutputTokens} Token",12.5,Tea,false,6));
   }
  Add(Tx("回答对应当前快照。发送后暂停跟踪，点「跟踪最新」即可恢复。",12.5,Tea,false,14));
 }
 async void Ask(){
  if(waiting){asking?.Cancel();waiting=false;answer="已取消";RenderSide();return;}
   if(frame==null||Paused||string.IsNullOrWhiteSpace(draft)||Reviewing||(adviceSource!=AdviceSource.Member&&!coach.Ready))return;
  var prompt=adviceSource!=AdviceSource.Local&&prefs.ShareHabits?Habits.Append(draft.Trim(),LocalHabits()):draft.Trim();
  var selected=frame;var request=Request(prompt);Stop();DisplayStatus();
    waiting=true;answer=adviceSource!=AdviceSource.Local?"正在等待模型回答…":"正在分析…";RenderSide();RefreshOverlay();
  asking?.Cancel();var cts=asking=new();
  try{
    string reply=adviceSource switch{
     AdviceSource.Member when membership.Available=>await membership.Ask(request,cts.Token),
     AdviceSource.Member=>throw new AccountError("平台 AI 暂不可用，请刷新余额。"),
     AdviceSource.Personal when coach.AI=>await coach.Ask(request,cts.Token),
     AdviceSource.Personal=>throw new AccountError("请先配置个人接口。"),
     _=>(await coach.Analyze(request,cts.Token)).Answer
    };
   if(!cts.IsCancellationRequested&&selected==frame)answer=reply;
  }catch(AccountError ex){if(!cts.IsCancellationRequested){answer=ex.Message;_ = RefreshProfile(false);}}
  catch{if(!cts.IsCancellationRequested)answer="请求失败，请检查服务设置，或改用离线分析。";}
  finally{if(!cts.IsCancellationRequested&&selected==frame&&!closed){waiting=false;Identity();RenderSide();RefreshOverlay();TryAutoReview();}}
 }
}
