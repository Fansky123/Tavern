using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow {
 int seat;
 string librarySearch="",libraryRace="";
 int libraryLevel,libraryMode;
 static Grid Columns(double width,UIElement a,UIElement b,bool right=false){
  var grid=new Grid();
  grid.ColumnDefinitions.Add(new(){Width=right?new GridLength(1,GridUnitType.Star):new GridLength(width)});
  grid.ColumnDefinitions.Add(new(){Width=new GridLength(22)});
  grid.ColumnDefinitions.Add(new(){Width=right?new GridLength(width):new GridLength(1,GridUnitType.Star)});
  Grid.SetColumn(b,2);grid.Children.Add(a);grid.Children.Add(b);return grid;
 }
 void StageTop(UIElement el){
  DockPanel.SetDock(el,Dock.Top);Stage.Children.Add(el);
 }
 void Header(string title,string sub,UIElement? actions=null){
  Stage.Children.Clear();
  var h=Split(Vertical(TitleText(title,27),Tx(sub,13,Soft)),actions??Small("返回牌桌",()=>Navigate(0)));
  h.LastChildFill=true;StageTop(h);StageTop(Divider(12,14,"#856D4F3F"));
 }
 void Opponents(){
  Header("对手情报",frame==null?"开始一局酒馆战棋后显示公开排名和交手记录。":$"第 {frame.Round} 回合招募时的公开信息。点击英雄查看上次交手阵容。");
  if(frame==null||game==null||frame.Rivals.Length==0){
   Stage.Children.Add(Tx("这个局面没有记录对手。请打开包含单人酒馆战棋的 Power.log。",16));return;
  }
  var f=frame;var g=game;
  var current=f.Rivals.FirstOrDefault(x=>x.Seat==seat)??f.Next??f.Rivals[0];seat=current.Seat;
  var lobby=Vertical();var body=Vertical();
  foreach(var enemy in f.Rivals){
   bool next=f.NextSeat==enemy.Seat,selected=current.Seat==enemy.Seat;
   var row=Horizontal();
   row.Children.Add(One(Num(enemy.Rank),17,Honey,true,27));
   var face=Portrait(enemy.Code,49,next);face.Margin=new(0,0,12,0);row.Children.Add(face);
   var label=Catalog.Name(enemy.Code);
   row.Children.Add(Vertical(One(label,15,selected?Mint:Cream,true,138),One(enemy.Out?"已淘汰":$"{Num(enemy.Tier)} 本     {Num(enemy.Life)} 血    {Num(enemy.Armor)} 甲",12.5,Soft)));
   var right=Vertical(One(next?"下一位":enemy.Out?"残影":$"{enemy.Triples} 次三连",13,next?Honey:Soft,true));
   var detail=g.Encounter(enemy.Seat,f.Round);
   if(detail!=null)right.Children.Add(One($"第 {detail.Round} 回合",12,Mint));
   var item=Act(Split(row,right),()=>{seat=enemy.Seat;Opponents();});
   item.HorizontalContentAlignment=HorizontalAlignment.Stretch;item.Padding=new(12,8,12,8);
   item.Margin=new(0,0,6,8);item.Background=B(selected?"#663C6C61":"#662D1C1A");item.BorderBrush=B(selected?"#74BCA9":"#80593D2A");item.ToolTip=label;
   lobby.Children.Add(item);
  }
  var history=g.Fights.Values.Where(x=>x.Seat==current.Seat&&x.Round<f.Round).OrderByDescending(x=>x.Round).ToArray();
  var hero=Portrait(current.Code,79,true);hero.Margin=new(0,0,16,0);
  var main=Horizontal(hero,Vertical(TitleText(Catalog.Name(current.Code),27),Tx($"排名 {Num(current.Rank)}    ·    {Num(current.Tier)} 本    ·    {Num(current.Life)} 生命    ·    {Num(current.Armor)} 护甲    ·    三连 {current.Triples} 次",14,Cream)));
  body.Children.Add(main);
  string power=Catalog.Find(current.Code).Power;
  if(power!="")body.Children.Add(Tx(power,14,Soft,false,11));
  if(current.Out)body.Children.Add(Tx("该英雄已淘汰。再次遇到此席位时可能是克尔苏加德的残影。",14,Honey,false,12));
  var forecast=Vertical();
  AddCombat(el=>forecast.Children.Add(el),true,active&&g.InCombat,current.Seat);
  if(forecast.Children.Count>0){
   var panel=Box(forecast,"#60323F35","#89744F",14);panel.Margin=new(0,12,3,0);body.Children.Add(panel);
  }
  if(history.Length==0){
   body.Children.Add(Divider(20,18));
   body.Children.Add(Tx("还没有和这位对手交手",19,Honey,true));
   body.Children.Add(Tx("在选中的回合之前，没有可见的随从记录。手牌与未公开的阵容不会显示。",14,Soft,false,6));
  }
  foreach(var fight in history){
   int round=fight.Round,idx=g.Frames.FindLastIndex(x=>x.Round==round);
   var names=fight.Observed;
   body.Children.Add(Divider(20,14));
   string time=round==f.Round-1?"上回合":$"{f.Round-round} 回合前";
   var link=Small("回看当时的牌桌",()=>{Navigate(0);Jump(idx);});link.IsEnabled=idx>=0;
   body.Children.Add(Split(Tx($"第 {round} 回合    {time}",17,Honey,true),link));
   body.Children.Add(Tx(fight.Lineup.Length>0?"开战时公开的站位，可能已发生变化":"只有攻击和受击记录，可能包含战斗中召唤的随从",13,Soft,false,5,12));
   if(names.Length==0){body.Children.Add(Tx("未见随从",14,Soft));continue;}
   var row=Horizontal();
   foreach(var p in names.Take(7))row.Children.Add(Token(p,()=>{Navigate(0);Inspect(p);}));
   body.Children.Add(new Viewbox{Child=row,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
   var types=names.GroupBy(x=>Catalog.Find(x.Code).Kind).Select(x=>$"{x.Key} {x.Count()}");
   body.Children.Add(Tx(string.Join("    ",types)+$"      圣盾 {names.Count(x=>x.Shield)}    嘲讽 {names.Count(x=>x.Taunt)}",14,Mint,false,6));
   if(fight.Lineup.Length>0&&fight==history[0]){
    var comparison=Vertical(Tx("场面对照",16,Honey,true,0,6));
    string Stats(Piece[] units)=>$"{units.Length} 个随从    攻击合计 {units.Sum(x=>x.Attack??Catalog.Find(x.Code).Attack??0)}    生命合计 {units.Sum(x=>x.Health??Catalog.Find(x.Code).Health??0)}    圣盾 {units.Count(x=>x.Shield)}";
    comparison.Children.Add(Tx("我方当前    "+Stats(f.Board),14,Cream));
    comparison.Children.Add(Tx("对手当时    "+Stats(names),14,Cream,false,5));
    comparison.Children.Add(Tx(Strategy.Compare(f.Board,names),14,Mint,false,10));
    comparison.Children.Add(Tx("仅比较公开属性，不含后续触发和临时召唤。",12.5,Soft,false,7));
    var box=Box(comparison,"#69201E23","#71573E",15);box.Margin=new(0,16,0,4);body.Children.Add(box);
   }
  }
  Stage.Children.Add(Columns(342,Scroll(lobby),Scroll(body)));
 }
 void Timeline(){
  var file=Small("打开日志",()=>Open(this,new()));
  var export=Small("导出复盘",ExportSummary,true);export.IsEnabled=frame!=null;
  Header("对局复盘","按回合回看招募、购买和发现记录。复盘报告仅含公开牌面与操作。",Horizontal(Small("我的战绩",()=>Navigate(6),true),file,export));
  var saved=Vertical(Tx("当前日志",16,Honey,true,0,10));
  for(int j=games.Count-1;j>=0;j--){
   int pos=j;var g=games[j];if(g.Frames.Count==0)continue;
   var item=MatchButton(g.Hero,g.Start,g.Frames[^1].Round,g.Buys.Count,g.Truncated,which==pos,()=>{index=0;follow=false;Choose(pos);});
   saved.Children.Add(item);
  }
  if(frame==null)saved.Children.Add(Tx("当前未选择对局。",14,Soft));
  saved.Children.Add(Divider(10,12));
  saved.Children.Add(Tx("本地存档",16,Honey,true,0,8));
  try{
   var list=preview==null?Archive.Read():[];
   if(list.Count==0||preview!=null)saved.Children.Add(Tx("开启自动存档后，即使炉石清理了日志，也能在这里回看。",13,Soft));
   if(preview==null)foreach(var meta in list){
    var item=MatchButton(meta.Hero,$"{meta.Started??meta.When:MM/dd HH:mm}",meta.Round,meta.Bought,meta.Cut,false,()=>OpenArchive(meta));saved.Children.Add(item);
   }
  }catch{saved.Children.Add(Tx("暂时无法读取本地存档。",13,Soft));}
  var events=Vertical();
  if(frame!=null&&game!=null){
   var g=game;
   events.Children.Add(Split(Tx($"{Catalog.Name(g.Hero)}    {g.Frames.Count} 个局面    {g.Buys.Count(b=>b.Matched)} / {g.Buys.Count} 次购买匹配",17,Honey,true),Small("回到牌桌",()=>Navigate(0))));
   if(g.Truncated)events.Children.Add(Tx("日志达到上限。后续未写入的回合不计入本次复盘。",13,Soft,false,6));
   if(g.Closed||g.Truncated)events.Children.Add(MatchReview(g));
   foreach(var c in g.Choices.Where(c=>c.Round==0))
    events.Children.Add(Tx("英雄候选    "+string.Join("、",c.Options.Select(Catalog.Name)),14,Mint,false,8));
   foreach(var set in g.Frames.GroupBy(f=>f.Round)){
    int round=set.Key;int first=g.Frames.FindIndex(x=>x.Round==round),last=g.Frames.FindLastIndex(x=>x.Round==round);
    var entry=Vertical();
    var start=set.First();var finish=set.Last();
    entry.Children.Add(Split(Tx($"第 {round} 回合    {start.Time}    ·    {set.Count()} 步",16,Honey,true),
      Horizontal(Small("回合开始",()=>{Navigate(0);Jump(first);}),Small("最后一步",()=>{Navigate(0);Jump(last);}))));
    string change=start.Tier==finish.Tier?$"{finish.Tier} 本":$"{start.Tier} 本升到 {finish.Tier} 本";
    entry.Children.Add(Tx($"{change}     金币  {Num(start.Gold)} → {Num(finish.Gold)}     场上  {finish.Board.Length}/7     手牌  {finish.Hand.Length} 张",14,Soft,false,6));
    var buys=g.Buys.Where(b=>b.Frame>=first&&b.Frame<=last).ToArray();
    if(buys.Length>0){
     var w=new WrapPanel{Margin=new(0,8,0,0)};
     foreach(var buy in buys){
      var b=Small(Horizontal(Portrait(buy.Code,28),One("  "+Catalog.Name(buy.Code),13,Cream)),()=>{Navigate(0);Jump(buy.Frame);},false,"查看购买前的局面");
      b.Padding=new(6,2,8,2);b.Margin=new(0,0,6,4);w.Children.Add(b);
     }
     entry.Children.Add(w);
    }
    foreach(var c in g.Choices.Where(c=>c.Round==round))entry.Children.Add(Tx("曾经可选    "+string.Join("、",c.Options.Select(Catalog.Name)),13,Mint,false,5));
    if(g.Fights.TryGetValue(round,out var fight)){
     entry.Children.Add(Tx("交战    "+Catalog.Name(fight.Hero)+$"    见到 {fight.Observed.Length} 个随从",13,Cream,false,5));
     if(fight.Started&&fight.Lineup.Length>0&&!active){
      var local=Tx("",13,Mint,false,4);
      var calc=Small("推演这场战斗",()=>{
       var outcome=simulation.Evaluate(g,finish,true);
       local.Text=(outcome.Estimate==null?"":outcome.Estimate.Summary+"    ")+outcome.Note+"\n"+outcome.Warning+
        (outcome.Estimate!=null?"\n"+Threat.Limits:"");
      });
      calc.HorizontalAlignment=HorizontalAlignment.Left;calc.Margin=new(0,8,0,0);
      entry.Children.Add(calc);entry.Children.Add(local);
     }
    }
    var row=Box(entry,round==frame.Round?"#5543766C":"#60291C1D",round==frame.Round?"#579988":"#755634",13);
    row.Margin=new(0,12,6,0);events.Children.Add(row);
   }
   foreach(var c in g.Choices.Where(c=>c.Round>g.Frames[^1].Round))
    events.Children.Add(Tx($"第 {c.Round} 回合仅记录了候选项    "+string.Join("、",c.Options.Select(Catalog.Name)),13,Mint,false,10));
  }else events.Children.Add(Tx("选择一场对局查看回合明细，或打开已有的 Power.log。",16,Cream,false,40));
  Stage.Children.Add(Columns(305,Scroll(saved),Scroll(events)));
 }
 Button MatchButton(string hero,string time,int round,int purchases,bool cut,bool selected,Action pick){
  var img=Portrait(hero,47);img.Margin=new(0,0,11,0);
  var b=Act(Horizontal(img,Vertical(One(Catalog.Name(hero)+"   "+time,14,selected?Mint:Cream,true,208),One($"{round} 回合    {purchases} 次购买"+(cut?"    截断":""),12.5,Soft))),pick);
  b.Background=B(selected?"#80305956":"#472D1D1B");b.Padding=new(9,8,9,8);b.Margin=new(0,0,7,7);b.HorizontalContentAlignment=HorizontalAlignment.Left;
  return b;
 }
 void OpenArchive(MatchIndex item){
  try{
   var record=Archive.Get(item);
   epoch++;CancelWork();tail=null;manual=path=null;follow=false;archived=true;index=0;when=record.When;
   games=[record.Game];Navigate(0);Choose(0);
  }catch{MessageBox.Show(this,"存档不可用或不完整，可以重新导入原始日志。","无法读取");}
 }
 void ExportSummary(){
  if(game==null||frame==null)return;
  var dlg=new SaveFileDialog{Filter="Markdown 复盘|*.md",FileName=$"酒馆手记-{when:yyyyMMdd}-{game.Start.Replace(":","")}.md"};
  if(dlg.ShowDialog(this)!=true)return;
  try{File.WriteAllText(dlg.FileName,Archive.Summary(game));Foot.Text="已导出到 "+dlg.FileName;}
  catch(Exception e){MessageBox.Show(this,e.Message,"导出失败");}
 }
 void Library(){
  Header("卡牌图鉴","按本地卡库的卡池标记筛选。图鉴含不同种族的牌，实际可用范围以本局为准。");
  var search=new TextBox{Width=242,Text=librarySearch,ToolTip="搜索名称、技能或卡牌编号",Margin=new(0,0,14,0),MaxLength=90};
  var first=Horizontal(One("搜索   ",14,Soft),search);
  var filters=new WrapPanel{Margin=new(0,12,0,10)};
  var notice=Tx("",13,Soft,false,0,10);var gallery=new WrapPanel();
  var detail=Vertical();var book=Box(Scroll(detail),"#EBD5B1","#CEA765",16,6);
  book.Background=new ImageBrush(new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Style/vellum.jpg")));
  var container=Scroll(gallery);
  void SelectCard(string code){detail.Children.Clear();detail.Children.Add(Detail(new(0,"",code)));}
  int offset=0;
  var footer=Horizontal();
  void Fill(){
   var results=Catalog.Pool.Where(pair=>{
    Card c=pair.Value;
    return (libraryLevel==0||c.Tier==libraryLevel)&&(libraryMode==0||(libraryMode==1?c.Minion:!c.Minion))
    &&(libraryRace==""||c.IsRace(libraryRace))
    &&(c.Name+c.Text+pair.Key+c.Kind).Contains(librarySearch.Trim(),StringComparison.OrdinalIgnoreCase);
   }).OrderBy(x=>x.Value.Tier).ThenBy(x=>x.Value.Kind).ThenBy(x=>x.Value.Name).ToArray();
   const int size=35;int pages=Math.Max(1,(results.Length+size-1)/size);offset=Math.Clamp(offset,0,pages-1);
   footer.Children.Clear();
   var prev=Small("‹   上一页",()=>{offset--;Fill();});prev.IsEnabled=offset!=0;
   var next=Small("下一页   ›",()=>{offset++;Fill();});next.IsEnabled=offset+1<pages;
   footer.Children.Add(prev);footer.Children.Add(One($"  {offset+1} / {pages}     ",14,Soft));footer.Children.Add(next);
   notice.Text=$"共 {results.Length} 张    ·    支持按卡名、种族、效果和编号搜索";
   gallery.Children.Clear();detail.Children.Clear();container.ScrollToTop();
   var shown=results.Skip(offset*size).Take(size).ToArray();
   foreach(var pair in shown){
    string code=pair.Key;
    var tile=Token(new(0,"",code),()=>SelectCard(code));
    tile.Margin=new(4,2,4,7);gallery.Children.Add(tile);
   }
   if(shown.Length!=0)SelectCard(shown[0].Key);
   else detail.Children.Add(Tx("没有符合条件的卡牌。请清空搜索词或放宽筛选条件。",15,Tea));
  }
  void Filters(){
   while(first.Children.Count>2)first.Children.RemoveAt(2);filters.Children.Clear();
   for(int i=0;i<=7;i++){
    int n=i;first.Children.Add(Small(i==0?"全部星级":$"{i} 星",()=>{libraryLevel=n;offset=0;Filters();},i==libraryLevel));
   }
   for(int i=0;i<3;i++){
    int n=i;filters.Children.Add(Small(new[]{"全部","随从","法术"}[i],()=>{libraryMode=n;offset=0;Filters();},i==libraryMode));
   }
   filters.Children.Add(new Border{Width=1,Background=B("#82604B"),Margin=new(6,2,13,2)});
   foreach(var r in new[]{""}.Concat(Catalog.Races.Keys.Take(10))){
    var b=Small(r==""?"全部种族":Catalog.RaceName(r),()=>{libraryRace=r;offset=0;Filters();},libraryRace==r);b.Padding=new(9,5,9,5);filters.Children.Add(b);
   }
   Fill();
  }
  search.TextChanged+=(_,_)=>{librarySearch=search.Text;offset=0;Fill();};
  var clear=Small("重置筛选",()=>{libraryRace=librarySearch="";libraryMode=libraryLevel=0;search.Text="";offset=0;Filters();});
  StageTop(Split(first,clear));StageTop(filters);
  var list=new DockPanel();
  DockPanel.SetDock(footer,Dock.Bottom);footer.Margin=new(0,8,0,0);list.Children.Add(footer);
  DockPanel.SetDock(notice,Dock.Top);list.Children.Add(notice);list.Children.Add(container);
  Stage.Children.Add(Columns(310,list,book,true));Filters();
 }
}
