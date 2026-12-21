using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Input;
using static Tavern.Ui;
namespace Tavern;
public partial class MainWindow {
 Window? overlay;
 bool passthrough,canToggle,canClick;
 IntPtr handle;
 HwndSource? source;
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint vk);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern nint GetStyle(IntPtr hwnd,int n);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]static extern nint SetStyle(IntPtr hwnd,int n,nint style);
 void SetupHotkeys(){
  handle=new WindowInteropHelper(this).Handle;
  source=HwndSource.FromHwnd(handle);source?.AddHook(Hook);
  canToggle=RegisterHotKey(handle,6271,0x4003,0x54);
  canClick=RegisterHotKey(handle,6272,0x4003,0x4C);
 }
 void ReleaseHotkeys(){
  if(canToggle)UnregisterHotKey(handle,6271);
  if(canClick)UnregisterHotKey(handle,6272);
  source?.RemoveHook(Hook);
 }
 IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
  if(msg==0x312){
   if(w==6271){Float(this,new());handled=true;}
   if(w==6272&&overlay!=null){SetThrough(!passthrough);handled=true;}
  }
  return IntPtr.Zero;
 }
 void SetThrough(bool enabled){
  if(overlay==null||(!canClick&&enabled&&preview==null))return;
  var h=new WindowInteropHelper(overlay).Handle;
  if(h==IntPtr.Zero)return;
  var style=GetStyle(h,-20);
  SetStyle(h,-20,enabled?style|0x20:style&~0x20);
  passthrough=(GetStyle(h,-20)&0x20)!=0;RefreshOverlay();
 }
 void Float(object s,RoutedEventArgs e){
  if(overlay!=null){overlay.Close();return;}
  var screen=SystemParameters.WorkArea;
  var win=overlay=new Window{
   Title="酒馆手记 · 悬浮窗",Width=342,MaxHeight=screen.Height-35,SizeToContent=SizeToContent.Height,
   WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
   Background=Brushes.Transparent,Topmost=true,ShowActivated=false,ShowInTaskbar=false,
   FontFamily=FontFamily,FontSize=14,UseLayoutRounding=true,Opacity=prefs.Opacity,
   Left=Math.Clamp(prefs.Left??screen.Right-360,screen.Left,Math.Max(screen.Left,screen.Right-342)),
   Top=Math.Clamp(prefs.Top??screen.Top+85,screen.Top,Math.Max(screen.Top,screen.Bottom-270))
  };
  foreach(object key in Resources.Keys)win.Resources[key]=Resources[key];
  win.Closed+=delegate{
   prefs.Left=win.Left;prefs.Top=win.Top;passthrough=false;overlay=null;
   FloatLabel.Text="打开悬浮窗";
  };
  win.SizeChanged+=delegate{if(win.Top+win.ActualHeight>screen.Bottom)win.Top=Math.Max(screen.Top,screen.Bottom-win.ActualHeight-4);};
  RefreshOverlay();win.Show();FloatLabel.Text="关闭悬浮窗";
 }
 void RefreshOverlay(){
  if(overlay==null)return;
  var win=overlay;
  win.Opacity=prefs.Opacity;
  var content=new DockPanel();
  var drag=Horizontal(Sigil("mug",31),TitleText(" 酒馆手记",19));
  drag.Background=Brushes.Transparent;drag.Cursor=Cursors.SizeAll;
  drag.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==MouseButtonState.Pressed&&overlay==win)win.DragMove();};
  var lockBtn=Act(Glyph(passthrough?"\uE72E":"\uE785",14,Mint),()=>SetThrough(!passthrough),true,canClick?"鼠标穿透   Ctrl + Alt + L":"快捷键已被占用");
  lockBtn.IsEnabled=canClick||preview!=null;
  var compact=Act(Glyph(prefs.Compact?"\uE70D":"\uE70E",14),()=>{prefs.Compact=!prefs.Compact;RefreshOverlay();},true,"切换精简模式");
  var close=Act(Glyph("\uE8BB",13),win.Close,true,"关闭悬浮窗");
  var head=Split(drag,Horizontal(lockBtn,compact,close));
  head.Margin=new(0,0,0,6);DockPanel.SetDock(head,Dock.Top);content.Children.Add(head);
  var body=Vertical();
  void Add(UIElement v)=>body.Children.Add(v);
  if(passthrough)Add(Tx("鼠标已穿透    Ctrl + Alt + L 解除",12,Mint,true,0,7));
  if(CapacityNotice() is {Length:>0} notice)Add(Tx(notice,12.5,Honey,false,0,6));
  if(frame is Frame f&&game!=null){
   f=VisibleFrame;
   string detail=pendingOptions!=null?$"{pendingOptions.Options.Length} 项可选":Paused?"上次记录":$"约 {Num(f.Gold)} 金";
   Add(Split(One($"第 {f.Round} 回合    {f.Tier} 本    {detail}",14,Cream,true),One(presence,12,active?Mint:Honey)));
   Add(Divider(8,8,"#A2765031"));
   ReviewPanel(Add,true);
   if(!Paused){
    Add(Tx(plan?.Title??(planError!=""?"本地服务未连接":"正在分析牌桌…"),17,Mint,true,0,4));
    if(plan!=null){
     if(!prefs.Compact)Add(Tx(plan.Reason,13.5,Cream,false,0,6));
     if(pendingOptions!=null)Add(Tx("可选    "+string.Join("、",pendingOptions.Options.Select(Catalog.Name)),13,Honey,false,0,6));
     else if(plan.Picks.Length>0){
      var shortlist=Vertical();
      foreach(var p in plan.Picks.Take(prefs.Compact?1:2)){
       var c=f.Shop[p.Index];var thumb=Portrait(c.Code,33,Catalog.Find(c.Code).Golden);thumb.Margin=new(0,0,9,0);
       var line=Split(Horizontal(thumb,One(Catalog.Name(c),14,Cream,true,164)),One((p.Cost==null?"":p.Cost+" 金   ")+p.Label,12,Honey,true));
       line.Margin=new(0,3,0,3);shortlist.Children.Add(line);
      }
      Add(shortlist);
     }
     if(pendingOptions==null)Add(Tx(plan.Economy,13,Honey,false,5,0));
      if(pendingOptions==null&&f.NextSeat>0&&simulation.Evaluate(game,f) is {Source:not null} intel){
       Add(Tx(intel.Label+"   "+(intel.Estimate?.Summary??"仅供站位参考"),13,Honey,true,7,2));
       Add(Tx(intel.Warning,13,Cream));
       if(intel.Estimate!=null)Add(Tx("沿用旧阵容，未计召唤、亡语等效果。",12,Soft,false,3));
      }
      if(!prefs.Compact&&pendingOptions==null){
       Add(Tx("阵容    "+Pivot.Plan(f).Direction,13,Mint,true,5));
      Add(Tx(plan.Position,13.5,Cream,false,5,0));
      if(f.Next!=null){
       Add(Divider(9,8,"#A2765031"));
       string rival=f.Next.Out?"残影":$"{Num(f.Next.Tier)} 本";
       Add(Tx($"下轮    {Catalog.Name(f.Next.Code)}    {rival}",14,Mint,true));
       Add(Tx(plan.Risk,13,Soft,false,3,0));
      }
      Add(Divider(9,8,"#A2765031"));
      void Strip(string label,Piece[] items){
       if(items.Length==0)return;
       var cards=Horizontal();
       foreach(Piece p in items){
        var c=Catalog.Find(p.Code);
        var art=Portrait(p.Code,items.Length>7?25:32,c.Golden,!c.Minion,p.Shield);
        art.ToolTip=c.Name+"   "+Catalog.Stats(p)+"\n"+c.Text;
        art.Margin=new(1.8,0,1.8,0);cards.Children.Add(art);
       }
       var strip=Horizontal(One(label,12,Soft,true,44),cards);
       strip.Margin=new(0,2,0,2);Add(strip);
      }
      Strip("酒馆",f.Shop);Strip("战队",f.Board);Strip("手牌",f.Hand);
     }
    }
   }
  }else{
   Add(Tx(WelcomeTitle.Text,16,LimitReached?Honey:Mint,true));
   if(pendingOptions is {Heroes:true} choices){
    Add(Divider(8,8,"#A2765031"));
    ReviewPanel(Add,true);
    foreach(string id in choices.Options){
     var hero=Catalog.Find(id);Add(Tx(hero.Name,14,Honey,true,7,1));Add(Tx(hero.Power,13,Soft));
    }
   }else Add(Tx(WelcomeText.Text,13,Soft,false,4));
  }
  var scroll=Scroll(body);scroll.MaxHeight=Math.Max(170,win.MaxHeight-82);content.Children.Add(scroll);
  var root=Box(content,"#FF21151B","#D89C51",13,9,1.5);
  root.Background=Fade("#392225","#21181E","#15161A");win.Content=root;
 }
}
