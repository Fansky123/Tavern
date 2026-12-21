using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow {
 void SetRecommendedLog(object sender,RoutedEventArgs e){
  if(LogSettings.GameDir(prefs.Root) is string dir)ChangeLimit(dir,false);
 }
 bool ChangeLimit(string dir,bool restore,int sizeMB=LogSettings.RecommendedMB){
  if(preview!=null)return false;
  try{
   var old=LogSettings.State(dir);
   string message=restore?"恢复酒馆手记首次修改前的日志设置。":
    $"将单个日志文件的上限从「{old.Label}」改为 {sizeMB} MB。\n"+
    "连续对局共用同一个文件。日志按实际需要增长，可能占用更多磁盘空间。\n"+
    (old.Restore?"保留原始备份。":"备份原设置。")+$"在 client.config 的 [Log] 段写入 FileSizeLimit.Int={sizeMB*1024}。";
   message+="\n\n下次启动炉石生效。正在对局时请等本局结束再重启。\n\n"+dir;
   if(MessageBox.Show(this,message,"确认日志设置",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return false;
   if(LogSettings.State(dir)!=old)throw new IOException("日志设置刚刚发生变化，请重新确认。");
   LogSettings.Toggle(dir,restore,sizeMB);
   changedLog=manual==null?path:null;ReadLimit();
   if(LimitReached)PauseForLogLimit();
   else{
    DisplayStatus();RefreshOverlay();
    Foot.Text="日志设置已保存，下次启动炉石生效。";
   }
   return true;
  }catch(Exception ex){
   MessageBox.Show(this,ex.Message,"未能修改日志设置",MessageBoxButton.OK,MessageBoxImage.Warning);
   return false;
  }
 }
 void SettingsPage(){
  Header("偏好设置","炉石日志配置单独确认，其余偏好点击「保存设置」。");
  var left=Vertical();var right=Vertical();
  CheckBox Check(string text,bool value)=>new(){Foreground=B(Cream),IsChecked=value,Content=Tx(text,14,Cream),VerticalContentAlignment=VerticalAlignment.Center,Margin=new(0,5,0,5),Cursor=System.Windows.Input.Cursors.Hand};
  var root=new TextBox{Text=prefs.Root};
  var choose=Small("浏览…",()=>{
   var dlg=new OpenFolderDialog{Title="选择炉石传说的 Logs 文件夹"};
   if(dlg.ShowDialog(this)==true)root.Text=dlg.FolderName;
  });
  choose.Margin=new(8,0,0,0);
  var archive=Check("自动将对局快照保存在本机",prefs.Archive);
  var remember=Check("根据本机历史给出个性化建议",prefs.Remember);
  var share=Check("手动向 AI 提问时附上习惯摘要",prefs.ShareHabits);
  var speak=Check("实时对局中播报关键建议",prefs.Speak);
  void UpdateMemory(){
   remember.IsEnabled=archive.IsChecked==true;
   share.IsEnabled=remember.IsEnabled&&remember.IsChecked==true;
   if(!share.IsEnabled)share.IsChecked=false;
  }
  UpdateMemory();remember.Click+=(_,_)=>UpdateMemory();archive.Click+=(_,_)=>UpdateMemory();
  var show=Check("启动酒馆手记时打开悬浮窗",prefs.AutoOverlay);
  var compact=Check("使用精简悬浮窗",prefs.Compact);
  var trayMin=Check("最小化时收进系统托盘",prefs.MinimizeToTray);
  var trayClose=Check("关闭主窗口时收进托盘，保留悬浮窗",prefs.CloseToTray);
  var opacity=new Slider{Minimum=50,Maximum=100,Value=prefs.Opacity*100,Margin=new(0,6,5,4),TickFrequency=1,IsSnapToTickEnabled=true};
  var percent=One($"{opacity.Value:F0}%",14,Mint,true,52);
  opacity.ValueChanged+=(_,_)=>percent.Text=$"{opacity.Value:F0}%";
  var endpoint=new TextBox{Text=prefs.Endpoint,MaxLength=320};
  var model=new TextBox{Text=prefs.Model,MaxLength=150};
  var password=new PasswordBox{Password=prefs.SessionKey,MaxLength=2500,Background=B("#281B22"),Foreground=B(Cream),CaretBrush=B(Cream),BorderBrush=B("#986840"),Padding=new(11,7,11,7)};
  var saveKey=Check("仅为当前 Windows 用户加密保存密钥",prefs.ProtectedKey!="");
  var auto=Check("本次启动期间，每轮招募自动请求一次模型建议",prefs.AutoAI);
  endpoint.TextChanged+=(_,_)=>{password.Clear();saveKey.IsChecked=false;auto.IsChecked=false;};
  void L(UIElement el)=>left.Children.Add(el);
  void R(UIElement el)=>right.Children.Add(el);
  L(TitleText("日志与存档",23));L(Tx("炉石日志目录",14,Soft,false,9,6));L(Split(root,choose));
  L(Tx("请选择 Logs 文件夹，或包含 Power.log 的对局目录。运行中仅以只读方式跟踪。",13,Soft,false,6,8));
  L(archive);
  var location=Tx(Path.Combine(Preferences.DirectoryPath,"Replays"),12.5,Soft,false,2,4);
  L(location);
  L(Divider(10,10));
  L(Split(TitleText("教练记忆",21),Small("我的战绩",()=>Navigate(6))));
  L(remember);L(share);
  var memoryInfo=Tx("只统计最近 30 局可评分记录。选择重新统计会保留对局存档，不影响战绩。自动分析不附历史摘要。",13,Soft,false,4,7);
  L(memoryInfo);
  L(Small("从现在重新统计",()=>{
   if(preview!=null)return;
   prefs.ForgetBefore=DateTime.Now;
   memoryInfo.Text=prefs.Save()?"已重新开始统计，原有对局存档和战绩保留。":"未能保存设置，重新统计仅本次有效。";
  }));
  L(Divider(12,12));
  var voiceInfo=Tx("使用 Windows 本地语音，每轮招募或独立选牌最多播报一次。回放时静音，不会额外请求 AI。",13,Soft,false,3,7);
  L(Split(TitleText("语音教练",21),Small("试听",()=>{
   if(preview==null)voiceInfo.Text=speaker.Say("酒馆手记，下一轮记得检查站位。")?"正在试听本地语音。请保存设置以应用开关。":"播放失败，请检查 Windows 语音包和输出设备。";
  })));
  L(speak);L(voiceInfo);L(Divider(8,9));
  var health=Tx("",13,Mint,false,6,6);
  var power=Horizontal();L(power);
  void RefreshPower(){
   bool enabled=LogSettings.HasPower(),restore=File.Exists(Path.Combine(LogSettings.PowerFolder,"log.config.tavern.sha256"));
   power.Children.Clear();
   health.Text=enabled?"详细 Power 日志已配置":"尚未启用详细 Power 日志";
   health.Foreground=B(enabled?Mint:Honey);health.Margin=new(0,5,12,5);power.Children.Add(health);
   if(enabled&&!restore)return;
   power.Children.Add(Small(restore?"还原详细日志":"启用详细日志",()=>{
    if(preview!=null)return;
    var prompt=restore?"恢复手记修改前的 log.config。":"备份炉石 log.config 并启用 Power 对局记录，供客户端读取牌桌。日志会占用磁盘空间。";
    if(MessageBox.Show(this,prompt+"\n\n下次启动炉石生效。正在对局时请等本局结束。\n"+LogSettings.PowerFolder,"确认日志设置",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
    try{LogSettings.SetPower(LogSettings.PowerFolder,restore);RefreshPower();Foot.Text="详细日志设置已保存，下次启动炉石生效。";}
    catch(Exception ex){MessageBox.Show(this,ex.Message,"未能修改详细日志");}
   }));
  }
  RefreshPower();
  var gameFolder=LogSettings.GameDir(prefs.Root);
  if(gameFolder!=null){
   var limits=Vertical();L(limits);
   void LimitControls(){
    limits.Children.Clear();
    void Change(bool restore,int size=LogSettings.RecommendedMB){
     if(root.Text.Trim()!=prefs.Root){health.Text="请先保存新的日志目录。";return;}
     if(ChangeLimit(gameFolder,restore,size))LimitControls();
    }
    try{
     var state=LogSettings.State(gameFolder);
     string used=manual==null&&!archived&&tail!=null?$"    ·    已写 {tail.Offset/1048576d:F1} MB":"";
     var label=Tx("单文件上限    "+state.Label+used,14,Honey,true);label.Margin=new(0,0,12,0);
     var actions=Horizontal(label);
     if(state.Restore)actions.Children.Add(Small("还原日志上限",()=>Change(true)));
     limits.Children.Add(actions);
     var choices=new WrapPanel{Margin=new(0,6,0,0)};
     foreach(int size in LogSettings.Sizes){
      var current=state.KB==size*1024;
      var option=Small(size+" MB"+(size==LogSettings.RecommendedMB?" 推荐":""),()=>Change(false,size),current);
      option.Margin=new(0,0,7,3);option.ToolTip=current?"当前设置":"将上限设为 "+size+" MB";
      option.IsHitTestVisible=!current;option.Focusable=!current;choices.Children.Add(option);
     }
     limits.Children.Add(choices);
     limits.Children.Add(Tx("连续对局共用同一份日志。修改后下次启动炉石生效。",12.5,Soft,false,4));
    }catch{limits.Children.Add(Tx("无法读取炉石目录中的 client.config。",13,Soft));}
   }
   LimitControls();
  }else L(Tx("选择炉石安装目录内的 Logs 文件夹并保存，即可设置日志大小。",13,Honey));
  L(Divider(15,13));L(TitleText("悬浮窗",23));L(show);L(compact);
  L(Tx("不透明度",14,Soft,false,8));L(Split(opacity,percent));
  L(Tx("Ctrl + Alt + T    显示或隐藏悬浮窗"+(canToggle||preview!=null?"":"（快捷键已被占用）"),14,Honey,false,10));
  L(Tx("Ctrl + Alt + L    切换鼠标穿透"+(canClick||preview!=null?"":"（快捷键已被占用）"),14,Honey,false,4));
  L(Tx("拖动悬浮窗标题可以调整位置。建议使用窗口化或无边框模式。",13,Soft,false,6));
  R(TitleText("系统托盘",23));R(trayMin);R(trayClose);
  R(Tx("点击托盘图标恢复主窗口，右键可开关悬浮窗或完全退出。",13,Soft,false,3,6));
  R(Divider(10,12));
  R(Split(TitleText("个人模型接口",23),Small("我的钱包",()=>Members(this,new()),true)));
  R(Tx("使用平台 AI 无需填写个人密钥。这里仅用于自带接口。",13,Soft,false,4,3));
  R(Tx("兼容 Chat Completions 的 HTTPS 接口地址",14,Soft,false,9,6));R(endpoint);
  R(Tx("模型名称",14,Soft,false,10,6));R(model);
  R(Tx("API 密钥",14,Soft,false,10,6));R(password);
  R(Tx("修改服务地址会清空密钥。未勾选加密保存时，手动输入的密钥只用于本次启动。",13,Soft,false,7,6));
  R(saveKey);R(auto);
  R(Tx("联网时发送当前英雄、回合、公开牌面、费用和问题，可能产生模型费用。原始日志和玩家账号不会上传。",13,Soft,false,8,8));
  var info=Tx("",14,Mint,false,6,5);R(info);
  var save=Act("保存设置",()=>{});
  save.Background=(Brush)FindResource("Aqua");save.Padding=new(20,9,20,9);
  save.Click+=async(_,_)=>{
   string url=endpoint.Text.Trim().TrimEnd('/'),id=model.Text.Trim(),key=password.Password.Trim(),folder=root.Text.Trim().Trim('"');
   void Error(string message){info.Text=message;info.Foreground=B("#FFBB94");}
   if(folder!=prefs.Root&&!Directory.Exists(folder)){Error("找不到所选目录，请重新选择。");return;}
   if(!Uri.TryCreate(url,UriKind.Absolute,out var u)||u.Scheme!="https"||u.UserInfo!=""||u.Query!=""||u.Fragment!=""||u.Host==""){
    Error("请填写 HTTPS 服务地址，不要包含账号、密钥或查询参数。");return;
   }
   if((key!=""&&id=="")||auto.IsChecked==true&&(key==""||id=="")){Error("启用模型前请填写模型名称和密钥。");return;}
   save.IsEnabled=false;
   try{
    bool reload=folder!=prefs.Root;
    prefs.Configure(url,id,key,saveKey.IsChecked==true);
    prefs.Root=folder;prefs.Archive=archive.IsChecked==true;prefs.AutoOverlay=show.IsChecked==true;
    prefs.Speak=speak.IsChecked==true;prefs.Remember=remember.IsChecked==true;
    prefs.ShareHabits=share.IsEnabled&&share.IsChecked==true;
    if(!prefs.Speak)speaker.Stop();
    prefs.Compact=compact.IsChecked==true;prefs.Opacity=opacity.Value/100;
    prefs.CloseToTray=trayClose.IsChecked==true;prefs.MinimizeToTray=trayMin.IsChecked==true;TrayLabels();
    prefs.AutoAI=auto.IsChecked==true;
    if(prefs.AutoAI&&MemberAuto)prefs.DecisionAutoFor=prefs.MemberAutoFor="";
    if(preview==null&&!prefs.Save()){Error("设置未能写入磁盘，当前仅本次有效。");return;}
    CancelWork();answer="";adviceSource=membership.Available?AdviceSource.Member:AdviceSource.Local;RefreshOverlay();
    await StartCoach();
    if(!coach.Ready){Error("设置已保存，本地服务连接失败。请检查 coach.exe。");return;}
    info.Text="设置已保存。"+(coach.AI?"已加载模型配置，尚未向服务发送问题。":"正在使用离线教练。");info.Foreground=B(Mint);
    if(reload){ReadLimit();SourceFile(null);Navigate(4);}else if(frame!=null){DisplayStatus();Analyze();}
   }catch{Error("保存失败，请检查本机加密或目录权限。");}
   finally{save.IsEnabled=true;}
  };
  R(Horizontal(save,Act("仅使用离线教练",()=>{auto.IsChecked=false;saveKey.IsChecked=false;password.Clear();model.Text="";info.Text="请保存设置以启用离线模式。";},true)));
  var a=Box(left,"#502B1A1D","#916445",18);var b=Box(right,"#502B1A1D","#916445",18);
  var view=new Grid();view.ColumnDefinitions.Add(new());view.ColumnDefinitions.Add(new(){Width=new GridLength(18)});view.ColumnDefinitions.Add(new());Grid.SetColumn(b,2);view.Children.Add(a);view.Children.Add(b);
  Stage.Children.Add(Scroll(view));
 }
}
