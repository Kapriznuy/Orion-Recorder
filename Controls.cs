using System.Windows.Input;using System;using System.IO;using System.Linq;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Animation;using System.Windows.Threading;
partial class Orion{
 bool tileFX=true,iconFX=true,chibiFX=true,transitions=true,pop=true,light;
 int speed=100,anchor=3,zoom=100,gap=16,corner=0,theme;
 string[] accents={"FF647A","689CFF","32DE99","FF8126","C18AFF","38DCEF","DC74FF"};
 string[] palettes={"Burgundy","Midnight Blue","Emerald","Amber","Violet","Arctic Cyan"};
 FrameworkElement mascot;StackPanel tiles,mainPanel;Border toolsRow,indicator;
 Window toast;
 bool AnimateAvatar{get{return avatar&&effects&&!light&&chibiFX;}}
 string Extras(){return String.Join(",",new int[]{q.Minutes,q.SystemGain,q.MicGain,speed,anchor,zoom,gap,corner,theme,tileFX?1:0,iconFX?1:0,chibiFX?1:0,transitions?1:0,pop?1:0,light?1:0,q.Mic?1:0,tileSpeed,iconSpeed,avatarSpeed,volume,fx?1:0,full?1:0,preset,hudScreen,hudGap,hudScale,hudOpacity,wide?1:0,hudClock?1:0,hudSignal?1:0,hudMotion?1:0,hudEdge?1:0,showName?1:0,miniReplay?1:0});}
 void LoadExtras(string s){
 var v=s.Split(',').Select(int.Parse).ToArray();if((v.Length!=16&&v.Length!=22&&v.Length!=23&&v.Length!=32&&v.Length!=33&&v.Length!=34)||v.Any(x=>x<0||x>200)||v[0]<1||v[0]>10||v[3]<50||v[4]>8||v[5]<50||v[7]>8||v[8]>6)return;
 q.Minutes=v[0];q.SystemGain=v[1];q.MicGain=v[2];speed=v[3];anchor=v[4];zoom=v[5];gap=v[6];corner=v[7];theme=v[8];
 tileFX=v[9]>0;iconFX=v[10]>0;chibiFX=v[11]>0;transitions=v[12]>0;pop=v[13]>0;light=v[14]>0;q.Mic=v[15]>0;if(v.Length>=22){tileSpeed=Math.Max(50,v[16]);iconSpeed=Math.Max(50,v[17]);avatarSpeed=Math.Max(50,v[18]);volume=Math.Min(100,v[19]);fx=v[20]>0;full=v[21]>0;preset=v.Length>=23?Math.Min(12,v[22]):0;hudScreen=monitor;if(v.Length>=32){hudScreen=v[23];hudGap=Math.Min(96,v[24]);hudScale=Math.Max(75,Math.Min(125,v[25]));hudOpacity=Math.Max(45,Math.Min(100,v[26]));wide=v[27]>0;hudClock=v[28]>0;hudSignal=v[29]>0;hudMotion=v[30]>0;hudEdge=v[31]>0;showName=v.Length<33||v[32]>0;miniReplay=v.Length<34||v[33]>0;}}}
 Color Hue(int i){return (Color)ColorConverter.ConvertFromString("#"+accents[i]);}
 Brush Tint(string hex){
 Color c=(Color)ColorConverter.ConvertFromString(hex);
 if(theme>0&&new[]{"#FF647A","#FF9CA8","#805D3847","#322831","#37242F","#DC7D112D","#DE1D1821","#F4111016","#B61536","#DBB7C3","#D4B6BF","#D9C3CF"}.Contains(hex)){
 var h=Hue(theme);double f=c.R/255.0;
 if(c.R<35)f=.10;
 c=Color.FromArgb(c.A,(byte)(10+h.R*f*.94),(byte)(10+h.G*f*.94),(byte)(16+h.B*f*.92));}
 return new SolidColorBrush(c);}
 void Themes(){
 for(int j=0;j<2;j++){var row=Row();for(int i=j*3;i<j*3+3;i++){
 int n=i;var b=Choice(T("theme"+i),theme==i,()=>theme=n,167);
 var c=Hue(i);c.A=(byte)(theme==i?168:78);var grad=new LinearGradientBrush(c,Color.FromRgb(26,24,36),25);b.Background=grad;
 b.MouseEnter+=delegate{if(!light&&effects&&transitions)grad.GradientStops[0].BeginAnimation(GradientStop.ColorProperty,new ColorAnimation(Hue(n),TimeSpan.FromMilliseconds(180)));};
 b.MouseLeave+=delegate{grad.GradientStops[0].BeginAnimation(GradientStop.ColorProperty,null);};
 row.Children.Add(b);}Line(j==0?"themes":"",row);}Line("custom",Btn(T("customEdit")+"   #"+accents[6],()=>Navigate(11),275,theme==6));}
 void ArrangePanel(double left,double spanWidth){
 body.HorizontalAlignment=(HorizontalAlignment)(anchor%3);body.VerticalAlignment=(VerticalAlignment)(anchor/3);
 var d=Math.Min(gap,Math.Min(spanWidth,Height)*.12);body.Margin=new Thickness(d);
 double size=Math.Min(zoom*.01,Math.Min((spanWidth-2*d)/(full?1010:tab==0?490:Narrow?630:865),(Height-2*d)/(tab==0?(full?480:705):tab==1?918:785)));
 size=Math.Max(.1,size);if(!full){double span=Math.Min(spanWidth,Math.Ceiling((tab==0?580:Narrow?680:940)*size+2*d));left+=Math.Round((spanWidth-span)*(anchor%3)*.5);spanWidth=span;}Left=left;Width=spanWidth;body.LayoutTransform=new ScaleTransform(size,size);}
 void PositionControls(){
 var map=new StackPanel();for(int y=0;y<3;y++){var row=Row();for(int x=0;x<3;x++){
 int n=y*3+x;var b=Choice(n==anchor?"●":"·",n==anchor,()=>anchor=n,53);b.Height=26;row.Children.Add(b);}map.Children.Add(row);}
 Line("position",Box(map,4),Setting("full",full,()=>full=!full,180));
 Line("appearance",Btn(ToggleTitle("showAvatar",avatar),ToggleAvatar,236,avatar),Btn(ToggleTitle("showName",showName),ToggleName,236,showName));
 Line("zoom",new[]{70,85,100,115}.Select(v=>(UIElement)Choice(v+"%",zoom==v,()=>zoom=v)).ToArray());
 Line("gap",new[]{0,16,42,72}.Select(v=>(UIElement)Choice(v+" px",gap==v,()=>gap=v)).ToArray());}

