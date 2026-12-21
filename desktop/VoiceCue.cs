namespace Tavern;

// Keep only a short cue per decision. Revisiting the same match, late replies,
// or a log going stale must never restart a previous cue.
sealed class VoiceCue {
 readonly HashSet<string> keys=[];
 readonly Queue<string> recent=[];
 public string? Take(bool enabled,bool active,string key,string message){
  if(!enabled||!active||string.IsNullOrWhiteSpace(key)||string.IsNullOrWhiteSpace(message)||keys.Contains(key))return null;
  var plain=new string(message.Where(x=>char.IsLetterOrDigit(x)||"。？！,，、：；. ".Contains(x)).Take(76).ToArray()).Trim();
  if(plain.Length==0)return null;
  int end=plain.IndexOfAny(['。','！','？'],Math.Min(plain.Length,6));
  keys.Add(key);recent.Enqueue(key);
  while(recent.Count>128)keys.Remove(recent.Dequeue());
  return end>0?plain[..(end+1)]:plain;
 }
}
