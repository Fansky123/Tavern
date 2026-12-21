using System.Windows;
using System.Windows.Controls;
using static Tavern.Ui;

namespace Tavern;
public partial class MainWindow {
 bool MemberAuto=>membership.Current is {} profile&&prefs.MemberAutoFor==profile.Consent(prefs);
 bool DecisionAuto=>MemberAuto&&prefs.DecisionAutoFor==prefs.MemberAutoFor;
 bool QuotaFull=>membership.Current is {Limit:>0} p&&p.Used>=p.Limit;
 bool reviewLive,reviewMember,reviewFailed;
 string reviewModel="",reviewTime="",reviewTurn="";
 Frame? reviewedFrame;
 BackendAnswer? reviewBill;
 bool Reviewing=>automatic!=null;
 bool Paused=>active&&game!=null&&(game.InCombat||game.WaitingForShop&&pendingOptions==null);
 bool HasBoard=>frame!=null||pendingOptions?.Heroes==true;
 bool CanAuto=>active&&follow&&manual==null&&!archived&&HasBoard&&!Paused&&game is {Closed:false,Truncated:false,InCombat:false}
    &&(pendingOptions==null?!game.Choosing:game.Choosing&&pendingOptions.Options.Length>=2);
 string TurnKey(bool member){
  string eventId=pendingOptions==null?frame!.Round.ToString():"choice-"+pendingOptions.Key;
  return Preferences.Fingerprint(string.Join('|',member?prefs.MemberAutoFor:"personal",path,game!.Start,game.Sequence,eventId));
 }
 void ClearReview(){
  speaker.Stop();
  var request=automatic;automatic=null;request?.Cancel();
  reviewModel=reviewTime=reviewTurn=autoAnswer="";reviewLive=reviewMember=reviewFailed=false;reviewedFrame=null;reviewBill=null;
 }
 void RefreshReview(){
  if(closed)return;
  if(frame!=null){
   DisplayStatus();
   if(!waiting&&(pane is 0 or 3))RenderSide();
  }else if(pendingOptions?.Heroes==true){
   HeroReview.Children.Clear();
   ReviewPanel(el=>HeroReview.Children.Add(el),true);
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
 void ToggleDecisionAuto(Window owner){
  if(!MemberAuto||membership.Current is not {} me)return;
  bool enable=!DecisionAuto;
  if(enable&&(!membership.Available||MessageBox.Show(owner,
    $"选英雄、时空扭曲、三连和其他发现时，将候选项和公开牌面发给 {me.Model}。\n每次独立选择都会额外调用一次，同一轮可能有多次选择。\n{me.PriceHint}。\n\n仅提供建议，不会操作游戏。记住本机此账号的选择。",
    "开启选牌自动分析",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK))return;
  if(!MemberAuto||me.User.ID!=membership.Current?.User.ID||me.Quote!=membership.Current.Quote||closed)return;
  SetMemberAuto(true,enable);
 }
 void SetMemberAuto(bool enabled,bool decisions=false){
  if(membership.Current is not {} p||enabled&&!membership.Available&&(!MemberAuto||decisions))return;
  if(enabled!=MemberAuto||pendingOptions!=null)ClearReview();
  prefs.MemberAutoFor=enabled?p.Consent(prefs):"";
  prefs.DecisionAutoFor=enabled&&decisions?prefs.MemberAutoFor:"";
  if(enabled){prefs.AutoAI=false;adviceSource=AdviceSource.Member;}
  bool saved=preview!=null||prefs.Save();
  RefreshReview();
  if(page==5&&!showPassword&&!regMode)MemberPage();
  if(!saved)Foot.Text="偏好未能写入磁盘，本次选择仅当前启动有效。";
  if(enabled)TryAutoReview();
 }
 void TryAutoReview(){
  if(closed||Reviewing||waiting||!CanAuto)return;
  bool member=MemberAuto;
  if(member?(!membership.Available||QuotaFull):(!coach.AI||!prefs.AutoAI))return;
  bool choice=pendingOptions!=null;
  if(choice&&!DecisionAuto)return;
  string key=TurnKey(member);
  if(autoMark==key||member&&(choice?prefs.LastMemberChoice:prefs.LastMemberTurn)==key)return;
  autoMark=key;
  if(member){
   // An intervening discovery must not consume or reset the shop trigger.
   if(choice)prefs.LastMemberChoice=key;else prefs.LastMemberTurn=key;
   if(preview==null)prefs.Save();
  }
  _=ReviewBoard(member,true);
 }
 async Task ReviewBoard(bool member,bool live){
  if(closed||Reviewing||waiting||!HasBoard||game==null||Paused||LimitReached||live&&!CanAuto)return;
  if(member?(!membership.Available||QuotaFull):!coach.AI)return;
  var choice=pendingOptions;
  var source=membership.Current;
  string question=choice switch{
   {Heroes:true}=>"开局选英雄，还未开始招募。仅从候选英雄中点名首选，根据英雄技能简述理由、开局打法，再给一位备选。不要假设酒馆种族，90 字以内。",
   not null=>$"第 {choice.Round} 回合，{choice.Kind}。"+(choice.PreviousPick==""?"":$"这轮上一次已选【{Catalog.Name(choice.PreviousPick)}】。")+
    "先点名当前候选中的首选，结合最近记录的战队、手牌和效果说明理由，再给一个备选。不要推测未知金币或商店，不要重复上一道选择，80 字以内。",
   _=>"先给最优先的一步，点名随从。核对当前金币和每步费用，不能超支，不假设免费技能。给一条能执行的路线，简述站位，用短句，90 字以内。"
  };
  var payload=Request(question);
  using var cts=new CancellationTokenSource();
  automatic=cts;reviewTime=choice?.Time??frame!.Time;reviewedFrame=frame;reviewBill=null;reviewLive=live;reviewMember=member;
  reviewTurn=TurnKey(member);reviewModel=member?source!.Model:prefs.Model;
  autoAnswer="";reviewFailed=false;RefreshReview();
  bool Current()=>!closed&&automatic==cts&&!cts.IsCancellationRequested&&HasBoard&&game!=null&&!Paused&&(!live||CanAuto)&&
    reviewTurn==TurnKey(member)&&(!member||membership.Current?.User.ID==source?.User.ID);
  try{
   string text;
   // Only retry a pre-billing busy rejection. Never replay a timeout or a
   // failed generation. A repeat of the same automatic event uses one ID.
   string? requestId=live&&member?reviewTurn[..32].ToLowerInvariant():null;
   for(int attempt=0;;attempt++){
    try{
     text=member?await membership.Ask(payload,cts.Token,requestId):await coach.Ask(payload,cts.Token);
     break;
    }catch(AccountError ex)when(live&&ex.Busy&&attempt<2){
     await Task.Delay(350*(attempt+1),cts.Token);
     if(!Current())return;
    }
   }
   if(!Current())return;
   if(member){reviewBill=membership.LastBill;reviewModel=reviewBill?.Model??membership.Current!.Model;Identity();}
   if(string.IsNullOrWhiteSpace(text))throw new AccountError("模型没有返回建议，请重试。");
   autoAnswer=text.Trim();
   reviewFailed=!member&&autoAnswer.StartsWith("请求未完成");
  }catch(AccountError ex){
   if(!Current())return;
   reviewFailed=true;autoAnswer=ex.Message;
   _=RefreshProfile(false);
  }catch(OperationCanceledException)when(cts.IsCancellationRequested){}
  catch{
   if(!Current())return;
   reviewFailed=true;autoAnswer="模型未能完成分析，可手动重试。";
  }finally{
   if(automatic==cts){
    automatic=null;
    RefreshReview();SpeakDecision();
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
  if(Paused){
   add(Tx(game!.InCombat?"战斗中，暂停招募建议":"等待最新招募牌面",15,primary,true,0,5));
   if(game.InCombat)AddCombat(add,floating,true);
   else add(Tx("出现新选择或下一轮招募时继续。",13,muted));
   return;
  }
  if(entitled||hasReview||coach.AI){
   string name=member?"平台 AI":"个人 AI";
   var heading=One(name+"   "+model,13,primary,true,floating?205:203);heading.ToolTip=model;
   var mode=One(Reviewing?"分析中":reviewFailed?"调用失败":DecisionAuto?"关键决策":MemberAuto||prefs.AutoAI?"每轮自动":"自动分析关",12,reviewFailed?alert:muted,true);
   add(Split(heading,mode));
   if(hasReview){
    bool stale=pendingOptions==null&&reviewedFrame!=null&&!ReferenceEquals(reviewedFrame,frame);
    string label=pendingOptions?.Kind??(reviewLive?"本轮招募":"手动分析");
    add(Tx(label+"  "+reviewTime+(stale?"   ·   牌桌已变化":""),12,stale?alert:muted,false,3,2));
    add(Tx(Reviewing?pendingOptions==null?"正在分析这份牌面…":"正在比较候选项…":autoAnswer,14,reviewFailed?alert:text,!reviewFailed&&!Reviewing,1,6));
   }else if(QuotaFull&&member)add(Tx("今日会员额度已用完，暂用离线建议。",13,alert,false,3,6));
   else if(pendingOptions!=null&&!DecisionAuto)add(Tx("本次可手动分析。可在「我的钱包」开启选牌自动分析。",12.5,muted,false,3,6));
   else if(MemberAuto&&CanAuto&&pendingOptions==null&&prefs.LastMemberTurn==TurnKey(true))
    add(Tx("本轮已请求过招募分析。新牌面可手动分析，按用量另计。",12.5,muted,false,3,6));
   else if(MemberAuto&&!CanAuto)add(Tx(active?"等待下一次可分析的牌面。":"仅实时对局自动分析，回放可手动分析。",12.5,muted,false,3,6));
   if(member&&membership.Current is {Metered:true} acct){
    var money=reviewBill is {} bill?$"本次 {Nano(bill.FeeNano)}   余额 {Nano(acct.User.BalanceNano)}":$"按 Token 计费   余额 {Nano(acct.User.BalanceNano)}";
    var cost=Tx(money,12.5,muted,false,2);
    cost.ToolTip=acct.PriceHint;
    add(cost);
   }
   if(entitled){
    var actions=new WrapPanel{Margin=new(0,5,0,0)};
    var ask=ActionButton(Reviewing?"分析中…":reviewFailed?"重试 AI":hasReview?"重新分析":pendingOptions!=null?"分析本次选择":"AI 分析当前",()=>_ = ReviewBoard(true,false),true);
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
  if(pendingOptions?.Heroes==true)return;
  add(Divider(8,7,floating?"#A2765031":"#997C5730"));
  add(Tx(active?"离线教练 · 当前牌桌":"离线复盘 · 所选牌桌",12.5,muted,true,0,3));
 }
}
