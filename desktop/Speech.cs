using System.Runtime.InteropServices;
namespace Tavern;

// Windows SAPI with plain-text, asynchronous and purge-before-play flags.
// No model call, microphone access or audio files are needed.
sealed class Speech:IDisposable {
 dynamic? output;
 public bool Say(string words){
  try{
   if(output==null){
    var type=Type.GetTypeFromProgID("SAPI.SpVoice");
    if(type==null)return false;
    output=Activator.CreateInstance(type);
    if(output==null)return false;
    dynamic voices=output.GetVoices("Language=804","");
    try{if(voices.Count>0)output.Voice=voices.Item(0);}
    finally{Marshal.ReleaseComObject(voices);}
   }
   output.Speak(words,1|2|16);
   return true;
  }catch{Dispose();return false;}
 }
 public void Stop(){
  if(output==null)return;
  try{output.Speak("",1|2|16);}catch{}
 }
 public void Dispose(){
  if(output==null)return;
  Stop();try{Marshal.ReleaseComObject(output);}catch{}
  output=null;
 }
}

public partial class MainWindow {
 readonly Speech speaker=new();
 readonly VoiceCue voiceGate=new();
 void SpeakDecision(){
  if(closed||preview!=null||!prefs.Speak||!CanAuto||Reviewing||waiting||game==null)return;
  var choice=pendingOptions;
  bool model=reviewLive&&!reviewFailed&&autoAnswer!=""&&reviewTurn==TurnKey(reviewMember)
    &&(choice!=null||ReferenceEquals(reviewedFrame,frame));
  string key=TurnKey(false);
  string label=choice?.Kind??$"第{frame!.Round}轮";
  string words="";
  if(model)words=autoAnswer;
  else if(choice is {Heroes:false}&&plan?.Choices.FirstOrDefault() is {} pick&&pick.Index>=0&&pick.Index<choice.Options.Length)
   words="先看"+Catalog.Name(choice.Options[pick.Index])+"。"+pick.Why;
  else if(choice==null&&plan!=null)words=plan.Title+"。"+plan.Economy;
  if(words==""||voiceGate.Take(true,CanAuto,key,label+"，"+words) is not {} cue)return;
  if(!speaker.Say(cue))Foot.Text="未能播放语音。请在 Windows 设置中检查本地语音包和输出设备。";
 }
}
