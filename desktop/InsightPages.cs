using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Tavern.Ui;
namespace Tavern;

public partial class MainWindow {
 readonly Combat simulation=new();
 List<MatchIndex>? history;
 string seededQuestion="";
 int combatVersion;
 int? shownPlace;
 List<MatchIndex> Records(){
  if(history!=null)return history;
  if(preview!=null)return [];
  try{return history=Archive.Read();}
  catch{return [];}
 }
 Habits? LocalHabits(){
  if(!prefs.Remember||!prefs.Archive||preview!=null)return null;
  string? exclude=game is {Frames.Count:>0}?Archive.Key(when,game):null;
  var before=game==null||when==default?DateTime.Now:Archive.StartTime(when,game.Start);
  return Habits.From(Records(),prefs.ForgetBefore,before,exclude);
 }
 void AskPlan(string prompt,bool final=false){
  if(waiting||game==null||frame==null||Paused)return;
  if(final){
   if(!game.Closed||game.Truncated)return;
   Jump(game.Frames.Count-1);
  }
  draft=seededQuestion=prompt.Length<=450?prompt:prompt[..450];
  adviceSource=membership.Available?AdviceSource.Member:coach.AI?AdviceSource.Personal:AdviceSource.Local;
  answer=adviceSource==AdviceSource.Local?"已准备好问题。登录平台或设置个人接口后，可请 AI 分析。离线教练只按当前牌面回答。":"";
  Navigate(0);CoachTab(3);
 }
 void AddPivot(Action<UIElement> add,Frame f){
  var next=Pivot.Plan(f);
  add(Tx("转型时机",14,Tea,true,0,3));
  add(Tx(next.Direction,19,Pine,true,0,5));add(Tx(next.Lead,13,Tea,false,0,8));
  add(Tx(next.Action,14,Ink));add(Tx(next.Watch,13,Tea,false,5,9));
  var btn=PaperBtn("问 AI 怎么过渡  ›",()=>AskPlan(next.Prompt),true);btn.IsEnabled=!waiting;
  add(btn);add(Divider(15,13));
 }
 void AddCombat(Action<UIElement> add,bool dark,bool actual=false,int target=0){
  if(frame==null||game==null||pendingOptions!=null)return;
  var intel=simulation.Evaluate(game,frame,actual,target);
  if(intel.Source==null&&!actual)return;
  string label=dark?Honey:Tea,body=dark?Cream:Ink,signal=dark?Mint:Pine,dim=dark?Soft:Tea;
  add(Tx("战斗推演   ·   "+intel.Label,14,label,true,9,3));
  if(intel.Estimate!=null)add(Tx(intel.Estimate.Summary,17,signal,true,2,3));
  add(Tx(intel.Note,12.5,dim,false,1,5));
  if(intel.Source!=null)add(Tx(intel.Warning,14,body,false,0,5));
  if(intel.Estimate!=null)add(Tx(Threat.Limits,12,dim,false,3,5));
 }
 UIElement MatchReview(MatchData match){
  var report=Debrief.Analyze(match);
  string result=match.Truncated?"记录截断":match.Placement!=null?$"第 {match.Placement} 名 · {match.PlaceSource}":match.Closed?"名次未确认":"本局进行中";
  var mark=report.Score!=null?$"节奏参考分  {report.Score} / 100":"节奏复盘";
  var ask=Small("请 AI 复盘评分",()=>AskPlan(report.Prompt,true),true,"先看问题，再决定是否发送");
  ask.IsEnabled=match.Closed&&!match.Truncated&&report.Rounds>=1&&!waiting;
  var card=Vertical(Split(Tx(mark,19,Mint,true),ask),
    Tx($"{result}    ·    {report.Rounds} 轮可核对"+(report.Line==""?"":$"    ·    末阵 {report.Line}"),14,Cream,false,4,6));
  if(report.Score!=null){
   var hint=Tx($"余金 {report.GoldFlags} 轮    留空位 {report.SpaceFlags} 轮    大幅掉血 {report.LossFlags} 轮",14,Honey,true);
   card.Children.Add(hint);
   var rule=new Expander{Header=Tx("查看评分依据",13,Soft),Foreground=B(Soft),Content=Tx(Debrief.Rule,13,Soft,false,4,7),Margin=new(0,6,0,2)};
   card.Children.Add(rule);
  }else card.Children.Add(Tx("至少有 3 轮可核对并完整结束后给出参考分。",13,Soft));
  foreach(var item in report.Events.Take(3)){
   var link=Small($"第 {item.Round} 轮  ›",()=>{Navigate(0);Jump(item.Frame);},false,"回看这一步");
   var line=Split(Vertical(Tx(item.Evidence,14,Cream,true),Tx(item.Advice,13,Soft,false,2)),link);
   line.Margin=new(0,9,0,0);card.Children.Add(line);
  }
  card.Children.Add(Tx("末次快照不一定是最终操作，提示供回看核对。AI 评分需手动发送问题。",12,Soft,false,10));
  var frameBox=Box(card,"#73312723","#946941",16);frameBox.Margin=new(0,12,6,6);return frameBox;
 }
 static Grid Measures(params UIElement[] cells){
  var line=new Grid();
  for(int i=0;i<cells.Length;i++){
   line.ColumnDefinitions.Add(new(){Width=new GridLength(i==0?1.75:1,GridUnitType.Star)});
   Grid.SetColumn(cells[i],i);line.Children.Add(cells[i]);
  }
  return line;
 }
 void CareerPage(){
  Header("我的战绩","按本机存档统计单人战棋，英雄和流派分别汇总。",Horizontal(Small("记忆设置",()=>Navigate(4)),Small("回到复盘",()=>Navigate(2),true)));
  var stats=Career.Create(Records());var all=stats.Total;
  var parts=Vertical();
  UIElement Metric(string name,string value,string color){
   var label=Vertical(Tx(name,13,Soft,false,0,4),Tx(value,25,color,true));
   label.Margin=new(12,0,2,0);return label;
  }
  var top=Box(Measures(Metric("已确认名次",all.N+" 局",Mint),Metric("吃鸡次数",all.Wins+" 局",Cream),
     Metric("吃鸡率",all.WinRate,Honey),Metric("前四率",all.TopRate,Mint),Metric("平均排名",all.Average,Cream)),"#992E2824","#8C6741",16);
  parts.Children.Add(top);
  parts.Children.Add(Tx($"有 {stats.Excluded} 局仍在进行、日志截断或缺少结算名次，已排除。流派按最后一次招募场面判断，同族至少 3 张并单独领先才归类。",13,Soft,false,10,13));
  var memory=LocalHabits();
  string state=!prefs.Remember||!prefs.Archive?"已关闭":prefs.ShareHabits?"手动提问可附摘要":"仅本机";
  var habit=Vertical(Tx("教练记忆    ·    "+state,15,Honey,true),
   Tx(memory?.Text??(!prefs.Archive?"在设置中开启自动存档后开始积累。":!prefs.Remember?"可以在设置中重新启用。":"至少需要 3 局可评分的历史存档。当前对局不参与个性化建议。"),14,Cream,false,5));
  if(memory!=null)habit.Children.Add(Tx("下局试试    "+memory.Tip,14,Mint,true,7));
  parts.Children.Add(Box(habit,"#5F2D3931","#716449",14));
  UIElement List(string label,Standing[] data){
   var group=Vertical(Tx(label,18,Honey,true,0,11));
   var labels=new[]{"名称","局数","吃鸡率","前四率","均排"};
   group.Children.Add(Measures(labels.Select(x=>(UIElement)Tx(x,13,Soft,true)).ToArray()));
   if(data.Length==0)group.Children.Add(Tx("等待有最终名次的对局。可在复盘页重新导入完整日志。",14,Soft,false,15));
   foreach(var r in data){
    var name=One(r.Name,14,Cream,true);name.ToolTip=r.Name;
    group.Children.Add(Divider(9,9,"#684D3C31"));
    group.Children.Add(Measures(name,Tx(r.N.ToString()),Tx(r.WinRate,14,Honey),Tx(r.TopRate,14,Mint),Tx(r.Average)));
   }
   return Box(group,"#66291B1C","#775536",16);
  }
  var view=new Grid{Margin=new(0,16,0,0)};
  view.ColumnDefinitions.Add(new());view.ColumnDefinitions.Add(new(){Width=new GridLength(16)});view.ColumnDefinitions.Add(new());
  view.Children.Add(List("英雄表现",stats.Heroes));
  var lines=List("流派表现",stats.Lines);Grid.SetColumn(lines,2);view.Children.Add(lines);
  parts.Children.Add(view);
  Stage.Children.Add(Scroll(parts));
 }
}
