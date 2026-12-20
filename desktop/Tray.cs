using System.Windows;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace Tavern;
public partial class MainWindow {
 Forms.NotifyIcon? tray;
 Forms.ContextMenuStrip? trayMenu;
 Drawing.Icon? trayIcon;
 WindowState savedState=WindowState.Normal;
 bool initialized;
 void SetupTray(){
  if(tray!=null)return;
  try{
   using var stream=Application.GetResourceStream(new Uri("Style/mug.ico",UriKind.Relative)).Stream;
   using var source=new Drawing.Icon(stream,32,32);
   trayIcon=(Drawing.Icon)source.Clone();
   trayMenu=new Forms.ContextMenuStrip{ShowImageMargin=false};
   Forms.ToolStripItem Add(string title,Action action)=>trayMenu.Items.Add(title,null,(_,_)=>Dispatcher.InvokeAsync(()=>{if(!closed)action();}));
   Add("打开酒馆手记",ShowMain);
   var play=Add("启动炉石传说",OpenGame);
   Add("打开战网",OpenPlatform);
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   var toggle=Add("打开悬浮窗",()=>Float(this,new()));
   var click=Add("鼠标穿透",()=>SetThrough(!passthrough));
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   Add("我的钱包",()=>{ShowMain();Navigate(5);if(membership.SignedIn)_=RefreshProfile(true);});
   Add("日志与偏好设置",()=>{ShowMain();Navigate(4);});
   trayMenu.Items.Add(new Forms.ToolStripSeparator());
   Add("退出酒馆手记",Close);
   trayMenu.Opening+=(_,_)=>{
    RefreshGame(true);
    play.Text=launcher.State switch{GameState.Running=>"切回炉石传说",GameState.Starting=>"游戏启动中…",_=>"启动炉石传说"};
    play.Enabled=launcher.State!=GameState.Starting;
    toggle.Text=overlay==null?"打开悬浮窗":"关闭悬浮窗";
    click.Text=passthrough?"解除鼠标穿透":"启用鼠标穿透";
    click.Enabled=overlay!=null&&canClick;
   };
   tray=new Forms.NotifyIcon{Text="酒馆手记 · 点击打开，右键显示菜单",Icon=trayIcon,ContextMenuStrip=trayMenu,Visible=true};
   tray.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Left)Dispatcher.InvokeAsync(ShowMain);};
   StateChanged+=TrayStateChanged;
  }catch{DisposeTray();}
  TrayLabels();
 }
 void TrayLabels(){
  MinButton.ToolTip=tray!=null&&prefs.MinimizeToTray?"最小化到系统托盘":"最小化";
  ExitButton.ToolTip=tray!=null&&prefs.CloseToTray?"收进系统托盘":"退出酒馆手记";
 }
 void TrayStateChanged(object? sender,EventArgs e){
  if(WindowState==WindowState.Minimized){
   if(prefs.MinimizeToTray&&tray!=null&&!closed)HideToTray();
  }else savedState=WindowState;
 }
 void HideToTray(){
  if(tray==null||closed)return;
  Hide();
 }
 internal void ShowMain(){
  if(closed)return;
  if(WindowState==WindowState.Minimized)WindowState=savedState;
  if(!IsVisible)Show();
  Activate();
 }
 void DisposeTray(){
  StateChanged-=TrayStateChanged;
  if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
  trayMenu?.Dispose();trayMenu=null;
  trayIcon?.Dispose();trayIcon=null;
 }
}
