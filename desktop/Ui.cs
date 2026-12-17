using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Automation;
namespace Tavern;

static class Ui {
 public const string Honey="#FFDC92",Cream="#F9E9D0",Soft="#D6BA99",Mint="#91E7D3",Ink="#3E2319",Tea="#73452B",Pine="#135D5C",Berry="#923A1F";
 static readonly Dictionary<string,SolidColorBrush> brushes=[];
 static readonly Dictionary<string,BitmapSource> icons=[];
 public static SolidColorBrush B(string s){
  if(brushes.TryGetValue(s,out var brush))return brush;
  brush=(SolidColorBrush)new BrushConverter().ConvertFromString(s)!;brush.Freeze();brushes[s]=brush;return brush;
 }
 public static Brush Fade(params string[] colors){
  var g=new LinearGradientBrush(){StartPoint=new(0,0),EndPoint=new(0,1)};
  for(int i=0;i<colors.Length;i++)g.GradientStops.Add(new(B(colors[i]).Color,(double)i/(colors.Length-1)));
  g.Freeze();return g;
 }
 public static StackPanel Vertical(params UIElement[] items){var p=new StackPanel();foreach(var v in items)p.Children.Add(v);return p;}
 public static StackPanel Horizontal(params UIElement[] items){var p=Vertical(items);p.Orientation=Orientation.Horizontal;return p;}
 public static TextBlock Tx(string s,double size=14,string fg=Cream,bool bold=false,double before=0,double after=0){
  return new(){Text=s,Foreground=B(fg),FontWeight=bold?FontWeights.Bold:FontWeights.Normal,FontSize=size,VerticalAlignment=VerticalAlignment.Center,Margin=new(0,before,0,after),TextWrapping=TextWrapping.Wrap,LineHeight=Math.Ceiling(size*1.52)};
 }
 public static TextBlock One(string s,double size=14,string fg=Cream,bool bold=false,double width=double.NaN){
  var x=Tx(s,size,fg,bold);x.Width=width;x.TextWrapping=TextWrapping.NoWrap;x.TextTrimming=TextTrimming.CharacterEllipsis;return x;
 }
 public static TextBlock Glyph(string code,double size=16,string color=Honey){
  var t=One(code,size,color);t.FontFamily=new("Segoe MDL2 Assets");t.LineHeight=double.NaN;return t;
 }
 public static TextBlock TitleText(string s,double size=24,string fg=Honey){
  var x=Tx(s,size,fg,true);x.FontFamily=new("KaiTi");return x;
 }
 public static Border Box(UIElement body,string bg,string edge,double pad=10,double radius=6,double border=1){
  return new(){Background=B(bg),BorderBrush=B(edge),BorderThickness=new(border),Child=body,CornerRadius=new(radius),Padding=new(pad)};
 }
 public static Border Divider(double above=10,double below=10,string color="#597A472B")=>new(){Background=B(color),Height=1,Margin=new(0,above,0,below)};
 public static DockPanel Split(UIElement left,UIElement right){
  var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);p.Children.Add(right);p.Children.Add(left);return p;
 }
 public static Button Act(object label,Action click,bool bare=false,string? tip=null){
  var b=new Button{Content=label,Cursor=Cursors.Hand,VerticalContentAlignment=VerticalAlignment.Center};
  if(bare)b.SetResourceReference(FrameworkElement.StyleProperty,"Bare");
  if(tip!=null)b.ToolTip=tip;
  b.Click+=(_,_)=>click();
  return b;
 }
 public static Button Small(object label,Action click,bool selected=false,string? tip=null){
  var b=Act(label,click,false,tip);b.Padding=new(11,5,11,5);b.Margin=new(0,0,7,0);b.FontSize=13;
  if(selected){b.Background=B("#23625F");b.BorderBrush=B("#7FEAD3");b.Foreground=B("#E4FFF5");}
  return b;
 }
 public static Button PaperBtn(object label,Action click,bool active=false){
  var b=Act(label,click);b.Background=B(active?"#155857":"#0F823A10");b.BorderBrush=B(active?"#104448":"#966C492F");
  b.Padding=new(10,6,10,6);b.Foreground=B(active?Cream:Ink);b.FontSize=13;
  return b;
 }
 public static ScrollViewer Scroll(UIElement el)=>new(){Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 static BitmapSource CropPrintMargin(BitmapImage source){
  var pixels=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
  int w=pixels.PixelWidth,h=pixels.PixelHeight;
  var data=new byte[w*h*4];
  pixels.CopyPixels(data,4*w,0);
  int Trim(bool rows,bool end){
   int length=rows?w:h,depth=rows?h:w;
   for(int k=0;k<depth/4;k++){
    int hits=0,coord=end?depth-1-k:k;
    for(int j=0;j<length;j+=3){
     int i=4*(rows?coord*w+j:j*w+coord);
     if(data[i]<233||data[i+1]<233||data[i+2]<233)hits++;
    }
    if(hits>length/13)return k+1;
   }
   return 0;
  }
  int left=Trim(false,false),right=Trim(false,true),top=Trim(true,false),bottom=Trim(true,true);
  var clip=new CroppedBitmap(source,new Int32Rect(left,top,w-left-right,h-top-bottom));
  clip.Freeze();return clip;
 }
 static BitmapSource Asset(string name,bool card=false){
  string key=(card?"art/":"local/")+name;
  if(icons.TryGetValue(key,out var fromCache))return fromCache;
  var image=new BitmapImage();
  image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
  if(card){
   using var s=typeof(Ui).Assembly.GetManifestResourceStream("Tavern.Art."+name+".jpg");
   if(s==null)return Asset("back");
   image.StreamSource=s;image.EndInit();
  }else{image.UriSource=new Uri("pack://application:,,,/Style/"+name+".png",UriKind.Absolute);image.EndInit();}
  image.Freeze();return icons[key]=card?CropPrintMargin(image):image;
 }
 public static Image Sigil(string name,double size){
  var i=new Image{Source=Asset(name),Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
  RenderOptions.SetBitmapScalingMode(i,BitmapScalingMode.HighQuality);return i;
 }
 public static Grid Badge(string style,string number,double size=34,double font=16){
  var a=new Grid{Width=size,Height=size};
  a.Children.Add(Sigil(style,size));var n=One(number,font,"#FFFFFF",true);n.FontFamily=new("Cambria");
  n.LineHeight=double.NaN;n.Effect=new DropShadowEffect{Direction=275,ShadowDepth=1,Color=Colors.Black,Opacity=1,BlurRadius=3};
  n.HorizontalAlignment=HorizontalAlignment.Center;n.Margin=new(0,style=="life"?4:0,0,0);a.Children.Add(n);return a;
 }
 public static Grid Portrait(string code,double size,bool gold=false,bool square=false,bool shield=false){
  var x=new Grid{Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  double m=size>=60?3:1.8;
  var ring=new Border{Background=gold?Fade("#FFF7BB","#FAB835","#8A4416","#FFCE49","#FFEC8F"):Fade("#FFE7AA","#996441","#5B352D","#BC844E","#EEB770"),
    CornerRadius=new(square?size*.16:size/2),BorderThickness=new(1.5),BorderBrush=B("#230F11")};
  x.Children.Add(ring);
  var img=new ImageBrush(Asset(Catalog.Find(code).Art,true)){Stretch=Stretch.UniformToFill};
  var inside=new Border{Margin=new(m+1.5),Background=img,CornerRadius=new(square?size*.13:size/2),BorderThickness=new(1.3),BorderBrush=B("#3C2018")};
  RenderOptions.SetBitmapScalingMode(inside,BitmapScalingMode.HighQuality);x.Children.Add(inside);
  if(shield)x.Children.Add(new Ellipse{Stroke=Fade("#FFFFCE","#FFC647","#FFEE94"),StrokeThickness=2.3,Margin=new(-2),Effect=new DropShadowEffect{Color=Color.FromRgb(255,184,19),BlurRadius=8,ShadowDepth=0,Opacity=.9}});
  return x;
 }
 static void Place(Panel el,FrameworkElement what,double l,double t){
  what.VerticalAlignment=VerticalAlignment.Top;what.HorizontalAlignment=HorizontalAlignment.Left;what.Margin=new(l,t,0,0);el.Children.Add(what);
 }
 public static Button Token(Piece card,Action pick,bool small=false,bool best=false,string? tag=null){
  var c=Catalog.Find(card.Code);
  var a=new Grid{Width=116,Height=small?116:140,ClipToBounds=false};
  double size=small?78:98,x=(116-size)/2;
  if(best){
   var glow=new RadialGradientBrush(B("#AB41DED1").Color,B("#003AB4B3").Color);
   a.Children.Add(new Ellipse{Fill=glow,Margin=new(-7,-5,-7,12)});
  }
  if(card.Taunt)Place(a,new Border{Background=Fade("#DAD5C8","#635866","#FAEED1"),BorderBrush=B("#473331"),BorderThickness=new(2),Width=size+8,Height=size+3,CornerRadius=new(8,8,32,32)},x-4,6);
  Place(a,Portrait(card.Code,size,c.Golden,!c.Minion,card.Shield),x,5);
  if(c.Tier>0)Place(a,Badge("crystal",c.Tier.ToString(),small?27:32,small?16:18),x-3,1);
  if(c.Minion){
   int? atk=card.Attack??c.Attack,hp=card.Health??c.Health;
   Place(a,Badge("attack",atk?.ToString()??"?",small?30:36,atk>=100?13:18),x-4,size-23);
   Place(a,Badge("life",hp?.ToString()??"?",small?30:36,hp>=100?13:18),x+size-(small?26:30),size-23);
  }else if(!small&&c.Type=="BATTLEGROUND_SPELL"&&c.Cost!=null){
   Place(a,Badge("coin",(card.Cost??c.Cost).ToString()!,30,16),x+size-25,size-19);
  }
  if(best||tag!=null||card.Frozen||c.Golden){
   var t=One(tag??(best?"优先":card.Frozen?"冻结":"金色"),11,best||card.Frozen?"#F2FFFE":"#482110",true);
   var flag=Box(t,best?"#10635A":card.Frozen?"#2B6B95":"#FFD169",best?"#72E8CD":"#FFECB3",0,4);
   flag.Padding=new(4,0,4,0);Place(a,flag,116-x-30,5);
  }
  var caption=One(c.Name,c.Name.Length>7?13:14.5,c.Golden?"#FFD675":best?"#94FFE4":"#FFF3DB",true,114);
  caption.TextAlignment=TextAlignment.Center;caption.Effect=new DropShadowEffect{BlurRadius=3,Opacity=.9,ShadowDepth=1};
  Place(a,caption,1,small?91:113);
  var b=Act(a,pick,true);b.Padding=new(0);b.BorderThickness=new(1);b.Margin=new(1,0,1,0);
  string lines=$"{c.Name}   {c.Kind}"+(c.Tier>0?$"   {c.Tier} 星":"")+(card.Shield?"   圣盾":"")+(card.Taunt?"   嘲讽":"")+(c.Text!=""?"\n"+c.Text:"");
  b.ToolTip=new ToolTip{Content=Tx(lines,14,Cream),MaxWidth=290,Background=B("#FA291B20"),BorderBrush=B("#D6A565"),Padding=new(13)};
  ToolTipService.SetInitialShowDelay(b,190);AutomationProperties.SetName(b,lines);
  return b;
 }
}
