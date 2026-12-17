using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow{
 bool regMode,showPassword;
 string accountMessage="",lastName="";
 int orderPage=1;
 Orders? loadedOrders;
 readonly Dictionary<string,string> purchaseIds=[];
 static string MemberName(string tier)=>tier switch{"premium"=>"高级会员","standard"=>"普通会员",_=>"免费用户"};
 static string LocalTime(long unix)=>unix>0?DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("yyyy-MM-dd HH:mm"):"—";
 static string Price(int amount)=>amount>0?"¥"+(amount/100m).ToString("F2"):"待定价";
 void Identity(){
  var current=membership.Current;
  MemberLabel.Text=current==null?(membership.SignedIn?"会员中心":"登录 / 会员"):MemberName(current.User.Tier);
  MemberButton.ToolTip=current==null?"登录或开通会员":current.User.Name+"   "+current.Model;
  ModelState.Text=membership.Available?MemberName(current!.User.Tier):coach.Ready?coach.AI?"个人接口":"本地分析":"服务未启动";
  if(!membership.Available&&reviewMember)ClearReview();
 }
 void Members(object s,RoutedEventArgs e){
  orderPage=1;regMode=showPassword=false;accountMessage="";
  Navigate(page==5?0:5);if(page==5&&membership.SignedIn)_=RefreshProfile(true);
 }
 async Task RefreshProfile(bool history){
  var previous=membership.Current;
  try{
   if(membership.SignedIn)await membership.Refresh();
   if(history&&membership.SignedIn)loadedOrders=await membership.History(orderPage);
   accountMessage="";
  }catch(AccountError ex){accountMessage=ex.Message;}
  catch{accountMessage="会员信息读取失败，请稍后刷新。";}
  if(closed)return;
  Identity();
  if(!membership.SignedIn){loadedOrders=null;purchaseIds.Clear();}
  if(membership.Available&&previous?.User.ID!=membership.Current?.User.ID)adviceSource=AdviceSource.Member;
  if(!membership.Available&&adviceSource==AdviceSource.Member)adviceSource=AdviceSource.Local;
  if(page==5&&!showPassword&&(history||previous!=membership.Current))MemberPage();
  if(previous!=membership.Current||history)RefreshReview();
  TryAutoReview();
 }
 void ResetAccount(){
  CancelWork();adviceSource=AdviceSource.Local;showPassword=regMode=false;
  autoMark=answer=autoAnswer="";loadedOrders=null;purchaseIds.Clear();orderPage=1;Identity();
  if(frame!=null){RenderSide();RefreshOverlay();if(plan==null)Analyze();}
 }
 async Task ExitAccount(){
  try{await membership.Logout();accountMessage="已退出登录。";}catch{accountMessage="已从本机退出登录。后台会话可能尚未撤销。";}
  ResetAccount();if(page==5)MemberPage();
 }
 void MemberPage(){
  var p=membership.Current;
  var actions=Horizontal();
  if(membership.SignedIn){
   actions.Children.Add(Small("刷新会员状态",async()=>{showPassword=false;await RefreshProfile(true);},true));
   actions.Children.Add(Small("退出登录",async()=>await ExitAccount()));
  }
  actions.Children.Add(Small("返回牌桌",()=>Navigate(0)));
  Header("会员中心","会员 AI 按后台授权使用。离线教练、记牌和复盘可继续免费使用。",actions);
  if(accountMessage!="")StageTop(Tx(accountMessage,14,Honey,false,0,10));
  var left=Vertical();var right=Vertical();
  void L(UIElement x)=>left.Children.Add(x);
  void R(UIElement x)=>right.Children.Add(x);
  var panel=Box(left,"#B62D1D20","#96633B",21);
  var feedback=Tx("",13,"#FFBE92",false,12);
  if(p==null||showPassword){
   var title=TitleText(showPassword?"修改账号密码":regMode?"创建玩家账号":"登录酒馆手记",24);
   L(title);
   if(membership.SignedIn&&p==null){
    L(Tx("登录凭证已保存。点「刷新会员状态」重新连接。",14,Soft,false,12));
   }else{
    var account=new TextBox{Text=lastName,MaxLength=60};
    var password=new PasswordBox{Background=B("#24191B"),Foreground=B(Cream),CaretBrush=B(Cream),BorderBrush=B("#9C6A43"),Padding=new(10,8,10,8),MaxLength=72};
    var next=new PasswordBox{Background=B("#24191B"),Foreground=B(Cream),CaretBrush=B(Cream),BorderBrush=B("#9C6A43"),Padding=new(10,8,10,8),MaxLength=72};
    if(!showPassword){L(Tx("账号",14,Soft,false,18,6));L(account);}
    L(Tx(showPassword?"原密码":"密码",14,Soft,false,12,6));L(password);
    if(regMode||showPassword){L(Tx(showPassword?"新密码":"确认密码",14,Soft,false,12,6));L(next);L(Tx("账号至少 3 个字符，密码 10–72 字节。",12,Soft,false,5));}
    var remember=new CheckBox{Content=Tx("在本机加密保存登录凭证",13,Soft),IsChecked=true,Margin=new(0,14,0,0),VerticalContentAlignment=VerticalAlignment.Center};
    if(!showPassword)L(remember);
    var submit=new Button{Content=showPassword?"保存新密码":regMode?"注册并登录":"登录",Padding=new(10,10,10,10),Background=(Brush)FindResource("Aqua"),Margin=new(0,17,0,8)};
    var toggle=Act(showPassword?"取消":regMode?"已有账号，去登录":"没有账号？创建账号",()=>{lastName=account.Text;regMode=!regMode;if(showPassword){regMode=showPassword=false;}MemberPage();},true);
    submit.Click+=async(_,_)=>{
     if(regMode&&password.Password!=next.Password){feedback.Text="两次输入的密码不同。";return;}
     lastName=account.Text.Trim();feedback.Text="正在连接…";submit.IsEnabled=toggle.IsEnabled=false;
     try{
      if(showPassword){
       await membership.ChangePassword(password.Password,next.Password);
       ResetAccount();accountMessage="密码已修改，请重新登录。";if(page==5)MemberPage();
      }else{
       await membership.Login(lastName,password.Password,regMode,remember.IsChecked==true);
        regMode=false;Identity();if(membership.Available)adviceSource=AdviceSource.Member;await RefreshProfile(true);
      }
     }catch(Exception ex){
      feedback.Text=ex is AccountError?ex.Message:"操作未完成，请检查会员服务。";
      if(membership.SignedIn&&membership.Current==null){accountMessage=feedback.Text;if(page==5)MemberPage();}
     }finally{submit.IsEnabled=toggle.IsEnabled=true;}
    };
    password.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&submit.IsEnabled&&!regMode&&!showPassword)submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
    L(submit);L(toggle);L(feedback);
    if(!showPassword){
     L(Divider());L(Tx("会员服务地址",12,Soft,false,0,5));
     var host=new TextBox{Text=membership.Endpoint,FontSize=12};
     var apply=Small("应用",()=>{
      try{membership.ChangeHost(host.Text.Trim());feedback.Text="服务地址已更新。";}
      catch(AccountError ex){feedback.Text=ex.Message;}
     });apply.Margin=new(6,0,0,0);L(Split(host,apply));
     L(Tx("只连接你信任的后台，切换后请重新登录。",12,Soft,false,7));
    }
   }
  }else{
   var member=p.User;
   var face=Sigil(member.Tier=="premium"?"tier":"compass",60);face.Margin=new(0,0,13,0);
   L(Horizontal(face,Vertical(One(member.Name,19,Cream,true,213),Tx(MemberName(member.Tier),14,Honey,true))));
   L(Divider(18,15));
   L(Tx("会员有效期",13,Soft));L(Tx(LocalTime(member.Until),18,Cream,true,3,6));
   if(member.Tier=="premium"&&member.Standard>member.Premium)L(Tx("普通会员保留至 "+LocalTime(member.Standard),13,Soft));
   L(Tx("当前模型",13,Soft,false,14,2));
   L(Tx(p.Model==""?"离线教练":p.Model,16,Mint,true));
   if(p.Model!="")L(Tx($"今日用量    {p.Used} / "+(p.Limit==0?"不限":p.Limit.ToString()),13,Soft,false,5));
   L(Divider(18,16));
   var auto=new CheckBox{IsChecked=MemberAuto,IsEnabled=membership.Available||MemberAuto,Content=Tx("每轮招募自动分析一次",14,Cream),VerticalContentAlignment=VerticalAlignment.Center};
   auto.Click+=(_,_)=>{ToggleMemberAuto(this);auto.IsChecked=MemberAuto;};L(auto);
   L(Tx("在本机记住此账号的选择。仅自动发送实时招募牌面，使用会员额度。回放时需手动分析。",13,Soft,false,8,13));
   var ask=Small("打开会员教练",()=>{adviceSource=AdviceSource.Member;answer="";Navigate(0);CoachTab(3);},true);
   ask.IsEnabled=membership.Available&&frame!=null;ask.Margin=new(0,0,0,7);L(ask);
   if(frame==null)L(Tx("有招募记录后即可提问。",13,Soft));
   if(member.Tier!="free"&&!p.AI)L(Tx("平台暂时关闭模型服务。",13,Honey,false,6));
   L(Act("修改密码",()=>{showPassword=true;MemberPage();},true));
   L(feedback);
  }
  R(TitleText("选择会员",24));
  R(Tx("按账号等级分配模型，平台密钥只保存在服务端。",14,Soft,false,1,15));
  var plans=new Grid();plans.ColumnDefinitions.Add(new());plans.ColumnDefinitions.Add(new(){Width=new(14)});plans.ColumnDefinitions.Add(new());
  foreach(var key in new[]{"standard","premium"}){
   bool premium=key=="premium";
   int amount=(premium?p?.PremiumPrice:p?.StandardPrice)??0;
   string model=premium?p?.PremiumModel??"gpt-6.3-astra":p?.StandardModel??"gpt-6.2-sol";
   var emblem=Sigil(premium?"tier":"compass",49);emblem.Margin=new(0,0,9,0);
   var line=Vertical(Horizontal(emblem,TitleText(MemberName(key),22,premium?Honey:Mint)),Tx(model,17,Cream,true,14,4),Tx(premium?"复杂局面分析、阵容取舍与复盘":"商店购买、升本与站位问答",13,Soft));
   line.Children.Add(Divider(15,15));
   line.Children.Add(Tx(p==null?"登录后查看":amount<=0?"待定价":Price(amount)+" / "+p.Days+" 天",18,Honey,true,0,11));
   if(p?.Pay==true&&amount>0){
    var buttons=new WrapPanel();
    foreach(string method in new[]{"alipay","wxpay"}){
     if(method=="alipay"?!p.Alipay:!p.Wxpay)continue;
     var buy=Small(method=="alipay"?"支付宝":"微信支付",async()=>{
      if(MessageBox.Show(this,$"购买{MemberName(key)} {p.Days} 天，需支付 {Price(amount)}。将打开易支付收银台。","确认下单",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
      buttons.IsEnabled=false;
      try{
       string fingerprint=key+method+amount+"-"+p.Days;
       if(!purchaseIds.ContainsKey(fingerprint))purchaseIds[fingerprint]=Guid.NewGuid().ToString("N");
       var order=await membership.Buy(key,method,amount,p.Days,purchaseIds[fingerprint]);
       if(order.Amount!=amount||order.Days!=p.Days||!Uri.TryCreate(order.URL,UriKind.Absolute,out var url)||url.Scheme!="https"||url.UserInfo!="")throw new AccountError("收银台信息不一致，请刷新套餐。");
       Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});purchaseIds.Remove(fingerprint);
       await RefreshProfile(true);
      }catch(Exception ex){feedback.Text=ex is AccountError?ex.Message:"无法打开收银台，请检查浏览器。";}
      finally{buttons.IsEnabled=true;}
     },true);buttons.Children.Add(buy);
    }
    line.Children.Add(buttons);
   }else line.Children.Add(Tx(p==null?"可在左侧登录或注册":"暂未开放在线购买",13,Soft));
   var card=Box(line,premium?"#CB442735":"#C41C3333",premium?"#C99455":"#508C83",17,8);
   Grid.SetColumn(card,premium?2:0);plans.Children.Add(card);
  }
  R(plans);R(Tx("升级后普通会员剩余天数会保留。支付完成后点「刷新会员状态」，到账以后台收到的通知为准。",13,Soft,false,12,16));
  if(p!=null){
   R(Divider());R(TitleText("会员订单",21));
   if(loadedOrders?.Items.Length>0){
    foreach(var order in loadedOrders.Items){
     var item=Vertical(Tx(MemberName(order.Tier)+"    "+order.Days+" 天    "+Price(order.Amount)+"    "+(order.Method=="alipay"?"支付宝":"微信"),14,Cream,true),
      Tx(LocalTime(order.Created)+"   "+order.ID,12,Soft,false,2));
     R(Split(item,One(order.Paid>0?"已支付":"待支付",13,order.Paid>0?Mint:Honey)));R(Divider(8,8));
    }
    var prev=Small("上一页",async()=>{orderPage--;await RefreshProfile(true);});prev.IsEnabled=orderPage>1;
    var next=Small("下一页",async()=>{orderPage++;await RefreshProfile(true);});next.IsEnabled=orderPage*20<loadedOrders.Total;
    R(Horizontal(prev,next));
   }else R(Tx("暂无订单",14,Soft,false,10));
  }else R(Tx("普通账号可以使用完整的本地分析。会员 AI 只在发送问题或主动开启每回合建议时联网。",14,Cream,false,12));
  Stage.Children.Add(Scroll(Columns(354,panel,right)));
 }
}
