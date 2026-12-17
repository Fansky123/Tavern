using System.Windows;
using System.Windows.Controls;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow {
 bool MemberAuto=>membership.Current is {} profile&&prefs.MemberAutoFor==profile.Consent(prefs);
 bool QuotaFull=>membership.Current is {Limit:>0} p&&p.Used>=p.Limit;
 bool reviewLive,reviewMember,reviewFailed;
 string reviewModel="",reviewTime="",reviewTurn="";
 Frame? reviewedFrame;
 BackendAnswer? reviewBill;
 bool Reviewing=>automatic!=null;
 bool CanAuto=>active&&follow&&manual==null&&!archived&&frame!=null&&game is {Closed:false,Truncated:false,Choosing:false,InCombat:false}&&pendingOptions==null;
 string TurnKey(bool member)=>Preferences.Fingerprint(string.Join('|',member?prefs.MemberAutoFor:"personal",path,game!.Start,game.Sequence,frame!.Round));
 void ClearReview(){
  var request=automatic;automatic=null;request?.Cancel();
  reviewModel=reviewTime=reviewTurn=autoAnswer="";reviewLive=reviewMember=reviewFailed=false;reviewedFrame=null;reviewBill=null;
 }
 void RefreshReview(){
  if(closed)return;
  if(frame!=null){
   DisplayStatus();
   if(!waiting&&(pane is 0 or 3))RenderSide();
  }
  RefreshOverlay();
 }
 void ToggleMemberAuto(Window owner){
  if(membership.Current is not {} me||(!MemberAuto&&!membership.Available)){ShowMain();Members(this,new());return;}
  bool enable=!MemberAuto;
  if(enable&&MessageBox.Show(owner,
    $"每轮招募自动调用一次 {me.Model}，发送公开牌面。\n{me.PriceHint}。\n\n在本机为此账号记住选择，随时可关闭。回放、战斗和已结束的对局不会自动请求。",
    "开启平台 AI 自动分析",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
  if(me.User.ID!=membership.Current?.User.ID||me.Quote!=membership.Current.Quote||closed)return;
  SetMemberAuto(enable);
 }
 void SetMemberAuto(bool enabled){
  if(membership.Current is not {} p||enabled&&!membership.Available)return;
  ClearReview();autoMark="";
  prefs.MemberAutoFor=enabled?p.Consent(prefs):"";
  if(enabled){prefs.AutoAI=false;adviceSource=AdviceSource.Member;}
  bool saved=preview!=null||prefs.Save();
  RefreshReview();
  if(!saved)Foot.Text="偏好未能写入磁盘，本次选择仅当前启动有效。";
  if(enabled)TryAutoReview();
 }
 void TryAutoReview(){
  if(closed||Reviewing||waiting||!CanAuto)return;
  bool member=MemberAuto;
  if(member?(!membership.Available||QuotaFull):(!coach.AI||!prefs.AutoAI))return;
  string key=TurnKey(member);
  if(autoMark==key||member&&prefs.LastMemberTurn==key)return;
  autoMark=key;
  if(member){
   prefs.LastMemberTurn=key;
   if(preview==null)prefs.Save();
  }
  _=ReviewBoard(member,true);
 }
 async Task ReviewBoard(bool member,bool live){
  if(closed||Reviewing||waiting||frame==null||game==null||LimitReached||live&&!CanAuto)return;
  if(member?(!membership.Available||QuotaFull):!coach.AI)return;
  var turn=frame;
  var source=membership.Current;
  string question=pendingOptions!=null?"按当前阵容比较可选项，给出首选和理由。":
   "先给最优先的一步，点名随从。核对当前金币和每步费用，不能超支，不假设免费技能。给一条能执行的路线，简述站位，用短句，90 字以内。";
  var payload=Request(question);
  using var cts=new CancellationTokenSource();
  automatic=cts;reviewTime=turn.Time;reviewedFrame=turn;reviewBill=null;reviewLive=live;reviewMember=member;
  reviewTurn=TurnKey(member);reviewModel=member?source!.Model:prefs.Model;
  autoAnswer="";reviewFailed=false;RefreshReview();
  bool Current()=>!closed&&automatic==cts&&!cts.IsCancellationRequested&&frame!=null&&game!=null&&
    reviewTurn==TurnKey(member)&&(!member||membership.Current?.User.ID==source?.User.ID);
  try{
   string text=member?await membership.Ask(payload,cts.Token):await coach.Ask(payload,cts.Token);
   if(!Current())return;
   if(member){reviewBill=membership.LastBill;reviewModel=reviewBill?.Model??membership.Current!.Model;Identity();}
   if(string.IsNullOrWhiteSpace(text))throw new AccountError("模型没有返回建议，请重试。");
   autoAnswer=text.Trim();
   reviewFailed=!member&&autoAnswer.StartsWith("请求未完成");
  }catch(AccountError ex){
   if(automatic!=cts||closed)return;
   reviewFailed=true;autoAnswer=ex.Message;
   _=RefreshProfile(false);
  }catch(OperationCanceledException)when(cts.IsCancellationRequested){}
  catch{
   if(!Current())return;
   reviewFailed=true;autoAnswer="模型未能完成分析，可手动重试。";
  }finally{
   if(automatic==cts){
    automatic=null;
    RefreshReview();
    if(page==5&&!showPassword&&!regMode){if(member)_=RefreshProfile(true);else MemberPage();}
   }
  }
 }
 void ReviewPanel(Action<UIElement> add,bool floating){
  var primary=floating?Mint:Pine;
  var muted=floating?Soft:Tea;
  var alert=floating?Honey:Berry;
  var text=floating?Cream:Ink;
  bool signed=membership.SignedIn,entitled=membership.Available;
  bool hasReview=Reviewing||autoAnswer!="";
  bool member=hasReview?reviewMember:entitled;
  string model=hasReview?reviewModel:member?membership.Current!.Model:coach.AI?prefs.Model:"";
  UIElement ActionButton(string title,Action click,bool on=false){
   Button b=floating?Small(title,click,on):PaperBtn(title,click,on);
   b.FontSize=12.5;b.Margin=new(0,0,6,0);b.Padding=new(9,4,9,4);
   return b;
  }
  if(entitled||hasReview||coach.AI){
   string name=member?"平台 AI":"个人 AI";
   var heading=One(name+"   "+model,13,primary,true,floating?205:203);heading.ToolTip=model;
   var mode=One(Reviewing?"分析中":reviewFailed?"调用失败":MemberAuto||prefs.AutoAI?"每轮自动":"自动分析关",12,reviewFailed?alert:muted,true);
   add(Split(heading,mode));
   if(hasReview){
    bool stale=reviewedFrame!=null&&!ReferenceEquals(reviewedFrame,frame);
    string label=reviewLive?"本轮招募":"手动分析";
    add(Tx(label+"  "+reviewTime+(stale?"   ·   牌桌已变化":""),12,stale?alert:muted,false,3,2));
    add(Tx(Reviewing?"正在分析这份牌面…":autoAnswer,14,reviewFailed?alert:text,!reviewFailed&&!Reviewing,1,6));
   }else if(QuotaFull&&member)add(Tx("今日会员额度已用完，暂用离线建议。",13,alert,false,3,6));
   else if(MemberAuto&&!CanAuto)add(Tx(active?"下轮招募时自动分析。":"仅实时招募自动分析，回放可手动分析。",12.5,muted,false,3,6));
   if(member&&membership.Current is {Metered:true} acct){
    var money=reviewBill is {} bill?$"本次 {Nano(bill.FeeNano)}   余额 {Nano(acct.User.BalanceNano)}":$"按 Token 计费   余额 {Nano(acct.User.BalanceNano)}";
    var cost=Tx(money,12.5,muted,false,2);
    cost.ToolTip=acct.PriceHint;
    add(cost);
   }
   if(entitled){
    var actions=new WrapPanel{Margin=new(0,5,0,0)};
    var ask=ActionButton(Reviewing?"分析中…":reviewFailed?"重试 AI":hasReview?"重新分析":"AI 分析当前",()=>_ = ReviewBoard(true,false),true);
    ask.IsEnabled=!Reviewing&&!waiting&&!QuotaFull;
    ((Button)ask).ToolTip=membership.Current?.PriceHint;
    actions.Children.Add(ask);
    actions.Children.Add(ActionButton(MemberAuto?"关闭自动":"开启每轮自动",()=>ToggleMemberAuto(floating?overlay??this:this)));
    add(actions);
   }
  }else{
   var memberButton=ActionButton(signed?"我的钱包":"登录用 AI",()=>{ShowMain();if(page!=5)Members(this,new());});
   string state=signed?(membership.Current==null?"账号状态待确认":membership.Current.Metered&&membership.Current.User.BalanceNano==0?"1 元起充，按 Token 计费":"平台 AI 暂不可用"):"登录后使用平台 AI";
   add(Split(One(state,12.5,muted),memberButton));
  }
  if(floating&&answer!=""){
   string tag=adviceSource switch{AdviceSource.Member=>"平台 AI 问答",AdviceSource.Personal=>"个人 AI 问答",_=>"离线问答"};
   add(Tx(tag+"    "+answer,13,primary,false,6,0));
  }
  add(Divider(8,7,floating?"#A2765031":"#997C5730"));
  add(Tx(active?"离线教练 · 当前牌桌":"离线复盘 · 所选牌桌",12.5,muted,true,0,3));
 }
}
