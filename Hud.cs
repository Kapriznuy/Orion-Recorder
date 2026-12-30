using System;using System.IO;using System.Linq;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Animation;using System.Windows.Threading;
partial class Orion{
 int hudScreen=0,hudGap=14,hudScale=100,hudOpacity=98;
 bool wide,hudClock=true,hudSignal=true,hudMotion=true,hudEdge=true;
 StackPanel badgeFlow;Border hudDemo;
 bool miniReplay=true;
 Window replayMarkWindow;
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ReadStyle(IntPtr hwnd,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int WriteStyle(IntPtr hwnd,int index,int style);
 void SyncReplayMark(){
 bool only=r.Active&&r.Replay&&!r.Recording;
 if(only&&toast!=null)toast.Close();
 if(!only||!miniReplay||!closing||exiting){if(replayMarkWindow!=null&&replayMarkWindow.IsVisible)replayMarkWindow.Hide();return;}
 if(replayMarkWindow==null){
 var grid=new Grid{Width=24,Height=24,IsHitTestVisible=false};
 var shape=Geometry.Parse("M 19,9 A 8,8 0 1 0 19,15 M 19,4 L 19,9 14,9");
 foreach(int width in new[]{4,2})grid.Children.Add(new System.Windows.Shapes.Path{Data=shape,StrokeThickness=width,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Stroke=Brushes.Black});
 grid.Children.Add(new System.Windows.Shapes.Ellipse{Width=7,Height=7,Stroke=Brushes.Black,StrokeThickness=1});
 replayMarkWindow=new Window{Width=24,Height=24,Content=grid,ShowActivated=false,ShowInTaskbar=false,Focusable=false,IsHitTestVisible=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,AllowsTransparency=true,Background=Brushes.Transparent};
 replayMarkWindow.SourceInitialized+=delegate{var h=new System.Windows.Interop.WindowInteropHelper(replayMarkWindow).Handle;WriteStyle(h,-20,ReadStyle(h,-20)|0x080000A0);};
 replayMarkWindow.Closing+=(sender,e)=>{if(!exiting)e.Cancel=true;};
 }
 var children=((Grid)replayMarkWindow.Content).Children;
 var hue=Hue(theme);var paint=new SolidColorBrush(Color.FromRgb((byte)(50+hue.R*.80),(byte)(50+hue.G*.80),(byte)(50+hue.B*.80)));
 ((System.Windows.Shapes.Path)children[1]).Stroke=paint;((System.Windows.Shapes.Ellipse)children[2]).Fill=paint;
 var screens=System.Windows.Forms.Screen.AllScreens;var area=screens[DisplayIndex(screens,hudDevice,hudScreen)].WorkingArea;
 var src=PresentationSource.FromVisual(replayMarkWindow)??PresentationSource.FromVisual(this);
 double k=src==null?1:src.CompositionTarget.TransformFromDevice.M11;
 replayMarkWindow.Left=area.Right*k-36;replayMarkWindow.Top=area.Bottom*k-36;
 if(!replayMarkWindow.IsVisible)replayMarkWindow.Show();
 }

 void ResetHud(){miniReplay=true;corner=0;hudScreen=monitor;hudDevice="";hudGap=14;hudScale=100;hudOpacity=98;wide=false;hudClock=hudSignal=hudMotion=hudEdge=true;}
 void PlaceBadge(){
 if(badge==null||badge.Content==null)return;
 var all=System.Windows.Forms.Screen.AllScreens;
 hudScreen=DisplayIndex(all,hudDevice,hudScreen);var screen=all[hudScreen];var rect=screen.WorkingArea;
 var src=PresentationSource.FromVisual(badge)??PresentationSource.FromVisual(this);var ratio=src==null?1.0:src.CompositionTarget.TransformFromDevice.M11;
 var root=(Border)badge.Content;root.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
 double w=rect.Width*ratio,h=rect.Height*ratio;
 double bw=Math.Min(w,Math.Ceiling(root.DesiredSize.Width)),bh=Math.Min(h,Math.Ceiling(root.DesiredSize.Height));
 badge.Width=Math.Max(1,bw);badge.Height=Math.Max(1,bh);
 double dx=Math.Min((w-bw)/2,hudGap),dy=Math.Min((h-bh)/2,hudGap);
 badge.Left=rect.Left*ratio+(corner%3==0?dx:corner%3==1?(w-bw)/2:w-bw-dx);
 badge.Top=rect.Top*ratio+(corner/3==0?dy:corner/3==1?(h-bh)/2:h-bh-dy);}
 Border Card(TextBlock label,TextBlock mic,Button stop,Button restore,Border level,bool demo){
 var line=Row(label,mic);var commands=Row(stop,restore,new Border{Width=hudSignal?95:0,Child=level});level.HorizontalAlignment=HorizontalAlignment.Left;
 var flow=new StackPanel{Children={line,commands}};
 if(!demo)badgeFlow=flow;
 var edge=Box(flow,9);edge.VerticalAlignment=VerticalAlignment.Center;edge.HorizontalAlignment=HorizontalAlignment.Center;
 PaintHud(edge,stop,flow);return edge;}
 void PaintHud(Border edge,Button stop,StackPanel flow){
 var h=Hue(theme);((Border)((StackPanel)flow.Children[1]).Children[2]).Width=hudSignal?95:0;flow.Orientation=wide?Orientation.Horizontal:Orientation.Vertical;
 edge.BorderBrush=new SolidColorBrush(Color.FromArgb((byte)(hudEdge?172:0),h.R,h.G,h.B));
 byte alpha=(byte)Math.Round(hudOpacity*2.55);
 edge.Background=new LinearGradientBrush(Color.FromArgb(alpha,(byte)(15+h.R/9),(byte)(14+h.G/9),(byte)(22+h.B/9)),Color.FromArgb(alpha,13,14,20),24);
 stop.Background=new SolidColorBrush(Color.FromRgb((byte)(h.R*.46),(byte)(h.G*.42),(byte)(h.B*.46)));stop.Foreground=Brushes.White;stop.Opacity=1;
 edge.LayoutTransform=new ScaleTransform(hudScale*.01,hudScale*.01);}
 void HudTheme(){
 hudAccent=new SolidColorBrush(Hue(theme));PaintHud((Border)badge.Content,quick,badgeFlow);
 expand.Foreground=hudAccent;expand.Background=Paint("#322831");badgeText.Foreground=Brushes.White;
 bool ring=r.Replay&&!r.Recording;
 micGlyph.Visibility=ring?Visibility.Collapsed:Visibility.Visible;
 ((StackPanel)badgeFlow.Children[1]).Children[2].Visibility=ring?Visibility.Collapsed:Visibility.Visible;
 if(ring)badgeFlow.Orientation=Orientation.Horizontal;
 badgeText.Width=ring?146:hudClock?177:110;hudLast=null;}
 void DemoCard(){
 var label=Label("",14);label.Width=hudClock?177:110;label.FontFamily=new FontFamily("Consolas");
 label.Inlines.Add(new System.Windows.Documents.Run("● REC"){Foreground=Paint("#FF505F"),FontWeight=FontWeights.Bold});
 if(hudClock)label.Inlines.Add(new System.Windows.Documents.Run("  00:00:04"));
 var mic=Label("\uEC54",25,"#FF647A");mic.FontFamily=new FontFamily("Segoe MDL2 Assets");
 var stop=Btn(T("halt"),delegate{},88);stop.Focusable=false;
 var spare=new Button{Visibility=Visibility.Collapsed};var level=new Border{Width=hudSignal?86:0,Height=5,Background=Paint("#554E4755"),CornerRadius=new CornerRadius(3)};
 var card=Card(label,mic,stop,spare,level,true);card.IsHitTestVisible=false;
 hudDemo.Child=card;}
 void HudRange(string name,int low,int max,int current,Action<int> apply,string suffix){
 var control=Level(name,max,current,304,low);var value=Label(current+suffix,14);value.FontFamily=new FontFamily("Consolas");
 var demo=hudDemo;bool pendingPaint=false;control.ValueChanged+=delegate{int v=(int)control.Value;apply(v);value.Text=v+suffix;control.ToolTip=value.Text;
 if(pendingPaint)return;pendingPaint=true;Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(()=>{pendingPaint=false;if(exiting||tab!=9||hudDemo!=demo||demo==null)return;HudTheme();var card=(Border)hudDemo.Child;var stack=(StackPanel)card.Child;PaintHud(card,(Button)((StackPanel)stack.Children[1]).Children[0],stack);PlaceBadge();}));};
 
 Line(name,control,value);}
 void HudPage(){
 var map=new StackPanel();for(int y=0;y<3;y++){var row=Row();for(int x=0;x<3;x++){
 int n=y*3+x;var b=Choice(n==corner?"●":"·",n==corner,()=>corner=n,49);b.Height=24;row.Children.Add(b);}map.Children.Add(row);}
 var displays=System.Windows.Forms.Screen.AllScreens;var picker=Choice(T("display")+" "+(hudScreen<displays.Length?hudScreen+1:1)+" / "+displays.Length,false,()=>{hudScreen=(hudScreen+1)%displays.Length;hudDevice=displays[hudScreen].DeviceName;},171);
 var left=new StackPanel{Children={picker,Box(map,4)}};left.Width=190;
 hudDemo=new Border{Width=596,Height=146,VerticalAlignment=VerticalAlignment.Center,Background=Paint("#181F2C"),CornerRadius=new CornerRadius(15)};
 DemoCard();page.Children.Add(Row(left,hudDemo));
 page.Children.Add(Label(T("demoNote"),12,"#D9C3CF"));
 Line("arrangement",Choice(T("vertical"),!wide,()=>wide=false,179),Choice(T("horizontal"),wide,()=>wide=true,179));
 HudRange("gap",0,96,hudGap,v=>hudGap=v," px");HudRange("zoom",75,125,hudScale,v=>hudScale=v,"%");
 HudRange("opacity",45,100,hudOpacity,v=>hudOpacity=v,"%");
 Line("elementsHud",Setting("timeHud",hudClock,()=>hudClock=!hudClock,134),Setting("signalHud",hudSignal,()=>hudSignal=!hudSignal,180),Setting("edgeHud",hudEdge,()=>hudEdge=!hudEdge,135));
 Line("replayTitle",Setting("miniReplay",miniReplay,()=>miniReplay=!miniReplay,310));Line("motion2",Setting("hudFx",hudMotion,()=>hudMotion=!hudMotion,185),Choice(T("hudReset"),false,ResetHud,220));
 if(effects&&!light&&hudMotion)Fade(hudDemo,.68,1);}
 bool showName=true;StackPanel brand;
 void ToggleName(){showName=!showName;SwapIdentity(brand,showName);}
 void ToggleAvatar(){avatar=!avatar;motion.Enable(AnimateAvatar&&IsVisible&&!closing,false);SwapIdentity(mascot,avatar);}
 void SwapIdentity(FrameworkElement el,bool visible){
 Save();
 double from=el.Visibility==Visibility.Collapsed?0:el.Opacity;
 el.Visibility=Visibility.Visible;BuildPage();
 if(effects&&!light&&transitions)Fade(el,from,visible?1:0,()=>{if(el==mascot&&!avatar||el==brand&&!showName)el.Visibility=Visibility.Collapsed;});
 else{el.BeginAnimation(OpacityProperty,null);el.Opacity=visible?1:0;el.Visibility=visible?Visibility.Visible:Visibility.Collapsed;}}
 void HudLabel(bool active,bool replay,bool paused,string time){
 string title=active?(paused?T("pause"):"● REC"):T("ready");
 string tail=active&&hudClock?"  "+time:"";
 if(title+tail==hudLast)return;hudLast=title+tail;badgeText.Inlines.Clear();
 badgeText.Inlines.Add(new System.Windows.Documents.Run(title){Foreground=active&&!paused&&(!replay||r.Shared)?Paint("#FF505F"):hudAccent,FontWeight=FontWeights.Bold});
 badgeText.Inlines.Add(new System.Windows.Documents.Run(tail));}
 void Meters(){
 bool mic=q.Mic&&r.Recording;micGlyph.ToolTip=T(mic?"micOn":"micOff");expand.Visibility=r.Active?Visibility.Collapsed:Visibility.Visible;meterBar.Visibility=mic&&hudSignal?Visibility.Visible:Visibility.Collapsed;micGlyph.Text=mic?"\uE720":"\uEC54";micGlyph.Foreground=mic?(Brush)micGlyph.Resources["meter"]:hudAccent;
 if(badge.IsVisible&&mic){double y=1-Meter(r.MicPeak);
 meterBar.Width=95*(1-y);meterBar.ToolTip=r.MicPeak<=0?"−∞ dBFS":(20*Math.Log10(r.MicPeak/32768.0)).ToString("0")+" dBFS";
 foreach(var stop in new[]{fillStart,fillEnd})if(effects&&!light&&hudMotion)Tween(stop,GradientStop.OffsetProperty,y,y<stop.Offset?55:210);else{stop.BeginAnimation(GradientStop.OffsetProperty,null);stop.Offset=y;}}
 if(!closing&&r.Recording)status.Text=RecordLabel();}
 async System.Threading.Tasks.Task<bool> Pick(){
 if(preview||r.Busy||r.Active)return false;systemDialog=true;Topmost=false;try{return await r.SelectSource(handle);}catch(Exception ex){ringPage=pickRing;r.SourceError(ex,Effective(pickRing),pickRing);if(!closing){intent=0;tab=4;}return false;}finally{Topmost=true;Activate();systemDialog=false;BuildPage();}}
 string[] Videos(){return new[]{Recorder.Folder,Recorder.ReplayFolder}.Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists).SelectMany(dir=>Directory.GetFiles(dir,"*.mp4")).Where(x=>x!=r.CurrentFile&&x!=r.ExportFile&&!x.EndsWith(".part.mp4")&&(Path.GetFileName(x).StartsWith("Replay_")||Path.GetFileName(x).StartsWith("Orion_"))).OrderByDescending(File.GetLastWriteTimeUtc).ToArray();}
 void Last(){try{var f=Videos().FirstOrDefault();if(f==null)Navigate(3);else Open(f);}catch{caption.Text=T("path");}}
 void Open(string file){
 try{if(file==Recorder.Folder){Directory.CreateDirectory(file);System.Diagnostics.Process.Start("explorer.exe","\""+file+"\"");}
 else{if(!File.Exists(file))throw new IOException();System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file){UseShellExecute=true});}
 if(toast!=null)toast.Close();if(!closing)HidePanel(false);}
 catch{Restore();caption.Text=T("path");}}
 int galleryPage;
 void Gallery(){
 try{var items=Videos();galleryPage=Math.Min(galleryPage,Math.Max(0,(items.Length-1)/5));
 var prev=Btn("‹",()=>{galleryPage--;BuildPage();},46);prev.IsEnabled=galleryPage>0;
 var next=Btn("›",()=>{galleryPage++;BuildPage();},46);next.IsEnabled=items.Length>5*(galleryPage+1);
 page.Children.Add(Row(Btn(T("folder"),Folder,230),Btn(T("last"),Last,215),prev,Label((galleryPage+1).ToString()),next));
 if(items.Length==0)page.Children.Add(Label(T("none")));
 foreach(var file in items.Skip(galleryPage*5).Take(5)){
 var info=new FileInfo(file);var pic=new Image{Width=113,Height=64};var desc=Label((info.Name.StartsWith("Replay")?T("replayTitle"):T("rec"))+"   ·   "+info.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")+"   ·   "+(info.Length/1048576.0).ToString("0.0")+" MB");desc.Width=395;
 var duration=Label("…");duration.Width=82;var f=file;var open=Btn(T("play"),()=>Open(f),128);
 page.Children.Add(Box(Row(pic,desc,duration,open),5));Thumb(file,pic,duration);}}
 catch{page.Children.Add(Label(T("path")));}}
 async void Thumb(string f,Image image,TextBlock label){
 try{var meta=await Recorder.Metadata(f);Dispatcher.Invoke(()=>{label.Text=TimeSpan.FromSeconds(meta.Item1).ToString(@"hh\:mm\:ss");
 if(meta.Item2!=null)using(var s=new MemoryStream(meta.Item2)){image.Source=System.Windows.Media.Imaging.BitmapFrame.Create(s,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);}});}
 catch{if(!Dispatcher.HasShutdownStarted)Dispatcher.Invoke(()=>label.Text="—");}}
 void Toast(string file,double seconds){
 if(exiting)return;if(toast!=null)toast.Close();
 var w=toast=new Window{ShowActivated=false,ShowInTaskbar=false,Topmost=true,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,Width=408,Height=86,Top=Top+Height-130,Left=Left+Width-428};
 if(corner==8)w.Left=Left+20;
 var t=Label(T(Path.GetFileName(file).StartsWith("Replay")?"saved":"done")+"   "+TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss"));t.Width=230;
 w.Content=Box(Row(t,Btn(T("play"),()=>Open(file),126)),8);
 var timeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};timeout.Tick+=delegate{timeout.Stop();if(pop&&effects&&!light)Fade(w,1,0,w.Close);else w.Close();};w.Closed+=delegate{timeout.Stop();if(toast==w)toast=null;};w.Show();timeout.Start();if(pop&&effects&&!light)Fade(w,0,1);}
}







