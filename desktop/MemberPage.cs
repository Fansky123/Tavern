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
 int orderPage=1,historyVersion;
 bool orderTab;
 Ledger? movements;
 static string Nano(long v)=>"¥"+(v/1000000000m).ToString("0.00#######",System.Globalization.CultureInfo.InvariantCulture);
 Orders? loadedOrders;
 readonly Dictionary<string,string> purchaseIds=[];
 static string MemberName(string tier)=>tier switch{"premium"=>"高级会员","standard"=>"普通会员",_=>"按量计费"};
 static string LocalTime(long unix)=>unix>0?DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("yyyy-MM-dd HH:mm"):"—";
 static string Price(int amount)=>amount>0?"¥"+(amount/100m).ToString("F2"):"¥0.00";
 void Identity(){
  var current=membership.Current;
  MemberLabel.Text=current==null?(membership.SignedIn?"我的钱包":"登录 / 钱包"):current.Metered?Nano(current.User.BalanceNano):MemberName(current.User.Tier);
  MemberButton.ToolTip=current==null?"登录或查看钱包":current.User.Name+"   "+current.Model;
  ModelState.Text=membership.Available?MemberName(current!.User.Tier):coach.Ready?coach.AI?"个人接口":"本地分析":"服务未启动";
  if((!membership.SignedIn||membership.Current==null)&&reviewMember)ClearReview();
 }
 void Members(object s,RoutedEventArgs e){
  orderPage=1;orderTab=false;regMode=showPassword=false;accountMessage="";
  Navigate(page==5?0:5);if(page==5&&membership.SignedIn)_=RefreshProfile(true);
 }
 async Task RefreshProfile(bool history){
  var previous=membership.Current;
  try{
   if(membership.SignedIn)await membership.Refresh();
   if(history&&membership.SignedIn){
     var stamp=++historyVersion;
     if(orderTab){var list=await membership.History(orderPage);if(stamp==historyVersion)loadedOrders=list;}
     else if(membership.Current?.StandardRate!=null){var list=await membership.Movements(orderPage);if(stamp==historyVersion)movements=list;}
    }
   accountMessage="";
  }catch(AccountError ex){accountMessage=ex.Message;}
  catch{accountMessage="账号信息读取失败，请稍后刷新。";}
  if(closed)return;
  Identity();
  if(!membership.SignedIn){loadedOrders=null;movements=null;historyVersion++;paymentWatch++;purchaseIds.Clear();}
  if(membership.Available&&(previous?.User.ID!=membership.Current?.User.ID||previous?.User.BalanceNano==0&&adviceSource==AdviceSource.Local))adviceSource=AdviceSource.Member;
  if(!membership.Available&&adviceSource==AdviceSource.Member)adviceSource=AdviceSource.Local;
  if(page==5&&!showPassword&&(history||previous!=membership.Current))MemberPage();
  if(previous!=membership.Current||history)RefreshReview();
  TryAutoReview();
 }
 void ResetAccount(){
  CancelWork();adviceSource=AdviceSource.Local;showPassword=regMode=false;
  autoMark=answer=autoAnswer="";loadedOrders=null;movements=null;historyVersion++;paymentWatch++;purchaseIds.Clear();orderPage=1;Identity();
  if(frame!=null){RenderSide();RefreshOverlay();if(plan==null)Analyze();}
  else RefreshReview();
 }
 async Task ExitAccount(){
  try{await membership.Logout();accountMessage="已退出登录。";}catch{accountMessage="已从本机退出登录。后台会话可能尚未撤销。";}
  ResetAccount();if(page==5)MemberPage();
 }
 void MemberPage(){
  var p=membership.Current;
  var actions=Horizontal();
  if(membership.SignedIn){
   actions.Children.Add(Small("刷新余额",async()=>{showPassword=false;await RefreshProfile(true);},true));
   actions.Children.Add(Small("退出登录",async()=>await ExitAccount()));
  }
  actions.Children.Add(Small("返回牌桌",()=>Navigate(0)));
  Header("我的钱包","与焰镜共用账号和余额，平台 AI 按实际 Token 计费。",actions);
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
    L(Tx("登录凭证已保存。点「刷新余额」重新连接。",14,Soft,false,12));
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
      feedback.Text=ex is AccountError?ex.Message:"操作未完成，请检查账号服务。";
      if(membership.SignedIn&&membership.Current==null){accountMessage=feedback.Text;if(page==5)MemberPage();}
     }finally{submit.IsEnabled=toggle.IsEnabled=true;}
    };
    password.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&submit.IsEnabled&&!regMode&&!showPassword)submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
    L(submit);L(toggle);L(feedback);
    if(!showPassword){
     L(Divider());L(Tx("账号服务地址",12,Soft,false,0,5));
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
    var face=Sigil("coin",52);face.Margin=new(0,0,12,0);
    L(Horizontal(face,Vertical(One(member.Name,18,Cream,true,208),Tx("可用余额",13,Soft))));
    L(Tx(Nano(member.BalanceNano),29,Honey,true,6,1));
    L(Tx($"今日消费 {Nano(p.SpentNano)}　{p.Tokens:N0} Token",13,Soft,false,0,9));
    if(!p.Metered&&member.Until>0)L(Tx($"旧版{MemberName(member.Tier)}至 {LocalTime(member.Until)}，期间按原权益使用。",13,Mint));
    L(Divider(8,12));L(TitleText("余额充值",20));
    if(p.Pay&&p.StandardRate!=null)RechargePanel(p,L,feedback);
    else L(Tx("在线充值尚未开放。",13,Soft,false,6,8));
    L(feedback);
    L(Divider(13,13));
    var auto=new CheckBox{IsChecked=MemberAuto,IsEnabled=membership.Available||MemberAuto,Content=Tx("每轮招募自动分析一次",14,Cream),VerticalContentAlignment=VerticalAlignment.Center};
    auto.Click+=(_,_)=>{ToggleMemberAuto(this);auto.IsChecked=MemberAuto;};L(auto);
    var decisions=new CheckBox{IsChecked=DecisionAuto,IsEnabled=MemberAuto&&(membership.Available||DecisionAuto),Content=Tx("选英雄、时空扭曲和发现时也自动分析",14,Cream),VerticalContentAlignment=VerticalAlignment.Center,Margin=new(0,8,0,0)};
    decisions.Click+=(_,_)=>{ToggleDecisionAuto(this);decisions.IsChecked=DecisionAuto;};L(decisions);
    L(Tx(p.Metered?"发送公开牌面，按实际 Token 扣费。每次选牌单独计费，普通刷新不自动调用。切换模型或调价后需重新确认。":"每次选牌额外使用一次额度。仅在对局中自动分析。",13,Soft,false,6,10));
    if(!p.AI)L(Tx("平台 AI 暂时关闭。",13,Honey,false,3,6));
    else if(p.Metered&&member.BalanceNano==0)L(Tx("充值后即可使用平台 AI。",13,Honey,false,3,6));
    L(Act("修改密码",()=>{showPassword=true;MemberPage();},true));
   }
   R(TitleText("选择教练模型",23));
   R(Tx(p==null?"登录后可查看实时单价、充值和消费明细。":"每百万 Token 的价格（元）。命中缓存的部分只收缓存费。",13,Soft,false,4,10));
   foreach(var key in new[]{"standard","premium"}){
    bool premium=key=="premium";
    string model=premium?p?.PremiumModel??"gpt-6.3-astra":p?.StandardModel??"gpt-6.2-sol";
    var rate=premium?p?.PremiumRate:p?.StandardRate;
    var emblem=Sigil(premium?"tier":"compass",39);emblem.Margin=new(0,0,11,0);
    bool selected=p!=null&&(p.Metered?p.User.Choice:p.User.Tier)==key;
    var text=Vertical(Tx(model,16,selected?Honey:Cream,true),Tx(rate?.Line??(premium?"复杂局面与阵容取舍":"招募、升本和站位建议"),13,Soft,false,2));
    var row=Split(text,UIElementForModel(key,p,selected));
    var dock=new DockPanel();dock.Children.Add(emblem);dock.Children.Add(row);
    var card=Box(dock,selected?"#DD442933":"#BD201B21",selected?"#D9A454":"#765245",13,8);card.Margin=new(0,0,0,9);
    R(card);
   }
   if(p!=null){
    R(Tx(p.Metered?"请求前先检查可用余额，返回完整建议和用量后扣款。":"会员到期后可选模型，按 Token 计费。",13,Soft,false,1,14));
    var tabs=Horizontal(Small("余额流水",()=>ChangeHistory(false),!orderTab),Small("充值订单",()=>ChangeHistory(true),orderTab));
    R(Split(tabs,Act("刷新记录",()=>_ = RefreshProfile(true),true)));
    R(Divider(8,8));
    HistoryPanel(R);
   }else{
    R(Divider());R(TitleText("1 元起充",21));R(Tx("登录后选择支付方式，两款模型共用充值余额。每次扣费都可以在余额流水里核对。",14,Cream,false,7));
    R(Tx("离线教练、记牌与复盘免费。自带模型接口的费用由你的服务商收取。",13,Soft,false,9));
   }
   Stage.Children.Add(Scroll(Columns(354,panel,right)));
  }
  UIElement UIElementForModel(string key,Profile? p,bool selected){
   if(p==null)return One(key=="premium"?"进阶":"标准",14,Honey,true);
   if(selected)return One("使用中",14,Mint,true);
   if(!p.Metered)return One("待解锁",13,Soft);
   var choose=Small("切换",async()=>{
    if(Reviewing||waiting){accountMessage="请等当前分析结束后切换模型。";MemberPage();return;}
    if(MemberAuto&&MessageBox.Show(this,"切换模型将关闭自动分析，确认新模型单价后可重新开启。","切换模型",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
    if(membership.Current?.User.ID!=p.User.ID)return;
    try{
     if(MemberAuto)SetMemberAuto(false);
     ClearReview();await membership.SelectModel(key);
     await RefreshProfile(true);
    }catch(AccountError ex){accountMessage=ex.Message;if(page==5)MemberPage();}
   });
   choose.IsEnabled=!Reviewing&&!waiting;
   return choose;
  }
  void ChangeHistory(bool orders){orderTab=orders;orderPage=1;loadedOrders=null;movements=null;_=RefreshProfile(true);}
  void HistoryPanel(Action<UIElement> add){
   int total=(orderTab?loadedOrders?.Total:movements?.Total)??0;
   if(total==0){add(Tx(orderTab?"暂无充值订单":"尚无余额变动。充值或使用 AI 后可在这里核对明细。",13,Soft,false,9));return;}
   if(orderTab&&loadedOrders!=null){
    foreach(var order in loadedOrders.Items){
     string title=order.Tier=="topup"?"余额充值":MemberName(order.Tier)+" "+order.Days+" 天";
     var item=Vertical(Tx(title+"    "+Price(order.Amount)+"    "+(order.Method=="alipay"?"支付宝":"微信"),14,Cream,true),Tx(LocalTime(order.Created)+"   "+order.ID,12,Soft,false,2));
     add(Split(item,One(order.Paid>0?"已支付":"待支付",13,order.Paid>0?Mint:Honey)));add(Divider(8,8));
    }
   }else if(movements!=null){
    foreach(var m in movements.Items){
     string title=m.Kind switch{"usage"=>(m.Note=="焰镜"?"焰镜":"酒馆手记")+" · "+(m.Model??"平台 AI"),"gift"=>"赠送余额","recharge"=>"充值到账",_=>"余额变动"};
     var label=Vertical(Tx(title+"    "+LocalTime(m.Created),13,Cream,true));
     if(m.Kind=="usage"){
      label.Children.Add(Tx($"输入 {m.InputTokens}（含缓存 {m.CachedTokens}）　输出 {m.OutputTokens}",12.5,Soft,false,3));
      label.Children.Add(Tx($"每百万单价　{new TokenRate(m.InputRate??0,m.CacheRate??0,m.OutputRate??0).Line}",12,Soft,false,2));
     }else label.Children.Add(Tx(m.Kind=="gift"?m.Note:"订单 "+m.Ref,12.5,Soft,false,3));
     var amount=Vertical(One((m.DeltaNano>0?"+":"−")+Nano(Math.Abs(m.DeltaNano)),14,m.DeltaNano>0?Mint:Honey,true),Tx("余额 "+Nano(m.BalanceNano),12,Soft,false,2));
     add(Split(label,amount));add(Divider(9,9));
    }
   }
   if(total>20){
    var prev=Small("上一页",async()=>{orderPage--;await RefreshProfile(true);});prev.IsEnabled=orderPage>1;
    var next=Small("下一页",async()=>{orderPage++;await RefreshProfile(true);});next.IsEnabled=orderPage*20<total;
    add(Horizontal(prev,Tx($"   {orderPage} / {(total+19)/20}   ",13),next));
   }
  }
  string topupAmount="1";
  int paymentWatch;
  static int ParseFen(string raw){
   string value=raw.Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(value,@"^[0-9]{1,5}(\.[0-9]{1,2})?$")||
     !decimal.TryParse(value,System.Globalization.NumberStyles.AllowDecimalPoint,System.Globalization.CultureInfo.InvariantCulture,out var parsed)||
     parsed<1||parsed>10000)return 0;
   return (int)(100*parsed);
  }
  void RechargePanel(Profile p,Action<UIElement> add,TextBlock feedback){
   var amt=new TextBox{Text=topupAmount,MaxLength=8,MinWidth=96,ToolTip="输入金额（元），支持两位小数"};
   amt.TextChanged+=(_,_)=>topupAmount=amt.Text;
   var quick=new WrapPanel{Margin=new(0,10,0,8)};
   foreach(int n in new[]{1,5,10,30}){
    var b=Small(n+" 元",()=>{amt.Text=n.ToString();amt.SelectAll();});
    b.Margin=new(0,0,6,0);quick.Children.Add(b);
   }
   add(quick);add(Split(amt,Tx("   元　1 元起充",13,Soft)));
   var methods=new WrapPanel{Margin=new(0,11,0,4)};
   foreach(string method in new[]{"alipay","wxpay"}){
    if(method=="alipay"?!p.Alipay:!p.Wxpay)continue;
    var name=method=="alipay"?"支付宝":"微信支付";
    var buy=Small(name,async()=>{
     int fen=ParseFen(amt.Text);
     if(fen==0){feedback.Text="请输入 1 至 10000 元，最多两位小数。";return;}
     if(MessageBox.Show(this,$"为 {p.User.Name} 充值 {Price(fen)}，将打开{name}收银台。","确认充值",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK||p.User.ID!=membership.Current?.User.ID)return;
     methods.IsEnabled=false;
     try{
      string key=$"{p.User.ID}/{method}/{fen}";
      if(!purchaseIds.ContainsKey(key))purchaseIds[key]=Guid.NewGuid().ToString("N");
      var order=await membership.TopUp(method,fen,purchaseIds[key]);
      if(order.Amount!=fen||order.Days!=0||!Uri.TryCreate(order.URL,UriKind.Absolute,out var url)||url.Scheme!="https"||url.UserInfo!="")throw new AccountError("收银台信息不一致，请刷新后重试。");
      Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});
      purchaseIds.Remove(key);orderTab=true;orderPage=1;
      await RefreshProfile(true);
      _=WatchPayment(p.User.ID,order.ID,++paymentWatch);
     }catch(Exception ex){feedback.Text=ex is AccountError?ex.Message:"无法打开收银台，请检查浏览器。";}
     finally{methods.IsEnabled=true;}
    },true);
    buy.Margin=new(0,0,8,0);methods.Children.Add(buy);
   }
   add(methods);
   add(Tx("付款后自动查询到账情况，也可点刷新余额。",12.5,Soft,false,4));
  }
  async Task WatchPayment(long owner,string id,int watch){
   for(int i=0;i<36;i++){
    await Task.Delay(5000);
    if(closed||paymentWatch!=watch||owner!=membership.Current?.User.ID)return;
    try{
     var recent=await membership.History(1);
     if(paymentWatch!=watch||owner!=membership.Current?.User.ID||closed)return;
     var paid=recent.Items.FirstOrDefault(x=>x.ID==id&&x.Paid>0);
     if(paid==null)continue;
     await RefreshProfile(page==5);
     if(closed||paymentWatch!=watch||owner!=membership.Current?.User.ID)return;
     accountMessage="充值已到账 "+Price(paid.Amount);
     if(page==5&&!showPassword)MemberPage();else Foot.Text=accountMessage;
     return;
    }catch(AccountError){if(!membership.SignedIn)return;}
   }
  }
}
