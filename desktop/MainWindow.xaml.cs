using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using Microsoft.Win32;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow:Window {
 readonly Preferences prefs;
 readonly DispatcherTimer poller=new(){Interval=TimeSpan.FromMilliseconds(750)};
 readonly DispatcherTimer playback=new();
 readonly string? preview;
 Coach coach=new();
 string? path,manual;
 Tail? tail;
 MatchData? game;
 Frame? frame;
 Advice? plan;
 int index,which,page,pane,epoch,speed=1;
 bool busy,follow=true,ignore,archived,closed,active,needsPoll;
 DateTime when,modified;
 string warning="",presence="";
 List<MatchData> games=[];
 CancellationTokenSource? planning,asking,automatic;
 string planError="",draft="",answer="",autoAnswer="",autoMark="";
 enum AdviceSource { Local, Member, Personal }
 AdviceSource adviceSource;
 bool waiting;
 DateTime nextProfile=DateTime.UtcNow.AddMinutes(1);
 readonly Membership membership;
 bool memberAI;
 Piece? inspected;
 public MainWindow(string? preview=null){
  this.preview=preview;
  prefs=preview==null?Preferences.Load():new(){Archive=false,SessionKey="",Model=""};
  membership=new(prefs,preview==null);
  InitializeComponent();
  ReadLimit();
  HeroImage.MouseLeftButtonDown+=(_,_)=>{if(game!=null)Inspect(new(0,"",game.Hero));};
  Width=Math.Min(Width,SystemParameters.WorkArea.Width-12);
  Height=Math.Min(Height,SystemParameters.WorkArea.Height-12);
  if(preview!=null){Width=1320;Height=854;}
  playback.Interval=TimeSpan.FromMilliseconds(1550);
  playback.Tick+=(_,_)=>{if(game==null||index+1>=game.Frames.Count)Stop();else{follow=false;ShowStep(index+1);}};
   poller.Tick+=(_,_)=>{
    Poll();
    if(membership.SignedIn&&DateTime.UtcNow>=nextProfile&&page!=5&&!waiting){
     nextProfile=DateTime.UtcNow.AddMinutes(1);_=RefreshProfile(false);
    }
   };
  Loaded+=async delegate{
   if(preview==null)SetupHotkeys();
   Navigate(0);Empty("正在读取日志","等待国服酒馆战棋的招募记录。");
   await StartCoach();
   if(closed)return;
   poller.Start();Poll();
   if(membership.SignedIn)_=RefreshProfile(false);
   if(prefs.AutoOverlay&&preview==null&&overlay==null)Float(this,new());
   if(preview!=null)await Preview(preview);
  };
  Closed+=delegate{
   closed=true;poller.Stop();Stop();CancelWork();ReleaseHotkeys();overlay?.Close();coach.Dispose();
   membership.Dispose();if(preview==null)prefs.Save();
  };
 }
 async Task StartCoach(){
  var prev=coach;coach=new();prev.Dispose();var local=coach;
  try{await local.Start(prefs);}
  catch{if(coach==local&&!closed)ModelState.Text="服务未启动";return;}
  if(local!=coach||closed)return;
  Identity();
 }
 void Rescale(object sender,SizeChangedEventArgs e){
  if(Zoom==null)return;
  double s=Math.Min(1,Math.Min(e.NewSize.Width/1170,e.NewSize.Height/775));
  Zoom.ScaleX=Zoom.ScaleY=Math.Max(.55,s);
 }
 void DragTitle(object sender,MouseButtonEventArgs e){
  if(e.ChangedButton!=MouseButton.Left)return;
  if(e.ClickCount>1)MaxWin(sender,e);else if(e.LeftButton==MouseButtonState.Pressed)DragMove();
 }
 void Exit(object s,RoutedEventArgs e)=>Close();
 void MinWin(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
 void MaxWin(object s,RoutedEventArgs e){
  WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
  MaxButton.Content=WindowState==WindowState.Maximized?"\uE923":"\uE922";
 }
 void Keys(object s,KeyEventArgs e){
  if(e.Key==Key.Escape){if(page!=0)Navigate(0);else if(inspected!=null)CoachTab(0);else Stop();e.Handled=true;return;}
  if(Keyboard.FocusedElement is TextBox or PasswordBox)return;
  if(e.Key==Key.O&&Keyboard.Modifiers==ModifierKeys.Control){Open(this,new());e.Handled=true;return;}
  if(page!=0||frame==null)return;
  switch(e.Key){
   case Key.Left:Previous(s,e);break;
   case Key.Right:Forward(s,e);break;
   case Key.Home:Jump(0);break;
   case Key.End:Jump(game!.Frames.Count-1);break;
   case Key.Space:TogglePlay(s,e);break;
   default:return;
  }
  e.Handled=true;
 }
 void CancelWork(){planning?.Cancel();asking?.Cancel();automatic?.Cancel();waiting=false;}
 void Navigate(int target){
  page=target;Stop();Tabs.Children.Clear();
  string[] names=["酒馆牌桌","对手情报","对局复盘","卡牌图鉴"];
  string[] marks=["\uE7FC","\uE716","\uE81C","\uE8F1"];
  for(int i=0;i<names.Length;i++){
   int n=i;var color=i==page?Honey:"#DECAB3";
   var icon=Glyph(marks[n],16,color);icon.Margin=new(0,1,7,0);
   var b=Act(Horizontal(icon,One(names[n],16,color,i==page)),()=>Navigate(n));b.Style=(Style)FindResource("Nav");
   if(i==page){b.BorderBrush=B("#F6BC62");b.Background=Fade("#0050331D","#99553826");}
   Tabs.Children.Add(b);
  }
  Table.Visibility=page==0?Visibility.Visible:Visibility.Collapsed;
  OtherPage.Visibility=page==0?Visibility.Collapsed:Visibility.Visible;
  Stage.Children.Clear();NavSettings.Foreground=B(page==4?Mint:Cream);
  LogPrompt.Visibility=page!=4&&SuggestLimit?Visibility.Visible:Visibility.Collapsed;
  switch(page){
   case 1:Opponents();break;
   case 2:Timeline();break;
   case 3:Library();break;
   case 4:SettingsPage();break;
   case 5:MemberPage();break;
  }
 }
 void Settings(object sender,RoutedEventArgs e)=>Navigate(page==4?0:4);
 void History(object sender,RoutedEventArgs e)=>Navigate(2);
 void NextRival(object s,RoutedEventArgs e){seat=frame?.NextSeat??0;Navigate(1);}
 string? Find(){
  if(manual!=null)return manual;
  string root=prefs.Root;
  if(!Directory.Exists(root))return null;
  if(File.Exists(Path.Combine(root,"Power.log")))return Path.Combine(root,"Power.log");
  var dir=Directory.GetDirectories(root,"Hearthstone_*").Max(StringComparer.Ordinal);
  return dir==null?null:Path.Combine(dir,"Power.log");
 }
 LogSettings.Limit? logLimit;
 bool SuggestLimit=>logLimit is {Small:true} or {KB:-1,Restore:true};
 string? changedLog;
 void ReadLimit(){
  logLimit=LogSettings.Read(prefs.Root);
  LogPrompt.Content=$"设置 {LogSettings.RecommendedLabel} 日志";
  LogPrompt.ToolTip="连续对局共用一个日志文件。设置合理的上限可以兼顾完整记录和磁盘占用。";
  LogPrompt.Visibility=page!=4&&SuggestLimit?Visibility.Visible:Visibility.Collapsed;
 }
 string CapacityNotice(){
  if(!follow||archived||manual!=null||tail==null||logLimit==null||LimitReached)return "";
  if(path==changedLog)return "日志设置已保存，下次启动炉石生效。";
  return logLimit.Value.Warning(tail.Offset,game?.Closed==true);
 }
 bool LimitReached=>follow&&manual==null&&!archived&&tail?.Data.Truncated==true;
 void Empty(string title,string message,MatchData? picking=null,bool paused=false){
  CancelWork();Stop();game=picking;frame=null;plan=null;inspected=null;index=0;active=false;
  pendingOptions=null;answer=autoAnswer=autoMark="";Status.ToolTip=Foot.ToolTip=null;
  if(picking==null&&!paused)games=[];
  EmptySurface.Visibility=Visibility.Visible;PlaySurface.Visibility=Visibility.Hidden;
  ((UIElement)SideScroll.Parent).Visibility=Visibility.Hidden;
  Table.Children[1].Visibility=Visibility.Hidden;
  WelcomeTitle.Text=title;WelcomeText.Text=message;ChoiceStrip.Children.Clear();
  if(picking?.Choices.LastOrDefault() is Choice choice){
   foreach(string code in choice.Options){
    var el=Vertical(Portrait(code,66),One(Catalog.Name(code),13,Honey,true,110));
    el.Margin=new(3,14,3,0);((TextBlock)el.Children[1]).TextAlignment=TextAlignment.Center;
    el.ToolTip=Catalog.Find(code).Power;ChoiceStrip.Children.Add(el);
   }
  }
  Status.Text=title;Foot.Text=message.Replace('\n',' ');Dot.Fill=B("#E0AF6B");GameIndex.Text="";
  Older.IsEnabled=Newer.IsEnabled=false;
  if(page==1||page==2)Navigate(page);
  RefreshOverlay();
 }
 void PauseForLogLimit(){
  var last=games.LastOrDefault();
  var step=last?.Frames.LastOrDefault();
  var line=step==null?"炉石日志已达上限。":$"最后记录   第 {step.Round} 回合   ·   {step.Time}";
  string setting=logLimit switch{
   {Small:true}=>$"建议将上限调至 {LogSettings.RecommendedLabel}。",
   {KB:>0} limit=>$"已设置 {limit.Label} 上限。",
   _=>""
  };
  Empty("日志已截断 · 实时建议已暂停",line+"\n"+setting+"请在本局结束后重启炉石。\n手记会自动跟踪新日志。",paused:true);
  if(step!=null){
   var review=Small("回看截断前的牌桌",()=>{follow=false;index=last!.Frames.Count-1;Choose(games.Count-1);});
   review.Margin=new(0,14,0,0);ChoiceStrip.Children.Add(review);
  }
 }
 void DisplayStatus(){
  if(frame==null||game==null)return;
  bool latest=follow&&!archived&&manual==null&&which==games.Count-1&&index==game.Frames.Count-1;
  active=latest&&!game.Closed&&!game.Truncated&&(DateTime.Now-modified).TotalSeconds is >=-5 and <=150;
  bool combat=active&&game.InCombat;
  presence=archived?"历史存档":manual!=null?"导入回放":!follow?"回看中":game.Truncated?"日志已截断":game.Closed?"本局已结束":!active?"最近一局":combat?"战斗中":game.Choosing?"选择中":"实时招募";
  Status.Text=game.Truncated?"日志已截断   ·   仅供回放":presence+(combat?"   ·   展示最近一次招募":active?"   ·   自动跟踪":"   ·   回放");
  Dot.Fill=B(active?Mint:"#E2AB5F");
  Foot.Text=warning.Length>0?warning:$"{when:MM/dd}   {game.Start} 开局      购买匹配 {game.Buys.Count(x=>x.Matched)} / {game.Buys.Count}      "+(membership.Available?"会员 AI 可用":coach.Ready?coach.AI?"自带模型已配置":"离线教练":"本地教练未启动");
  Foot.ToolTip=path??"本地存档";GameIndex.Text=$"{which+1} / {games.Count}";
  if(game.Truncated&&warning==""){
   Status.ToolTip="本次 Power.log 已达到游戏的写入上限，缺失的回合无法恢复。请在本局结束后重启炉石，新日志将自动跟踪。";
   Foot.Text+="      本局结束后重启炉石以恢复记录";
  }else{
   Status.ToolTip=null;
   if(warning==""&&CapacityNotice() is {Length:>0} notice)Foot.Text=notice;
  }
  ReturnLive.Content=active?"正在跟踪":game.Truncated&&latest?"检查新日志":"跟踪最新";
  ReturnLive.IsEnabled=!active;
  Older.IsEnabled=which>0;Newer.IsEnabled=which+1<games.Count;
 }
 readonly Dictionary<string,string> written=[];
 void Persist(List<MatchData> list,DateTime date){
  if(!prefs.Archive||preview!=null)return;
  foreach(var g in list.Where(g=>g.Frames.Count>0)){
   var id=Archive.Key(date,g);string signature=$"{g.Frames.Count}/{g.Buys.Count}/{g.Fights.Count}/{g.Truncated}/{g.Closed}/{g.Choices.Count}";
   if(written.GetValueOrDefault(id)==signature)continue;
   try{Archive.Put(date,g);written[id]=signature;}
   catch{warning="存档写入失败，请检查本地可用空间。";}
  }
 }
 async void Poll(){
  if(closed||archived)return;
  if(busy){needsPoll=true;return;}
  busy=true;int operation=epoch;
  try{
   string? file=Find();
   if(file!=path||tail==null){
    path=file;tail=null;
    if(file==null||!File.Exists(file)){
     const string msg="等待炉石日志";
     if(WelcomeTitle.Text!=msg||frame!=null)Empty(msg,"启动炉石传说并进入酒馆战棋，或在设置里选择 Logs 目录。也可以直接打开已有的 Power.log。");
     return;
    }
     tail=new Tail(file);follow=true;warning="";ReadLimit();
     if(manual==null&&LogSettings.GameDir(prefs.Root) is string dir){
      var session=Directory.GetParent(file);
      if(session!=null&&session.Name.StartsWith("Hearthstone_",StringComparison.OrdinalIgnoreCase)&&
         File.GetLastWriteTimeUtc(Path.Combine(dir,"client.config"))>session.CreationTimeUtc)
       changedLog=file;
     }
    Empty("正在解析对局","正在整理商店、场面和公开交战记录。");
   }
   var local=tail;
   if(!File.Exists(file)){tail=null;Empty("日志文件已移动","等待新的 Power.log，已有局面可在对局复盘中查看。");return;}
   var date=File.GetLastWriteTime(file);
   var fresh=await Task.Run(local.Pump);
   if(local!=tail||operation!=epoch||closed)return;
   if(fresh==null){
    bool was=active;DisplayStatus();if(was!=active){
     if(pendingOptions!=LiveOptions())ShowStep(index);
     RefreshOverlay();
    }
    return;
   }
   when=modified=date;
   if(fresh.Count==0){
    games=[];
    if(LimitReached)PauseForLogLimit();
    else Empty("等待酒馆战棋","已找到 Power.log，进入单人酒馆战棋后将自动显示牌桌。");
    return;
   }
   await Task.Run(()=>Persist(fresh,date));
   if(local!=tail||operation!=epoch||closed)return;
   games=fresh;
   int n=follow?games.Count-1:Math.Min(which,games.Count-1);
   Choose(n);
  }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException or System.Text.RegularExpressions.RegexMatchTimeoutException){
   if(operation==epoch){tail=null;Empty("暂时无法读取日志","请确认日志路径与读取权限。"+ex.Message);}
  }finally{
   busy=false;
   if(needsPoll&&!closed){needsPoll=false;_ = Dispatcher.BeginInvoke(Poll);}
  }
 }
 void Choose(int n){
  if(n<0||n>=games.Count)return;
  var old=game;which=n;game=games[n];
  if(LimitReached){PauseForLogLimit();return;}
  if(game.Frames.Count==0){
   Empty("选择英雄","候选英雄来自当前日志。选择后等待第一轮招募。",game);return;
  }
  if(old?.Start!=game.Start||old.Sequence!=game.Sequence){seat=0;autoAnswer=autoMark="";inspected=null;}
  ignore=true;Seek.Maximum=game.Frames.Count-1;ignore=false;
  ShowStep(follow?game.Frames.Count-1:index);
 }
 void ShowStep(int i){
  if(game==null||game.Frames.Count==0)return;
  index=Math.Clamp(i,0,game.Frames.Count-1);var f=game.Frames[index];
  var old=frame;frame=f;
  EmptySurface.Visibility=Visibility.Collapsed;PlaySurface.Visibility=Visibility.Visible;
  ((UIElement)SideScroll.Parent).Visibility=Visibility.Visible;Table.Children[1].Visibility=Visibility.Visible;
  DisplayStatus();
  Back.IsEnabled=index>0;Next.IsEnabled=index+1<game.Frames.Count;Play.IsEnabled=game.Frames.Count>1;
  ignore=true;Seek.Value=index;ignore=false;Step.Text=$"{index+1} / {game.Frames.Count}";Clock.Text=f.Time;
  RoundName.Text=$"第 {f.Round} 回合";
  Rounds.Children.Clear();
  var rounds=game.Frames.Select(x=>x.Round).Distinct().ToArray();
  var first=Math.Clamp(Array.IndexOf(rounds,f.Round)-5,0,Math.Max(0,rounds.Length-12));
  foreach(int r in rounds.Skip(first).Take(12)){
   int ix=game.Frames.FindIndex(x=>x.Round==r);
   var b=Small(r.ToString(),()=>Jump(ix),false,$"第 {r} 回合   {game.Frames[ix].Time}");
   b.MinWidth=32;b.Height=30;b.Padding=new(6,2,6,2);b.Margin=new(0,0,5,0);
   b.Background=B("#3D2826");b.BorderBrush=B("#735039");
   if(f.Round==r){b.Background=(Brush)FindResource("Gold");b.Foreground=B("#382017");b.FontWeight=FontWeights.Bold;}
   Rounds.Children.Add(b);
  }
  bool changed=!ReferenceEquals(f,old);
  bool optionsChanged=pendingOptions!=LiveOptions();
  if(changed||optionsChanged){
   planning?.Cancel();asking?.Cancel();waiting=false;answer="";plan=null;planError="";inspected=null;
   if(old?.Round!=f.Round){autoAnswer="";automatic?.Cancel();}
   pendingOptions=LiveOptions();RenderTable();RenderSide();Analyze();
  }
  if(page==1&&changed)Opponents();
  if(page==2&&changed&&!playback.IsEnabled)Timeline();
  RefreshOverlay();
  if(index==game.Frames.Count-1)Stop();
 }
 Choice? pendingOptions;
 Choice? LiveOptions()=>active&&game?.Choosing==true&&game.Choices.LastOrDefault() is Choice c&&c.Options.Length>0?c:null;
 object Request(string question="")=>Coach.Payload(frame!,game!.Hero,game.Encounter(frame!.NextSeat,frame.Round),question,pendingOptions?.Options);
 async void Analyze(){
  if(frame==null)return;
  planning?.Cancel();var cts=planning=new();var f=frame;
  try{
   if(!coach.Ready)throw new IOException();
   var result=await coach.Analyze(Request(),cts.Token);
   if(cts.IsCancellationRequested||closed||frame!=f)return;
   plan=result;planError="";
  }catch{
   if(cts.IsCancellationRequested||closed||frame!=f)return;
   plan=null;planError="教练服务未连接。请确认 coach.exe 和 Tavern.exe 位于同一目录。";
  }
  UpdateRows();if(!waiting)RenderSide();RefreshOverlay();
  bool platformAuto=memberAI&&membership.Available;
  if(!active||(memberAI?!platformAuto:!coach.AI||!prefs.AutoAI)||game==null||game.InCombat||game.Choosing||!follow||pendingOptions!=null)return;
  string key=game.Start+"/"+game.Sequence+"/"+f.Round;
  if(autoMark==key)return;
  autoMark=key;automatic?.Cancel();var token=(automatic=new()).Token;
  try{
   var req=Request("给出本轮开局的操作顺序和站位建议。");
   var review=platformAuto?await membership.Ask(req,token):await coach.Ask(req,token);
   if(token.IsCancellationRequested||closed||key!=autoMark)return;
   autoAnswer=review;
   }catch(AccountError ex){if(token.IsCancellationRequested||closed)return;autoAnswer=ex.Message;_=RefreshProfile(false);}
   catch{if(token.IsCancellationRequested||closed)return;autoAnswer="模型请求未完成，当前继续用本地建议。";}
  if(pane==0&&!waiting)RenderSide();RefreshOverlay();
 }
 void Jump(int i){Stop();follow=false;ShowStep(i);}
 void Open(object s,RoutedEventArgs e){
  var dialog=new OpenFileDialog{Filter="炉石日志|*.log|文本|*.txt",Title="打开 Power.log"};
  if(dialog.ShowDialog(this)!=true)return;
  SourceFile(dialog.FileName);
 }
 void SourceFile(string? adviceSource){
  epoch++;CancelWork();archived=false;manual=adviceSource;tail=null;path=null;follow=true;seat=0;warning="";
  Navigate(0);Poll();
 }
 void Latest(object s,RoutedEventArgs e){
  if(manual!=null||archived||tail==null||games.Count==0){SourceFile(null);return;}
  Stop();follow=true;Choose(games.Count-1);Poll();
 }
 void Previous(object s,RoutedEventArgs e)=>Jump(index-1);
 void Forward(object s,RoutedEventArgs e)=>Jump(index+1);
 void OlderGame(object s,RoutedEventArgs e){Stop();index=0;follow=false;Choose(which-1);}
 void NewerGame(object s,RoutedEventArgs e){Stop();index=0;follow=false;Choose(which+1);}
 void SeekFrame(object s,RoutedPropertyChangedEventArgs<double> e){if(!ignore&&game!=null)Jump((int)Math.Round(e.NewValue));}
 void Stop(){playback.Stop();Play.Content="\uE768";}
 void TogglePlay(object s,RoutedEventArgs e){
  if(playback.IsEnabled){Stop();return;}
  if(game==null||game.Frames.Count<2)return;
  if(index+1>=game.Frames.Count)Jump(0);
  playback.Start();Play.Content="\uE769";follow=false;
 }
 void ChangeSpeed(object s,RoutedEventArgs e){
  speed=speed==4?1:speed*2;Speed.Content=$"{speed}×";playback.Interval=TimeSpan.FromMilliseconds(1550d/speed);
 }
}
