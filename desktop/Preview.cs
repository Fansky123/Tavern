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
   await Wait(()=>frame!=null&&coach.Ready&&plan!=null,"Waiting for coach");
   poller.Stop();
   async Task Shot(Window window,string name){
    await Task.Delay(120);window.UpdateLayout();
    var image=new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth),(int)Math.Ceiling(window.ActualHeight),96,96,PixelFormats.Pbgra32);
    image.Render(window);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
    using var file=File.Create(Path.Combine(folder,name+".png"));encoder.Save(file);
   }
   await Shot(this,"main");
   Navigate(5);await Shot(this,"members");
   if(membership.Endpoint=="http://127.0.0.1:17818"&&Environment.GetEnvironmentVariable("TAVERN_QA_PLAYER") is string player&&Environment.GetEnvironmentVariable("TAVERN_QA_PASSWORD") is string secret){
    await membership.Login(player,secret,false,false);
    await RefreshProfile(true);
    var tier=Environment.GetEnvironmentVariable("TAVERN_QA_TIER")??"premium";
    if(membership.Current?.User.Tier!=tier||membership.Current.Model!=(tier=="premium"?"gpt-6.3-astra":"gpt-6.2-sol")||membership.Current.Pay)throw new Exception("Unexpected membership");
    await Shot(this,"member-account");
    if(Environment.GetEnvironmentVariable("TAVERN_QA_REPLY") is string expected){
     Navigate(0);adviceSource=AdviceSource.Member;CoachTab(3);draft="这一步应该怎么买？";Ask();
     await Wait(()=>!waiting&&answer.Length>0,"Member question");
     if(answer!=expected||membership.Current?.Used!=1)throw new Exception("Member answer or usage mismatch");
     await Shot(this,"member-reply");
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
   if(frame!.Shop.Length>0){Inspect(frame.Shop[0]);await Shot(this,"detail");}
   CoachTab(2);await Shot(this,"counter");
   CoachTab(3);draft="这一步应该怎么买？";Ask();
   await Wait(()=>!waiting&&answer.Length>0,"Local question");
   if(answer.Contains("请求失败"))throw new Exception(answer);
   await Shot(this,"chat");CoachTab(0);
   Navigate(1);await Shot(this,"opponents");
   Navigate(2);await Shot(this,"review");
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
    var stream=Path.Combine(temp,"Power.log");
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
    await Feed(6930);await Wait(()=>frame?.Round==2&&plan!=null,"New turn");
    await Feed(53530);await Wait(()=>pendingOptions!=null&&plan?.Choices.Length==3,"Discover");
    await Shot(this,"discover");
    await Feed(input.Length);await Wait(()=>game?.Truncated==true&&frame?.Round==8&&!active&&plan!=null,"Truncated log");
    output.SetLength(0);output.Position=0;written=0;
    await Feed(3100);await Wait(()=>game?.Truncated==false&&frame?.Round==1&&active&&game.Frames.Count==1&&plan!=null,"Fresh log");
    File.WriteAllText(Path.Combine(folder,"stream.txt"),"OK");
   }
   File.WriteAllText(Path.Combine(folder,"smoke.txt"),"OK");
  }catch(Exception e){File.WriteAllText(Path.Combine(folder,"smoke.txt"),e.ToString());}
  Close();
 }
}
