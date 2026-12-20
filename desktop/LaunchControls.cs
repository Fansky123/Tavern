using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Tavern;

public partial class MainWindow {
 readonly GameLauncher launcher=new(new LaunchHost());
 void RefreshGame(bool now=false){
  var state=launcher.Refresh(now);
  string title=state switch{GameState.Running=>"切回炉石",GameState.Starting=>"启动中…",_=>"启动炉石"};
  LaunchLabel.Text=title;
  AutomationProperties.SetName(LaunchButton,title);
  LaunchButton.IsEnabled=state!=GameState.Starting;
  ToolTipService.SetShowOnDisabled(LaunchButton,true);
  LaunchButton.ToolTip=state switch{
   GameState.Running=>"切回正在运行的炉石传说",
   GameState.Starting=>"已请求启动，请在战网中完成登录或更新",
   _=>"通过战网启动炉石传说"};
 }
 void LaunchGame(object sender,RoutedEventArgs e)=>OpenGame();
 void LaunchPlatform(object sender,RoutedEventArgs e)=>OpenPlatform();
 void OpenGame(){
  var error=launcher.OpenGame();
  RefreshGame();
  if(error!=null)LaunchError(error);
 }
 void OpenPlatform(){
  if(launcher.OpenPlatform() is {} error)LaunchError(error);
 }
 void LaunchError(string message){
  ShowMain();
  MessageBox.Show(this,message,"酒馆手记",MessageBoxButton.OK,MessageBoxImage.Information);
 }
}
