using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow {
 void SettingsPage(){
  Header("偏好设置","修改后点「保存设置」。本地教练无需联网，模型服务按需开启。");
  var left=Vertical();var right=Vertical();
  CheckBox Check(string text,bool value)=>new(){Foreground=B(Cream),IsChecked=value,Content=Tx(text,14,Cream),VerticalContentAlignment=VerticalAlignment.Center,Margin=new(0,5,0,5),Cursor=System.Windows.Input.Cursors.Hand};
  var root=new TextBox{Text=prefs.Root};
  var choose=Small("浏览…",()=>{
   var dlg=new OpenFolderDialog{Title="选择炉石传说的 Logs 文件夹"};
   if(dlg.ShowDialog(this)==true)root.Text=dlg.FolderName;
  });
  choose.Margin=new(8,0,0,0);
  var archive=Check("自动将对局快照保存在本机",prefs.Archive);
  var show=Check("启动酒馆手记时打开悬浮窗",prefs.AutoOverlay);
  var compact=Check("使用精简悬浮窗",prefs.Compact);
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
  var health=Tx(LogSettings.HasPower()?"已检测到详细 Power 日志配置。":"未检测到详细 Power 日志。可先打开已有的 Power.log。",13,Mint,false,7,6);
  L(health);
  var gameFolder=LogSettings.GameDir(prefs.Root);
  if(gameFolder!=null){
   try{
    var state=LogSettings.State(gameFolder);
    bool restore=state.Restore;
    var toggle=Small(restore?"还原日志上限":state.Enabled?"已配置长日志":"启用长日志",()=>{
     if(preview!=null)return;
     if(root.Text.Trim()!=prefs.Root){health.Text="请先保存新的日志目录。";return;}
     var message=restore?"还原酒馆手记改动前的 client.config。下次启动炉石生效。":
       "将备份并修改炉石目录下的 client.config，写入 [Log] 下的 FileSizeLimit.Int=-1。\n\n这可能明显增加日志占用。请在对局结束后重启炉石，实际写入上限取决于游戏版本。\n\n"+gameFolder;
     if(MessageBox.Show(this,message,"确认日志设置",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
     try{LogSettings.Toggle(gameFolder,restore);SettingsPage();}
     catch(Exception e){health.Text=e.Message;}
    });
    toggle.IsEnabled=restore||!state.Enabled;
    toggle.HorizontalAlignment=HorizontalAlignment.Left;
    var sub=Tx(state.Enabled?"已设置长日志，重启炉石后生效。":"日志截断时可选，会增加磁盘占用。",12.5,Soft);
    L(Horizontal(toggle,sub));
   }catch{L(Tx("无法读取炉石目录中的 client.config。",13,Soft));}
  }
  L(Divider(15,13));L(TitleText("悬浮窗",23));L(show);L(compact);
  L(Tx("不透明度",14,Soft,false,8));L(Split(opacity,percent));
  L(Tx("Ctrl + Alt + T    显示或隐藏悬浮窗"+(canToggle||preview!=null?"":"（快捷键已被占用）"),14,Honey,false,10));
  L(Tx("Ctrl + Alt + L    切换鼠标穿透"+(canClick||preview!=null?"":"（快捷键已被占用）"),14,Honey,false,4));
  L(Tx("拖动悬浮窗标题可以调整位置。建议使用窗口化或无边框模式。",13,Soft,false,6));
  R(Split(TitleText("个人模型接口",23),Small("会员中心",()=>Members(this,new()),true)));
  R(Tx("使用会员 AI 无需填写个人密钥。这里仅用于自带接口。",13,Soft,false,4,3));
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
    prefs.Compact=compact.IsChecked==true;prefs.Opacity=opacity.Value/100;
    prefs.AutoAI=auto.IsChecked==true;
    if(prefs.AutoAI)memberAI=false;
    if(preview==null&&!prefs.Save()){Error("设置未能写入磁盘，当前仅本次有效。");return;}
    CancelWork();answer=autoAnswer="";adviceSource=AdviceSource.Local;RefreshOverlay();
    await StartCoach();
    if(!coach.Ready){Error("设置已保存，本地服务连接失败。请检查 coach.exe。");return;}
    info.Text="设置已保存。"+(coach.AI?"已加载模型配置，尚未向服务发送问题。":"正在使用离线教练。");info.Foreground=B(Mint);
    if(reload)SourceFile(null);else if(frame!=null){DisplayStatus();Analyze();}
   }catch{Error("保存失败，请检查本机加密或目录权限。");}
   finally{save.IsEnabled=true;}
  };
  R(Horizontal(save,Act("仅使用离线教练",()=>{auto.IsChecked=false;saveKey.IsChecked=false;password.Clear();model.Text="";info.Text="请保存设置以启用离线模式。";},true)));
  var a=Box(left,"#502B1A1D","#916445",18);var b=Box(right,"#502B1A1D","#916445",18);
  var view=new Grid();view.ColumnDefinitions.Add(new());view.ColumnDefinitions.Add(new(){Width=new GridLength(18)});view.ColumnDefinitions.Add(new());Grid.SetColumn(b,2);view.Children.Add(a);view.Children.Add(b);
  Stage.Children.Add(Scroll(view));
 }
}