 Button expand;Border meterBar;int tileSpeed=100,iconSpeed=100,avatarSpeed=100,volume=20,intent,generation;
 bool fx,full;
 void ResetMotion(){
 ++nav;++generation;body.BeginAnimation(OpacityProperty,null);body.Opacity=closing?0:1;body.RenderTransform=Transform.Identity;
 if(closing&&IsVisible)Hide();}
 FrameworkElement Asset(string key){
 using(var reader=new StreamReader(typeof(Orion).Assembly.GetManifestResourceStream(key))){
 string xml=reader.ReadToEnd();
 if(theme!=0)xml=System.Text.RegularExpressions.Regex.Replace(xml,@"#[0-9A-Fa-f]{6}\b",m=>{
 var c=(Color)ColorConverter.ConvertFromString(m.Value);if(c.R<=c.G+10||c.R<c.B+8)return m.Value;
 var h=Hue(theme);double f=c.R/255.0;double white=Math.Min(c.G,c.B)/255.0*.72;
 return Color.FromRgb((byte)(h.R*f+(255-h.R*f)*white),(byte)(h.G*f+(255-h.G*f)*white),(byte)(h.B*f+(255-h.B*f)*white)).ToString();});
 return (FrameworkElement)System.Windows.Markup.XamlReader.Parse(xml);}}
 System.Media.SoundPlayer player;
 int preset;
 byte[] CueBytes(int kind){
 using(var s=new MemoryStream()){var w=new BinaryWriter(s);int count=kind==0?1200:3200;int bytes=count*2;
 w.Write(0x46464952);w.Write(36+bytes);w.Write(0x45564157);w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(bytes);
 var rng=new Random(163+kind+71*preset);double phase=0,noise=0;
 for(int j=0;j<count;j++){
 double t=j/(double)count;double f=(preset==0?440:preset==1?660:310)*(kind==0?1.7:kind==1?.72+t:kind==2?1.38-t*.8:1.2+.18*Math.Sin(5*t));
 phase+=6.283185*f/22050;noise=.72*noise+.28*(2*rng.NextDouble()-1);
 double env=(1-Math.Exp(-t*80))*Math.Exp(-t*(kind==0?9:5))*(1-t);
 double signal=(Math.Sin(phase)+.16*Math.Sin(phase*2.36)+(preset==2?1:.24)*noise)*env;
 if(preset>=3){
 double time=j/22050.0;double sweep=kind==1?1+t*.44:kind==2?1.4-t*.5:kind==3?1.12:1;
 double pulse=Math.Sin(t*Math.PI);double tail=Math.Exp(-t*7);double grain=noise*2.4;
 switch(preset){
 case 3:signal=grain*pulse*.63;break;
 case 4:signal=grain*pulse*(.46+.37*Math.Cos(t*13));break;
 case 5:signal=(noise+.38*Math.Sin(1130*time))*pulse*pulse;break;
 case 6:signal=Math.Sin(2*Math.PI*110*time*sweep)*tail;break;
 case 7:signal=Math.Sin(2*Math.PI*(1350-940*t)*time*sweep)*env;break;
 case 8:signal=(.6*Math.Sin(7450*time*sweep)+.25*Math.Sin(11800*time))*env;break;
 case 9:signal=(grain*.52+Math.Sin(2500*time*sweep)*.48)*tail;break;
 case 10:signal=Math.Sin(3100*time*sweep+2*Math.Sin(115*time))*pulse*tail*3;break;
 case 11:signal=(.62*Math.Sin(1830*time*sweep)+.38*Math.Sin(2200*time*sweep))*env;break;
 default:signal=(Math.Sin(5100*time*sweep)*.35+grain*.6)*Math.Pow(Math.Sin(t*2*Math.PI),6)*(1-t);break;}
 signal*=Math.Min(1,j/50.0)*Math.Min(1,(count-j)/80.0);}
 w.Write((short)(volume*43*Math.Max(-1,Math.Min(1,signal))));}
 return s.ToArray();}}
 void ClickFx(int kind=0,bool audition=false){
 if((!fx&&!audition)||volume==0||r.Active||r.Busy||preview&&!audition)return;
 #if SYNTHETIC_UI
 CueBytes(kind);return;
 #endif
 try{if(player!=null){player.Stop();player.Dispose();}player=new System.Media.SoundPlayer(new MemoryStream(CueBytes(kind)));player.Play();}catch{}}
 void SourcePage(int next){pickRing=next==2||next==0&&ringPage;intent=next;Navigate(7);}
 string requested="";
 void ConfirmSource(){
 page.Children.Add(Label(T("wanted")+"  "+requested,15));
 page.Children.Add(Label(T("actual")+"  "+r.Selected+"    "+r.Dimensions,18,"#FF647A"));
 page.Children.Add(Label(T("confirmHint"),14));
 var confirm=Btn(T(intent==0?"accept":intent==2?"enable":"start"),()=>{CommitRoute("picker");requested="";int action=intent;intent=0;if(action==0)Navigate(SourceParent);else Start(action==2);},240,true);
 confirm.IsEnabled=!preview&&r.Selected!="";page.Children.Add(Row(confirm,Btn(T("choose"),()=>{r.ClearSource();Navigate(7);},240)));}

 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr MonitorFromPoint(System.Drawing.Point p,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 static IntPtr MonitorHandle(System.Windows.Forms.Screen s){
 var b=s.Bounds;return MonitorFromPoint(new System.Drawing.Point(b.Left+b.Width/2,b.Top+b.Height/2),0);}
 static bool SameWindow(IntPtr h,uint pid){uint now;return GetWindowThreadProcessId(h,out now)!=0&&now==pid;}
 void Sources(){
 page.Children.Add(Label(T(Recorder.CanTarget?(intent==1?"directRecord":intent==2?"directReplay":"direct"):"fallback"),13));var list=new StackPanel();
 Action<string,bool,IntPtr,Func<bool>> add=(name,monitorSource,target,valid)=>{
 var b=Btn("",async ()=>{if(preview||r.Active||r.Busy||r.Saving||r.Requesting||tab!=7)return;
 if(target!=IntPtr.Zero&&valid()&&r.Target(target,monitorSource)){
 var route=monitorSource?System.Windows.Forms.Screen.AllScreens.Where(sc=>MonitorHandle(sc)==target).Select(DisplayKey).FirstOrDefault():WindowKey(target);CommitRoute(String.IsNullOrEmpty(route)?"picker":route);requested="";int next=intent;intent=0;if(next==0)Navigate(SourceParent);else Start(next==2);return;}
 if(target!=IntPtr.Zero){caption.Text=T("fallback");await System.Windows.Threading.Dispatcher.Yield(DispatcherPriority.Background);if(closing||tab!=7)return;}
 if(!await Pick()){Update();return;}
 if(tab!=7||closing){r.ClearSource();return;}if(r.Selected=="")return;
 requested=name;Navigate(8);},540);
 var icon=Label(monitorSource?"\uE7F4":"\uE737",19,"#FF647A");icon.FontFamily=new FontFamily("Segoe MDL2 Assets");
 var t=Label(name,14);t.Width=468;t.TextWrapping=TextWrapping.NoWrap;t.TextTrimming=TextTrimming.CharacterEllipsis;
 b.Content=Row(icon,t);b.ToolTip=name;b.IsEnabled=!preview;list.Children.Add(b);};
 page.Children.Add(Label(T("whole"),16,"#FF647A"));
 var screens=System.Windows.Forms.Screen.AllScreens;uint self=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
 foreach(var sc in screens.OrderByDescending(s=>s.Primary)){
 var h=MonitorHandle(sc);var device=sc.DeviceName;
 add(T("display")+" "+(Array.IndexOf(screens,sc)+1)+"    "+sc.Bounds.Width+" × "+sc.Bounds.Height+(sc.Primary?"    "+T("primary"):""),true,h,()=>System.Windows.Forms.Screen.AllScreens.Any(x=>x.DeviceName==device&&MonitorHandle(x)==h));}
 list.Children.Add(Label(T("windows"),16,"#FF647A"));
 if(!preview)foreach(var proc in System.Diagnostics.Process.GetProcesses())using(proc){try{
 var h=proc.MainWindowHandle;var pid=(uint)proc.Id;var title=proc.MainWindowTitle;
 if(h!=IntPtr.Zero&&h!=handle&&pid!=self&&!String.IsNullOrWhiteSpace(title))add(title,false,h,()=>SameWindow(h,pid));}catch{}}
 add(T("more"),false,IntPtr.Zero,()=>false);page.Children.Add(new ScrollViewer{MaxHeight=380,Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});}
 DispatcherTimer delayedSave;
 void QueueSettings(){if(delayedSave==null){delayedSave=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};delayedSave.Tick+=delegate{delayedSave.Stop();if(!exiting)Save();};}delayedSave.Stop();delayedSave.Start();}
 Slider Level(string key,int max,int current,int width,int low=0){
 var s=new Slider{Width=width,Height=34,Minimum=low,Maximum=max,Value=current,SmallChange=1,LargeChange=10,IsMoveToPointEnabled=false,TickFrequency=1,IsSnapToTickEnabled=true,Focusable=true};
 System.Windows.Automation.AutomationProperties.SetName(s,T(key));
 var xml=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
 <Grid Background='Transparent'>
 <Border x:Name='focus' BorderThickness='1' CornerRadius='12' Margin='1'/>
 <Grid Margin='10,0'>
 <Border Height='6' CornerRadius='3' Background='#FF494853'/>
 <Border x:Name='fill' Background='ACCENT' HorizontalAlignment='Left' CornerRadius='3' Height='6'/>
 </Grid>
 <Track x:Name='PART_Track' VerticalAlignment='Center' Height='24'>
 <Track.Thumb><Thumb Width='20' Height='20' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'>
 <Ellipse Margin='2' Stroke='ACCENT' StrokeThickness='3' Fill='#FFF6F6FA'/>
 </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 </Track>
 </Grid>
 <ControlTemplate.Triggers>

 <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.42'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate>";
 s.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(xml.Replace("ACCENT",Hue(theme).ToString()));
 s.ApplyTemplate();var track=(System.Windows.Controls.Primitives.Track)s.Template.FindName("PART_Track",s);
 var bar=(Border)s.Template.FindName("fill",s);var thumb=track.Thumb;
 var stretch=new ScaleTransform();thumb.RenderTransform=stretch;thumb.RenderTransformOrigin=new Point(.5,.5);
 Action<double> pulse=k=>{if(!effects||light||!transitions)return;Tween(stretch,ScaleTransform.ScaleXProperty,k,140);Tween(stretch,ScaleTransform.ScaleYProperty,k,140);};
 s.FocusVisualStyle=null;thumb.Focusable=false;
 var outline=(Border)s.Template.FindName("focus",s);
 Action<bool> focus=on=>outline.BorderBrush=on?new SolidColorBrush(Hue(theme)):null;
 s.GotKeyboardFocus+=delegate{focus(InputManager.Current.MostRecentInputDevice is KeyboardDevice);};
 s.PreviewKeyDown+=delegate{focus(true);};s.LostKeyboardFocus+=delegate{focus(false);};
 Action<MouseEventArgs> seek=e=>{double x=e.GetPosition(s).X-10;s.Value=Math.Round(low+(max-low)*Math.Max(0,Math.Min(1,x/Math.Max(1,s.ActualWidth-20))));};
 s.MouseEnter+=delegate{pulse(1.17);};s.MouseLeave+=delegate{if(!s.IsMouseCaptured)pulse(1);};
 s.PreviewMouseLeftButtonDown+=(sender,e)=>{focus(false);s.Focus();focus(false);CloseHint(true);if(s.CaptureMouse()){seek(e);pulse(1.18);e.Handled=true;}};
 s.PreviewMouseMove+=(sender,e)=>{if(s.IsMouseCaptured){if(e.LeftButton==MouseButtonState.Pressed)seek(e);else s.ReleaseMouseCapture();e.Handled=true;}};
 s.PreviewMouseLeftButtonUp+=(sender,e)=>{if(s.IsMouseCaptured){seek(e);s.ReleaseMouseCapture();e.Handled=true;}};
 s.LostMouseCapture+=delegate{pulse(s.IsMouseOver?1.17:1);};
 bar.Width=(width-20)*(current-low)/(double)(max-low);
 s.ValueChanged+=delegate{bar.Width=(width-20)*(s.Value-low)/(max-low);s.ToolTip=s.Value+(max==255?"":"%");if(max!=255)QueueSettings();}; return s;}
 void MotionRow(string id,bool enabled,Action flip,int value,Action<int> set){
 var toggle=Setting(enabled?"on":"off",enabled,flip,105);
 var choices=new[]{75,100,125,150}.Select(n=>Choice(n+"%",value==n,()=>set(n),88)).ToArray();
 if(effects&&!light&&transitions)Fade(toggle,.8,.85);Line(id,toggle,choices[0],choices[1],choices[2],choices[3]);}
 void Animations(){
 Line("motion2",Setting("all",effects,()=>effects=!effects),Setting("light",light,()=>light=!light,240));
 MotionRow("tiles",tileFX,()=>tileFX=!tileFX,tileSpeed,n=>tileSpeed=n);
 MotionRow("icons",iconFX,()=>iconFX=!iconFX,iconSpeed,n=>iconSpeed=n);
 MotionRow("avatar2",chibiFX,()=>chibiFX=!chibiFX,avatarSpeed,n=>avatarSpeed=n);
 MotionRow("trans",transitions,()=>transitions=!transitions,speed,n=>speed=n);
 Line("toast",Setting(pop?"on":"off",pop,()=>pop=!pop,105));
 Line("",Btn(T("demo"),()=>{Navigate(0);motion.Enable(AnimateAvatar,true);},210));}
 void InterfaceAudio(){
 var loud=Level("uiSound",100,volume,260);var val=Label(volume+"%");
 loud.ValueChanged+=delegate{volume=(int)loud.Value;val.Text=volume+"%";};
 Line("uiSound",Setting(fx?"on":"off",fx,()=>fx=!fx,105),loud,val);
}
 void Tween(Animatable el,DependencyProperty dp,double to,int ms=170){
 el.BeginAnimation(dp,new DoubleAnimation(to,TimeSpan.FromMilliseconds(ms*100/speed)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});}
 void AnimateButton(Button b,string glyph){
 var g=new TransformGroup();var spin=new RotateTransform();var shift=new TranslateTransform();var scale=new ScaleTransform();g.Children.Add(scale);g.Children.Add(spin);g.Children.Add(shift);b.RenderTransform=g;b.RenderTransformOrigin=new Point(.5,.5);
 Func<bool> enabled=()=>effects&&!light&&((string)b.Tag=="tile"?tileFX:glyph.Length==1&&glyph[0]>=0xE000?iconFX:transitions);
 Action<double> resize=v=>{int ms=110*speed/((string)b.Tag=="tile"?tileSpeed:iconSpeed);Tween(scale,ScaleTransform.ScaleXProperty,v,ms);Tween(scale,ScaleTransform.ScaleYProperty,v,ms);};
 Action<bool> hover=over=>{if(!enabled())return;Fade(b,b.Opacity,over?1:.85);
 resize(over?1.012:1);Tween(shift,TranslateTransform.YProperty,over?(glyph=="\uE921"?1:-1):0);
 if(glyph=="\uE713")Tween(spin,RotateTransform.AngleProperty,over?26:0);
 if(glyph=="\uE8BB")((SolidColorBrush)b.Background).BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(over?Color.FromRgb(213,25,58):((SolidColorBrush)Paint("#322831")).Color,TimeSpan.FromMilliseconds(160)));};
 b.MouseEnter+=delegate{hover(true);};b.MouseLeave+=delegate{hover(false);};b.LostMouseCapture+=delegate{if(!b.IsMouseOver)hover(false);else if(enabled())resize(1);};
 b.PreviewMouseLeftButtonDown+=delegate{if(enabled())resize(.92);};b.PreviewMouseLeftButtonUp+=delegate{if(enabled())resize(1);};}
 bool firstOpen=true;
 void Fold(bool show){
 int token=++generation;double start=body.Opacity;
 var before=body.RenderTransform.Value;
 if(show&&firstOpen){start=0;firstOpen=false;}
 double target=show?1:0;body.BeginAnimation(OpacityProperty,null);body.Opacity=target;
 body.RenderTransform=Transform.Identity;
 Action finish=()=>{if(token!=generation)return;body.RenderTransform=Transform.Identity;
 if(!show&&closing){if(exiting)Close();else{Hide();page.Children.Clear();testButtons[0]=testButtons[1]=null;bars[0]=bars[1]=null;hudDemo=null;}}};
 if(!effects||light||!(tileFX||iconFX||transitions)||Math.Abs(start-target)<.001){finish();return;}
 var duration=TimeSpan.FromMilliseconds((show?23500:20000)*Math.Max(.43,Math.Sqrt(Math.Abs(target-start)))/speed);
 var ease=new SineEase{EasingMode=EasingMode.EaseInOut};
 var scale=new ScaleTransform();body.RenderTransformOrigin=new Point(.5,.5);body.RenderTransform=scale;
 double sx=show&&start<=.001?.73:before.M11,sy=show&&start<=.001?.61:before.M22;
 scale.ScaleX=show?1:.73;scale.ScaleY=show?1:.61;
 scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(sx,scale.ScaleX,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
 scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(sy,scale.ScaleY,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop});
 var fade=new DoubleAnimation(start,target,duration){EasingFunction=ease,FillBehavior=FillBehavior.Stop};
 fade.Completed+=delegate{finish();};body.BeginAnimation(OpacityProperty,fade);} int nav;
 void Navigate(int dest){if(tab==8&&dest!=8&&requested!=""){r.ClearSource();requested="";}
 if(exiting||closing)return;
 ++nav;
 var current=tab==0?(FrameworkElement)mainPanel:drawer;
 current.BeginAnimation(OpacityProperty,null);current.Opacity=1;current.RenderTransform=Transform.Identity;
 tab=dest;editing=-1;warning="";
 BuildPage();Position();toolsRow.Visibility=r.Active&&tab==0?Visibility.Visible:Visibility.Collapsed;
 var next=tab==0?(FrameworkElement)mainPanel:drawer;
 next.BeginAnimation(OpacityProperty,null);next.Opacity=1;next.RenderTransform=Transform.Identity;layout.UpdateLayout();
 if(effects&&!light&&transitions){var slide=new TranslateTransform(0,10);next.RenderTransform=slide;Tween(slide,TranslateTransform.YProperty,0);Fade(next,.35,1);}}

 int lastSwitch=-1;Border[] bars=new Border[2];TextBlock micGlyph;GradientStop fillStart,fillEnd;
 UIElement MicIcon(){
 micGlyph=Label("\uE720",25);micGlyph.FontFamily=new FontFamily("Segoe MDL2 Assets");
 fillStart=new GradientStop(Colors.White,1);fillEnd=new GradientStop(Colors.Crimson,1);
 var g=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};g.GradientStops.Add(fillStart);g.GradientStops.Add(fillEnd);micGlyph.Resources["meter"]=g;return micGlyph;}
 DispatcherTimer routeWatch,probeTimer;
 SoundInput probe;System.Media.SoundPlayer probePlayer;MemoryStream clip;int probeIndex;
 void StopProbe(){
 if(probeTimer!=null){probeTimer.Stop();probeTimer=null;}
 if(probe!=null){probe.Dispose();probe=null;}
 if(probePlayer!=null){probePlayer.Stop();probePlayer.Dispose();probePlayer=null;}
 if(clip!=null){clip.Dispose();clip=null;}
 if(testButtons[probeIndex]!=null)testButtons[probeIndex].Content=T("shortTest");
 if(bars[probeIndex]!=null){bars[probeIndex].BeginAnimation(WidthProperty,null);bars[probeIndex].Width=0;}}
 readonly Button[] testButtons=new Button[2];
 void StopDevices(){if(routeWatch!=null){routeWatch.Stop();routeWatch=null;}StopProbe();}
 void Probe(bool mic,TextBlock note){
 int i=mic?1:0;bool cancel=probeTimer!=null&&i==probeIndex;StopProbe();
 if(cancel||preview||r.Active||r.Busy||closing||tuning)return;
 var id=SoundInput.Route(q,mic);if(id==null)return;probeIndex=i;
 try{
 #if SYNTHETIC_UI
 probe=new SoundInput(mic,true,id);
 #else
 probe=new SoundInput(mic,false,id);
 #endif
 clip=new MemoryStream();var w=new BinaryWriter(clip);
 w.Write(0x46464952);w.Write(36+288000);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
 w.Write((short)1);w.Write((short)2);w.Write(48000);w.Write(192000);w.Write((short)4);w.Write((short)16);w.Write(0x61746164);w.Write(288000);
 var block=new short[1920];int n=0;
 testButtons[i].Content=T("shortStop");
 probeTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
 probeTimer.Tick+=delegate{
 try{if(closing||tab!=1||r.Active||r.Busy||SoundInput.Route(q,mic)!=id){StopProbe();return;}
 if(n<75){Array.Clear(block,0,block.Length);
 #if SYNTHETIC_UI
 int tone=mic?880:440;
 #else
 probe.Poll(false);int tone=0;
 #endif
 int peak=probe.Mix(block,mic?q.MicGain:q.SystemGain,tone);bars[i].Width=MeterWidth*Meter(peak);
 foreach(var v in block)w.Write((short)(v/3));n++;return;}
 if(n++==75){probe.Dispose();probe=null;bars[i].Width=0;clip.Position=0;
 #if !SYNTHETIC_UI
 probePlayer=new System.Media.SoundPlayer(clip);probePlayer.Play();
 #endif
 }
 if(n>160)StopProbe();
 }catch{StopProbe();note.Text=T("badRoute");note.Visibility=Visibility.Visible;}};
 probeTimer.Start();
 }catch{StopProbe();note.Text=T("badRoute");note.Visibility=Visibility.Visible;}}
 static bool Available(System.Collections.Generic.Dictionary<string,string> map,string id){return map.ContainsKey(id);}
 static ControlTemplate AudioTemplate(string type,string body){
 return (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='"+type+"'>"+body+"</ControlTemplate>");}
 static readonly ControlTemplate DevicePopup=AudioTemplate("ContextMenu",@"
 <Border Background='#14151B' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='15' Padding='6' SnapsToDevicePixels='True'>
 <ScrollViewer Focusable='False' VerticalScrollBarVisibility='Hidden' HorizontalScrollBarVisibility='Disabled' CanContentScroll='False'>
 <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
 </ScrollViewer></Border>");
 static readonly ControlTemplate DeviceItem=AudioTemplate("MenuItem",@"
 <Border Name='surface' CornerRadius='9' BorderThickness='1' Margin='0,1' Padding='10,9' Background='Transparent' BorderBrush='Transparent' MinHeight='40'>
 <DockPanel>
 <Grid Width='16' Height='16' Margin='0,0,10,0' VerticalAlignment='Center'>
 <Ellipse Stroke='#707381' StrokeThickness='1.3'/>
 <Ellipse Name='dot' Fill='{TemplateBinding BorderBrush}' Visibility='Hidden'/>
 <Path Name='mark' Data='M 4,8 L 7,11 12,5' Stroke='#101014' StrokeThickness='2' StrokeLineJoin='Round' Visibility='Hidden'/>
 </Grid>
 <TextBlock Text='{TemplateBinding Header}' TextWrapping='Wrap' FontFamily='Segoe UI' FontSize='14' Foreground='#F6F6FC' VerticalAlignment='Center'/>
 </DockPanel></Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsChecked' Value='True'>
 <Setter TargetName='dot' Property='Visibility' Value='Visible'/><Setter TargetName='mark' Property='Visibility' Value='Visible'/>
 <Setter TargetName='surface' Property='Background' Value='{Binding Background,RelativeSource={RelativeSource TemplatedParent}}'/>
 </Trigger>
 <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='surface' Property='Background' Value='{Binding Foreground,RelativeSource={RelativeSource TemplatedParent}}'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='{Binding BorderBrush,RelativeSource={RelativeSource TemplatedParent}}'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='surface' Property='Opacity' Value='0.53'/><Setter TargetName='surface' Property='Background' Value='Transparent'/></Trigger>
 </ControlTemplate.Triggers>");
 ContextMenu DeviceMenu(Button pick){
 var menu=new ContextMenu{Template=DevicePopup,PlacementTarget=pick,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,
 VerticalOffset=4,Width=Math.Min(358,SystemParameters.WorkArea.Width-20),MaxHeight=310,HasDropShadow=false,UseLayoutRounding=true,
 Background=Brushes.Transparent,BorderBrush=Paint("#65"+accents[theme]),FocusVisualStyle=null};
 menu.Opened+=delegate{var entries=menu.Items.OfType<MenuItem>().Where(m=>m.IsEnabled);var current=entries.FirstOrDefault(m=>m.IsChecked)??entries.FirstOrDefault();if(current!=null){current.Focus();current.BringIntoView();}};
 menu.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs a){
 if(a.Key==System.Windows.Input.Key.Escape){a.Handled=true;menu.IsOpen=false;pick.Focus();}};
 pick.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs a){if(a.Key==System.Windows.Input.Key.Down||a.Key==System.Windows.Input.Key.F4){a.Handled=true;menu.IsOpen=true;}};
 pick.Unloaded+=delegate{menu.IsOpen=false;};
 return menu;}
 MenuItem DeviceOption(string label,bool chosen,bool available){
 var accent=accents[theme];var entry=new MenuItem{Template=DeviceItem,Header=label,IsChecked=chosen,IsEnabled=available,FocusVisualStyle=null,
 BorderBrush=Paint("#"+accent),Background=Paint("#29"+accent),Foreground=Paint("#48"+accent),HorizontalContentAlignment=HorizontalAlignment.Stretch};
 System.Windows.Automation.AutomationProperties.SetName(entry,label+(chosen?" · "+T("routeSelected"):""));
 return entry;}
 const int MeterWidth=112;
 void DeviceRow(bool mic,StackPanel row){
 int i=mic?1:0;
 var pick=Btn("",()=>{},300);var menu=DeviceMenu(pick);pick.Resources["RouteMenu"]=menu;
 pick.Click+=delegate{menu.IsOpen=true;};
 var note=Label("",12,"#FF9CA8");note.Width=168;note.Visibility=Visibility.Collapsed;note.HorizontalAlignment=HorizontalAlignment.Left;note.Margin=new Thickness(12,0,0,0);note.TextTrimming=TextTrimming.CharacterEllipsis;
 var test=testButtons[i]=Btn(T("shortTest"),()=>{note.Visibility=Visibility.Collapsed;Probe(mic,note);},70);
 test.ToolTip=T("tryAudio")+" · "+T(mic?"mic":"sound")+"\n"+T("device");System.Windows.Automation.AutomationProperties.SetName(test,T("tryAudio")+" "+T(mic?"mic":"sound"));string fingerprint=null;
 Action check=delegate{
 if(menu.IsOpen)return;
 var id=mic?q.InputId:q.OutputId;
 System.Collections.Generic.Dictionary<string,string> map;
 try{map=preview?new System.Collections.Generic.Dictionary<string,string>{{"",T("winDefault")}}:SoundInput.List(mic);}catch{map=new System.Collections.Generic.Dictionary<string,string>();}
 bool ok=Available(map,id);
 pick.IsEnabled=!r.Active&&!r.Busy;
 test.IsEnabled=!tuning&&ok&&pick.IsEnabled&&!preview&&SoundInput.Route(q,mic)!=null;
 var version=id+"|"+String.Join("|",map.Select(k=>k.Key+"="+k.Value));
 if(version==fingerprint)return;if(fingerprint!=null&&probeIndex==i)StopProbe();fingerprint=version;
 if(!ok&&probeIndex==i)StopProbe();
 note.Visibility=Visibility.Collapsed;
 var selected=id==""?T("winDefault")+(ok?" · "+map[id]:""):ok?map[id]:T("missingRoute");
 var text=Label("▾  "+(ok?map[id]:T("shortMissing")),13,ok?"#F8F9FC":"#FF9CA8");text.TextWrapping=TextWrapping.NoWrap;text.Width=268;text.TextTrimming=TextTrimming.CharacterEllipsis;pick.Content=text;pick.ToolTip=T(mic?"mic":"sound")+" · "+selected+(ok?"":"\n"+T("badRoute"))+(id==""?"":"\n"+id);ToolTipService.SetShowOnDisabled(pick,true);
 System.Windows.Automation.AutomationProperties.SetName(pick,T(mic?"mic":"sound")+" "+selected);
 menu.Items.Clear();if(!ok&&id!="")menu.Items.Add(DeviceOption(T("missingRoute"),true,false));
 foreach(var item in new[]{""}.Concat(map.Keys.Where(k=>k!=""))){
 var key=item;var label=key==""?T("winDefault"):map[key];
 var entry=DeviceOption(label,id==key,map.ContainsKey(key));
 entry.Click+=delegate{if(r.Active||r.Busy)return;StopProbe();if(mic)q.InputId=key;else q.OutputId=key;RouteChanged();};menu.Items.Add(entry);}
 };
 check();if(routeWatch==null){routeWatch=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};if(!preview&&!closing)routeWatch.Start();}
 routeWatch.Tick+=delegate{check();};
 var tools=Row(pick,test,note);var section=new StackPanel{Children={row,tools}};page.Children.Add(Box(section,4));}
 void MixerLine(bool mic){
 var on=mic?q.Mic:q.SystemAudio;int i=mic?1:0;
 var toggle=Btn("",()=>{if(r.Active||r.Busy)return;if(mic)q.Mic=!q.Mic;else q.SystemAudio=!q.SystemAudio;lastSwitch=i;RouteChanged();lastSwitch=-1;},184);
 var knob=new Border{CornerRadius=new CornerRadius(7),Width=14,Height=14,Background=Brushes.White,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(3,0,0,0)};
 var trackKnob=new Border{CornerRadius=new CornerRadius(10),Width=36,Height=20,Child=knob,Background=on?Paint("#B61536"):Paint("#584F5A")};
 var tx=new TranslateTransform(on?16:0,0);knob.RenderTransform=tx;
 if(lastSwitch==i&&effects&&!light&&transitions)tx.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(on?0:16,on?16:0,TimeSpan.FromMilliseconds(17000/speed)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
 var name=Label(T(mic?"mic":"sound"));name.Width=127;toggle.Content=Row(trackKnob,name);toggle.ToolTip=name.Text;
 toggle.IsEnabled=!r.Active&&!r.Busy;
 var slider=Level(mic?"mic":"sound",150,mic?q.MicGain:q.SystemGain,164);slider.IsEnabled=on;
 var value=Label(slider.Value+"%");value.Width=43;
 slider.ValueChanged+=delegate{int v=(int)slider.Value;value.Text=v+"%";if(mic)q.MicGain=v;else q.SystemGain=v;r.Gains(q.SystemGain,q.MicGain);};
 
 bars[i]=new Border{CornerRadius=new CornerRadius(3),Width=0,Height=6,HorizontalAlignment=HorizontalAlignment.Left,Background=Paint("#FF647A")};
 var track=new Border{Width=MeterWidth,Margin=new Thickness(2,0,6,0),Height=6,CornerRadius=new CornerRadius(3),Background=Paint("#554E4755"),Child=bars[i]};
 DeviceRow(mic,Row(toggle,slider,value,track));}
 static double Meter(int p){return p<=0?0:Math.Max(0,Math.Min(1,1+20*Math.Log10(p/32768.0)/60));}
 int ticks;
 Brush hudAccent;
 string hudLast;


}




partial class Orion{
 bool ringPage,pickRing;
 string[] routes={"",""};
 Quality ringQuality;
 Quality PageQuality{get{return ringPage&&ringQuality!=null?ringQuality:q;}}
 Quality Effective(bool replay){
 var result=q.Clone();if(replay&&ringQuality!=null){
 result.Height=ringQuality.Height;result.Fps=ringQuality.Fps;result.Mbps=ringQuality.Mbps;result.Gpu=ringQuality.Gpu;}return result;}
 string RingVideo(){return ringQuality==null?"":String.Join(",",ringQuality.Height,ringQuality.Fps,ringQuality.Mbps,ringQuality.Gpu?1:0);}
 void LoadProfiles(string[] a){
 if(a.Length<28)return;
 routes[0]=a[24];routes[1]=a[25];
 Recorder.ReplayDestination=ValidFolder(a[27])?a[27]:"";
 if(a[26]=="")return;
 try{var n=a[26].Split(',').Select(int.Parse).ToArray();
 var profile=new Quality{Height=n[0],Fps=n[1],Mbps=n[2],Gpu=n[3]==1};if(profile.Valid())ringQuality=profile;}catch{}}
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern bool EnumDisplayDevices(string name,uint index,IntPtr info,uint flags);
 static string DisplayKey(System.Windows.Forms.Screen sc){
 var mem=System.Runtime.InteropServices.Marshal.AllocHGlobal(840);
 try{System.Runtime.InteropServices.Marshal.WriteInt32(mem,840);
 if(EnumDisplayDevices(sc.DeviceName,0,mem,1)){
 var path=System.Runtime.InteropServices.Marshal.PtrToStringUni(IntPtr.Add(mem,328),128).TrimEnd('\0');
 if(path!="")return "M:"+path;}
 return "H:"+MonitorHandle(sc).ToInt64()+":"+sc.DeviceName;}
 finally{System.Runtime.InteropServices.Marshal.FreeHGlobal(mem);}}
 static string WindowKey(IntPtr h){
 try{uint pid;if(GetWindowThreadProcessId(h,out pid)==0)return "";
 using(var p=System.Diagnostics.Process.GetProcessById((int)pid))return "W:"+h.ToInt64()+":"+pid+":"+p.StartTime.ToUniversalTime().Ticks;}catch{return "";}}
 static IntPtr ResolveRoute(string key){
 try{if(key.StartsWith("W:")){var h=new IntPtr(long.Parse(key.Split(':')[1]));return WindowKey(h)==key?h:IntPtr.Zero;}
 if(key.StartsWith("M:")||key.StartsWith("H:")){
 var hits=System.Windows.Forms.Screen.AllScreens.Where(x=>DisplayKey(x)==key).ToArray();
 if(hits.Length==1)return MonitorHandle(hits[0]);}}catch{}return IntPtr.Zero;}
 void CommitRoute(string key){
 routes[pickRing?1:0]=key;r.CommitSelection(pickRing);Save();}
 string RouteName(bool replay){
 int i=replay?1:0;var k=routes[i];var current=r.SelectionName(replay);
 if(k=="")return T("noSource");
 if(k=="picker")return current==""?T("again"):current;
 var h=ResolveRoute(k);if(h==IntPtr.Zero)return T("again");
 if(current!="")return current;
 if(k.StartsWith("W:"))return T("windows")+" · "+k.Split(':')[2];
 var list=System.Windows.Forms.Screen.AllScreens;return T("display")+" "+(1+Array.FindIndex(list,x=>MonitorHandle(x)==h));}
 bool PrepareRoute(bool replay){
 var k=routes[replay?1:0];if(k=="picker")return r.UseSelection(replay);
 var h=ResolveRoute(k);if(h==IntPtr.Zero||!r.Target(h,!k.StartsWith("W:")))return false;
 r.CommitSelection(replay);return r.UseSelection(replay);}
 bool CanJoin(){
 if(routes[0]!=""&&(routes[0]=="picker"||routes[0]!=routes[1]))return false;
 return ringQuality==null||ringQuality.Height==q.Height&&ringQuality.Fps==q.Fps&&ringQuality.Mbps==q.Mbps&&ringQuality.Gpu==q.Gpu;}
 void FolderRow(){
 var path=Label(Recorder.ReplayFolder,12);path.Width=224;path.TextWrapping=TextWrapping.NoWrap;path.TextTrimming=TextTrimming.CharacterEllipsis;path.ToolTip=path.Text;
 var choose=Btn(T("chooseFolder"),()=>{systemDialog=true;try{using(var dlg=new System.Windows.Forms.FolderBrowserDialog{SelectedPath=Recorder.ReplayFolder,Description=T("localOnly")}){
 if(dlg.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;if(!ValidFolder(dlg.SelectedPath)){caption.Text=T("localOnly");return;}
 Recorder.ReplayDestination=dlg.SelectedPath;Save();BuildPage();}}finally{Activate();systemDialog=false;}},190);
 var reset=Btn("×",()=>{Recorder.ReplayDestination="";Save();BuildPage();},48);
 reset.IsEnabled=choose.IsEnabled=!preview&&!r.Active&&!r.Busy&&!r.Saving;Line("clipsDir",choose,path,reset);}
}

partial class Orion{
 bool tuning,showReport,clipFailed;Quality candidate;bool candidateFor;
 string tuneMessage="",lastCheck="";
 void FullRow(string key,string note,int destination){
 var b=Btn(T(key),()=>{if(destination==17)folderParent=tab;Navigate(destination);},552);b.Tag=key;b.Height=48;
 var left=Label(T(key),16);left.FontWeight=FontWeights.SemiBold;left.Width=217;
 var right=Label(note,14,"#DACFD5");right.Width=265;right.MaxHeight=36;right.TextTrimming=TextTrimming.CharacterEllipsis;right.TextAlignment=TextAlignment.Right;
 var arrow=Label("›",24,"#FF647A");arrow.Width=30;arrow.TextAlignment=TextAlignment.Right;
 b.Content=Row(left,right,arrow);b.ToolTip=T(key)+" · "+note;
 System.Windows.Automation.AutomationProperties.SetName(b,(string)b.ToolTip);
 page.Children.Add(b);}
 void ClearHeader(){
 CloseHint(true);if(headerClose==null||!(headerClose.Parent is Panel))return;
 var strip=(Panel)headerClose.Parent;
 foreach(var b in strip.Children.OfType<Button>()){
 if(b.IsMouseCaptured)b.ReleaseMouseCapture();
 if(b.IsKeyboardFocusWithin&&IsActive)Keyboard.Focus(layout);
 b.BeginAnimation(OpacityProperty,null);b.Opacity=.85;
 var group=b.RenderTransform as TransformGroup;if(group==null)continue;
 foreach(var t in group.Children){
 if(t is ScaleTransform){t.BeginAnimation(ScaleTransform.ScaleXProperty,null);t.BeginAnimation(ScaleTransform.ScaleYProperty,null);}
 if(t is TranslateTransform)t.BeginAnimation(TranslateTransform.YProperty,null);
 if(t is RotateTransform)t.BeginAnimation(RotateTransform.AngleProperty,null);}
 var bg=b.Background as SolidColorBrush;if(bg!=null&&!bg.IsFrozen)bg.BeginAnimation(SolidColorBrush.ColorProperty,null);
 }}
 void ProfileActions(){
 bool idle=!preview&&!r.Active&&!r.Saving&&!r.Busy&&!tuning;
 bool problem=!String.IsNullOrEmpty(r.Problem)&&ringPage==r.LastReplay&&!r.Active&&r.State!="ready";
 if(problem){var error=Label(T(r.Problem)+"   ·   "+r.Stage+(r.Detail==""?"":"   0x"+r.Detail),14,"#FF7F90");error.Width=540;page.Children.Add(error);}
 var tune=Btn(T(tuning?"checking":"tune"),FindQuality,220,true);tune.IsEnabled=idle;tune.ToolTip=T("testInfo");
 var details=Btn(T("diagMore"),()=>{showReport=!showReport;BuildPage();},150);details.IsEnabled=!preview;
 var retry=Btn(T("retryNow"),()=>Start(ringPage),155);retry.IsEnabled=idle&&problem;
 var copy=Btn(T(clipFailed?"copyFail":"diagCopy"),()=>{try{Clipboard.SetText(Report());clipFailed=false;}catch{clipFailed=true;}BuildPage();},244);copy.IsEnabled=!preview;
 page.Children.Add(problem?Row(retry,tune,details):Row(tune,details));
 if(showReport){var txt=Label(Report(),13);txt.Width=540;txt.TextWrapping=TextWrapping.Wrap;page.Children.Add(txt);page.Children.Add(copy);}
 if(tuneMessage!=""){var note=Label(T(tuneMessage),13);note.Width=540;page.Children.Add(note);}
 if(candidate!=null&&candidateFor==ringPage&&!tuning){
 var c=candidate;var apply=Btn(T("applyProbe"),()=>{if(tuning||r.Active||r.Saving||r.Busy)return;
 if(ringPage)ringQuality=c.Clone();else{q.Height=c.Height;q.Fps=c.Fps;q.Gpu=c.Gpu;q.Mbps=c.Mbps;}
 candidate=null;tuneMessage="";Save();BuildPage();},162,true);apply.IsEnabled=idle;
 page.Children.Add(Row(Label(c.Height+"p · "+c.Fps+" FPS · "+c.Mbps+" Mbps · "+T(c.Gpu?"auto":"soft"),14),apply));}}
 string Report(){return (String.IsNullOrWhiteSpace(r.Diagnostic)?T("noLog"):r.Diagnostic)+"\n"+lastCheck;}
 async void FindQuality(){
 if(preview||r.Active||r.Busy||r.Saving||tuning)return;StopProbe();tuning=true;candidateFor=ringPage;candidate=null;lastCheck="";tuneMessage="testInfo";BuildPage();Update();
 try{bool fallback=r.LastReplay==ringPage&&(r.Problem=="gpuError"||r.Problem=="encode"||r.Problem=="failed"||r.Problem=="noFrames");
 foreach(int i in fallback?new[]{3,4}:new[]{0,1,2,3,4}){
 var c=Effective(candidateFor);c.Height=new[]{1440,1080,720,720,720}[i];c.Fps=i<2?60:i==4?15:30;c.Gpu=i<3;c.Mbps=new[]{32,16,8,8,4}[i];
 var result=await System.Threading.Tasks.Task.Run(()=>Recorder.Evaluate(c,candidateFor));
 lastCheck+=c.Height+"p"+c.Fps+(c.Gpu?" MF auto ":" MF software ")+(result==""?"FAIL":result)+"\n";
 if(result!=""&&!result.StartsWith("FAIL")){candidate=c;break;}if(exiting||closing||!RecordingPage)break;}
 tuneMessage=candidate==null?"noProfile":"proposal";
 }catch{tuneMessage="noProfile";}finally{tuning=false;if(!exiting){if(!closing&&RecordingPage)BuildPage();Update();}}}
}











