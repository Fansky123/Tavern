using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Tavern;
public partial class MainWindow {
 async Task Preview(string folder){
  try{
   Directory.CreateDirectory(folder);
   async Task Wait(Func<bool> predicate,string error){
    for(int i=0;i<260&&!predicate();i++)await Task.Delay(80);
    if(!predicate())throw new InvalidOperationException(error+" "+planError+" "+WelcomeText.Text);
   }
   await Wait(()=>!busy&&coach.Ready&&(frame!=null&&plan!=null||LimitReached&&games.Count>0),"Waiting for coach");
   poller.Stop();
   async Task Shot(Window window,string name){
    await Task.Delay(120);window.UpdateLayout();
    var image=new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth),(int)Math.Ceiling(window.ActualHeight),96,96,PixelFormats.Pbgra32);
    image.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
    using var file=File.Create(Path.Combine(folder,name+".png"));encoder.Save(file);
   }
   if(LimitReached){
    await Shot(this,"paused");
    Float(this,new());await Shot(overlay!,"paused-overlay");overlay!.Close();
    follow=false;Choose(games.Count-1);
    await Wait(()=>frame!=null&&plan!=null,"Review after log limit");
   }
   await Shot(this,"main");
   Navigate(5);await Shot(this,"members");
   if(membership.Endpoint=="http://127.0.0.1:17818"&&Environment.GetEnvironmentVariable("TAVERN_QA_PLAYER") is string player&&Environment.GetEnvironmentVariable("TAVERN_QA_PASSWORD") is string secret){
    await membership.Login(player,secret,false,false);
    await RefreshProfile(true);
    var tier=Environment.GetEnvironmentVariable("TAVERN_QA_TIER")??"premium";
    bool metered=Environment.GetEnvironmentVariable("TAVERN_QA_METERED")=="1";
     if(metered){
      if(membership.Current is not {Metered:true,Pay:true} wallet||wallet.User.BalanceNano!=10000000000L||!membership.Available)throw new Exception("Wallet not funded");
      if(ParseFen("1")!=100||ParseFen("1.09")!=109||ParseFen("0.99")!=0||ParseFen("1.999")!=0||ParseFen("1e2")!=0||ParseFen("10001")!=0)throw new Exception("Invalid top-up handling");
      prefs.MemberAutoFor=prefs.AccountKey(wallet.User.ID);
      if(MemberAuto)throw new Exception("Old consent reused");
      await membership.SelectModel(tier);
      await RefreshProfile(true);
      if(membership.Current?.User.Choice!=tier||movements?.Items.Length!=1)throw new Exception("Unexpected wallet");
     }else if(membership.Current?.User.Tier!=tier||membership.Current.Pay)throw new Exception("Unexpected membership");
     if(membership.Current?.Model!=(tier=="premium"?"gpt-6.3-astra":"gpt-6.2-sol"))throw new Exception("Unexpected model");
    await Shot(this,"member-account");
    if(Environment.GetEnvironmentVariable("TAVERN_QA_REPLY") is string expected){
     Navigate(0);adviceSource=AdviceSource.Member;CoachTab(3);draft="这一步应该怎么买？";Ask();
     await Wait(()=>!waiting&&answer.Length>0,"Member question");
     if(answer!=expected||membership.Current?.Used!=1)throw new Exception("Member answer or usage mismatch");
     await Shot(this,"member-reply");
      if(metered){
       long fee=tier=="premium"?2620000:1310000;
       if(membership.Current.User.BalanceNano!=10000000000L-fee||membership.LastBill?.FeeNano!=fee)throw new Exception("Incorrect client debit");
       Navigate(5);await RefreshProfile(true);
       if(movements?.Items.Length!=2||movements.Items[0].DeltaNano!=-fee||membership.Current?.Tokens!=1100)throw new Exception("Incorrect history");
       await Shot(this,"wallet");
       Width=920;Height=640;await Shot(this,"wallet-small");Width=1320;Height=854;
       Navigate(0);
       if(Environment.GetEnvironmentVariable("TAVERN_QA_DECISIONS")=="1"){
        // Run only inside the loopback wallet fixture. Re-read every snapshot
        // to catch charges from repeated polls and from returning to the shop.
        var saved=(games,which,index,follow,modified,tail);
        var test=new MatchData{Start="08:00:00",Sequence=987,Choosing=true};
        test.Choices.Add(new(0,-1,"08:00:01",["TB_BaconShop_HERO_62","TB_BaconShop_HERO_35"]){Id="1"});
        tail=null;follow=true;modified=DateTime.Now;games=[test];CoachTab(0);Choose(0);
        SetMemberAuto(true);
        if(Reviewing||DecisionAuto||pendingOptions?.Heroes!=true)throw new Exception($"Unconfirmed choice {Reviewing}/{DecisionAuto}/{pendingOptions?.Heroes}, {presence}");
        SetMemberAuto(true,true);
        async Task Decision(int calls,bool recommendation=true){
         Choose(0);
         await Wait(()=>!Reviewing,"Auto decision");
         if((recommendation?autoAnswer!=expected:autoAnswer!="")||membership.Current?.User.BalanceNano!=10000000000L-fee*calls)
          throw new Exception("Unexpected auto result or charge at "+calls+" "+autoAnswer);
        }
        await Decision(2);await Shot(this,"hero-ai");
        test.Choosing=false;test.Hero="TB_BaconShop_HERO_62";
        test.Frames.Add(new(1,1,3,"08:00:12",[new(1,"","BGS_115")],[],[]));
        await Decision(3);
        test.Frames.Add(test.Frames[0] with{Gold=2,Time="08:00:14"});await Decision(3);
        test.Choosing=true;
        test.Choices.Add(new(1,1,"08:00:19",["BGS_115","BGS_004"]){Id="2",Source="BG34_BlackMarket"});
        await Decision(4);
        test.Choices.Add(test.Choices[1] with{Id="3",Source="TB_BaconShop_Triples_01",PreviousPick="BGS_115"});
        await Decision(5);await Shot(this,"choice-ai");
        test.Choosing=false;await Decision(5,false);
        test.InCombat=true;await Decision(5,false);
        test.InCombat=false;test.Frames.Add(test.Frames[^1] with{Round=2,Time="08:01:00"});
        await Decision(6);
        test.Closed=true;await Decision(6,false);
        if(!follow)throw new Exception("Lost live tracking");
        SetMemberAuto(false);
        (games,which,index,follow,modified,tail)=saved;
        Choose(which);await Wait(()=>plan!=null,"Return to preview");
       }
      }
    }
    await ExitAccount();
    CoachTab(0);
    if(membership.SignedIn||membership.Current!=null)throw new Exception("Account not cleared");
   }
   Navigate(0);
   Float(this,new());await Shot(overlay!,"overlay");
   SetThrough(true);if(!passthrough)throw new Exception("Overlay lock");SetThrough(false);
   prefs.Compact=true;RefreshOverlay();await Shot(overlay!,"compact");overlay!.Close();
   CoachTab(1);await Shot(this,"builds");
   if(prefs.Speak||prefs.ShareHabits)throw new Exception("Unexpected opt-in");
   var pivot=Pivot.Plan(frame!);
   AskPlan(pivot.Prompt);
   if(pane!=3||draft!=pivot.Prompt||waiting)throw new Exception("Pivot draft was not staged for manual review");
   await Shot(this,"pivot-question");draft=seededQuestion=answer="";CoachTab(1);
   if(frame!.Shop.Length>0){Inspect(frame.Shop[0]);await Shot(this,"detail");}
   CoachTab(2);await Shot(this,"counter");
   CoachTab(3);draft="这一步应该怎么买？";Ask();
   await Wait(()=>!waiting&&answer.Length>0,"Local question");
   if(answer.Contains("请求失败"))throw new Exception(answer);
   await Shot(this,"chat");CoachTab(0);
   Navigate(1);await Shot(this,"opponents");
   Navigate(2);await Shot(this,"review");
   if(game is {Closed:true,Truncated:false} completed){
    var report=Debrief.Analyze(completed);
    AskPlan(report.Prompt,true);
    if(index!=completed.Frames.Count-1||!draft.Contains("赛后复盘")||waiting)throw new Exception("Post-game review should use final board without submitting");
    await Shot(this,"score-question");draft=seededQuestion=answer="";CoachTab(0);
   }
   history=games.Where(x=>x.Frames.Count>0).Select(x=>new MatchIndex(Archive.Key(when,x),when,x.Hero,x.Frames[^1].Round,x.Frames.Count,x.Buys.Count,x.Truncated,x.Closed){
    Place=x.Placement,Line=Pivot.Line(x.Frames[^1].Board)
   }).ToList();
   Navigate(6);await Shot(this,"career");history=null;
   Navigate(3);await Shot(this,"library");
   Navigate(4);await Shot(this,"settings");
   Navigate(0);
   Width=971;Height=634;await Shot(this,"small");
   Jump(Math.Min(1,game!.Frames.Count-1));await Wait(()=>plan!=null,"Jump");await Shot(this,"start");
   if(game.Frames.Count>2){int at=index;ChangeSpeed(this,new());ChangeSpeed(this,new());TogglePlay(this,new());await Wait(()=>index!=at,"Playback");Stop();}
   Jump(game.Frames.Count-1);await Wait(()=>plan!=null,"Return");
   if(Environment.GetEnvironmentVariable("TAVERN_QA_LOG") is string fixture&&File.Exists(fixture)){
    string temp=Path.Combine(folder,"logtest-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(temp);
    var input=File.ReadAllLines(fixture);
    var firstDir=Directory.CreateDirectory(Path.Combine(temp,"Hearthstone_2000_01_01_00_00_00"));
    var stream=Path.Combine(firstDir.FullName,"Power.log");
    using var output=new FileStream(stream,FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete,4096,FileOptions.DeleteOnClose);
    using var writer=new StreamWriter(output);
    int written=0;
    async Task Feed(int end){
     for(;written<end;written++)writer.WriteLine(input[written]);
     writer.Flush();Poll();await Wait(()=>!busy,"Power.log append");
    }
    prefs.Root=temp;SourceFile(null);await Wait(()=>!busy,"Empty");
    await Feed(550);await Wait(()=>game!=null&&game.Choices.Count==1&&frame==null,"Hero choice");
    await Shot(this,"heroes");
    await Feed(3100);await Wait(()=>frame?.Round==1&&active&&plan!=null,"Recruit");
    await Feed(4610);await Wait(()=>frame?.Board.Length==1&&plan!=null,"Play from hand");
    await Feed(5758);await Wait(()=>game?.InCombat==true&&game.Fights.Count>=1,"Battle");
    await Shot(this,"battle");Float(this,new());await Shot(overlay!,"battle-overlay");overlay!.Close();
    await Feed(6930);await Wait(()=>frame?.Round==2&&plan!=null,"New turn");
    await Feed(53530);await Wait(()=>pendingOptions!=null&&plan?.Choices.Length==3,"Discover");
    await Shot(this,"discover");
    await Feed(input.Length);
    if(!LimitReached||games.LastOrDefault()?.Frames.LastOrDefault()?.Round!=8||active||frame!=null||plan!=null||
       pendingOptions!=null||waiting||answer!=""||autoAnswer!=""||!WelcomeTitle.Text.Contains("已暂停"))
     throw new Exception("Truncated log still shows stale advice");
    await Shot(this,"truncated");Float(this,new());await Shot(overlay!,"truncated-overlay");
    if(ChoiceStrip.Children[0] is not System.Windows.Controls.Button review)throw new Exception("Review missing");
    review.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
    await Wait(()=>!follow&&game?.Truncated==true&&frame?.Round==8&&plan!=null&&!active,"Manual review");
    Latest(this,new());await Wait(()=>!busy&&LimitReached&&frame==null&&plan==null,"Return to truncated log");
    output.SetLength(0);output.Position=0;written=0;
    await Feed(3100);await Wait(()=>game?.Truncated==false&&frame?.Round==1&&active&&game.Frames.Count==1&&plan!=null,"Fresh log");
    writer.WriteLine("Truncating log, which has reached the size limit of 10000KB");
    await Feed(written);await Wait(()=>LimitReached&&frame==null&&plan==null,"Marker without new frame");
    var next=Directory.CreateDirectory(Path.Combine(temp,"Hearthstone_2000_01_02_00_00_00"));
    Poll();await Wait(()=>!busy&&!LimitReached&&frame==null,"Wait for next session");
    using var nextFile=new FileStream(Path.Combine(next.FullName,"Power.log"),FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete,4096,FileOptions.DeleteOnClose);
    using var nextWriter=new StreamWriter(nextFile);
    foreach(string row in input.Take(3100))nextWriter.WriteLine(row);
    nextWriter.Flush();Poll();
    await Wait(()=>!busy&&frame?.Round==1&&active&&plan!=null&&presence=="实时招募","New session folder");
    await Shot(overlay!,"resumed-overlay");overlay!.Close();
    File.WriteAllText(Path.Combine(folder,"stream.txt"),"OK");
   }
   File.WriteAllText(Path.Combine(folder,"smoke.txt"),"OK");
  }catch(Exception e){File.WriteAllText(Path.Combine(folder,"smoke.txt"),e.ToString());}
  Close();
 }
}
