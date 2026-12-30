using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
using System.Windows.Input;

[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("0.2.0 Alpha")]
partial class Orion:Window {
 internal static void RunApp(int command){var app=new Application();var w=new Orion();if(command==6){w.closing=true;app.MainWindow=w;new WindowInteropHelper(w).EnsureHandle();w.SetupFeed();app.Run();return;}if(command==1||command==5)w.ContentRendered+=delegate{if(command==0)return;int start=command;command=0;if(!w.systemDialog&&!w.r.Requesting)w.Start(start==5);};app.Run(w);}
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 IntPtr handle;
 F.NotifyIcon tray=new F.NotifyIcon();
 System.Drawing.Icon baseIcon,ringIcon,recordIcon,combinedIcon;
 static System.Drawing.Icon TrayResource(int state){
 var size=F.SystemInformation.SmallIconSize;
 using(var stream=typeof(Orion).Assembly.GetManifestResourceStream("Tray"+state+".ico"))
 using(var icon=new System.Drawing.Icon(stream,size))return (System.Drawing.Icon)icon.Clone();}
 System.Drawing.Icon CurrentIcon(){return r.Recording?(r.Replay?combinedIcon:recordIcon):(r.Replay?ringIcon:baseIcon);}


 Recorder r=new Recorder();Quality q=new Quality();
 bool effects=true,english,preview=AppDomain.CurrentDomain.FriendlyName.StartsWith("Preview"),exiting,closing,avatar=true,compact;
 int monitor,tab,editing=-1;bool follow=true;string pinned="",currentDisplay="",hudDevice="";
 Func<System.Drawing.Point> pointer=()=>F.Cursor.Position;
 void Locate(){currentDisplay=F.Screen.FromPoint(pointer()).DeviceName;}
 static int DisplayIndex(F.Screen[] all,string name,int fallback){
 int i=Array.FindIndex(all,s=>s.DeviceName==name);if(i>=0)return i;
 if(name==""&&fallback>=0&&fallback<all.Length)return fallback;
 return Math.Max(0,Array.FindIndex(all,s=>s.Primary));}
 void SelectPanel(int i){var all=F.Screen.AllScreens;monitor=i%all.Length;pinned=all[monitor].DeviceName;follow=false;}
 string pref,dir=AppDomain.CurrentDomain.BaseDirectory,warning="";
 int[] mods={3,3,3,3,3,3},keys={79,82,80,88,83,66},ids=new int[6];
 string[] actions={"keys","start","pause","stop","save","enable"};
 Grid layout=new Grid();StackPanel body=new StackPanel(),page;
 Border drawer;
 DispatcherTimer timer=new DispatcherTimer(),badgeTimer=new DispatcherTimer();
 TextBlock status,source,clock,buffer,space,format,badgeText,caption;
 Button safety,record,stop,replay,pause,save,halt,quick;
 Window badge;AvatarMotion motion;
 System.Collections.Generic.Dictionary<string,string[]> words=new System.Collections.Generic.Dictionary<string,string[]>();
 int locale;
 int LanguageIndex{get{return !english?0:Math.Max(1,locale);}}
 readonly string[] languages={"Русский","English","Español","Українська"};
 void Languages(){for(int i=0;i<languages.Length;i++){int n=i;Line("",Choice(languages[n],LanguageIndex==n,()=>{locale=n;english=n!=0;},300));}}
 bool Subpage{get{return tab==18||tab==5||tab==6||tab>=9&&tab<=13;}}
 bool RecordingPage{get{return tab==4||tab>=14&&tab<=17;}}
 bool Narrow{get{return tab!=0&&tab!=2&&tab!=3&&tab!=9;}}
 int SourceParent{get{return pickRing?15:14;}}
 string ToggleTitle(string key,bool on){return (key=="on"||key=="off"?"":T(key)+"   ·   ")+T(on?"on":"off");}
 Button headerClose;
 void BackPage(){int parent=tab==11?13:tab==8?7:tab==7?(intent==0?SourceParent:0):tab==16?(ringPage?15:14):tab==17?folderParent:tab==14||tab==15?4:Subpage?1:0;Navigate(parent);}
 void HeaderClose(){if(RecordingPage||tab==7||tab==8||tab==1||Subpage)BackPage();else HidePanel(false);}
 bool launchFailed;
 int startupPackage=-2;
 string StartupLink{get{
 #if SYNTHETIC_UI
 return Path.Combine(pref,"TestStartup.lnk");
 #else
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Orion Recorder (tray).lnk");
 #endif
 }}
 static object InvokeLink(object source,string member,System.Reflection.BindingFlags flags,params object[] args){
 return source.GetType().InvokeMember(member,flags,null,source,args);}
 int StartupState(bool toggle){
 if(preview||Recorder.Packaged)return -1;
 object shell=null,link=null;
 try{var file=StartupLink;bool exists=File.Exists(file);if(!exists&&!toggle)return 0;
 shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 var get=System.Reflection.BindingFlags.GetProperty;var set=System.Reflection.BindingFlags.SetProperty;var method=System.Reflection.BindingFlags.InvokeMethod;
 link=InvokeLink(shell,"CreateShortcut",method,file);
 var exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 if(exists){
 if(!String.Equals((string)InvokeLink(link,"TargetPath",get),exe,StringComparison.OrdinalIgnoreCase)||(string)InvokeLink(link,"Arguments",get)!="--tray")return -1;
 if(!toggle)return 1;File.Delete(file);return 0;}
 InvokeLink(link,"TargetPath",set,exe);InvokeLink(link,"Arguments",set,"--tray");InvokeLink(link,"WorkingDirectory",set,dir);
 InvokeLink(link,"Save",method);return File.Exists(file)?1:-1;
 }catch{return -1;}finally{if(link!=null)Marshal.ReleaseComObject(link);if(shell!=null)Marshal.ReleaseComObject(shell);}}
 void StartupRow(){
 int state=Recorder.Packaged?startupPackage:StartupState(false);
 var b=Btn(T(state<0?"unavailableStart":state==1?"on":"off"),async ()=>{if(Recorder.Packaged){startupPackage=-3;BuildPage();startupPackage=await Recorder.Startup(true);launchFailed=startupPackage<0;}else launchFailed=StartupState(true)<0;if(!exiting&&tab==1)BuildPage();},140,state==1);
 b.IsEnabled=state>=0;var note=Label(T(preview?"mockfoot":launchFailed||state<0?"startupFail":"trayStart"),12);note.Width=395;
 Line("startup",b,note);if(Recorder.Packaged&&startupPackage==-2&&!loadingStartup)ReadStartup();}
 bool loadingStartup;async void ReadStartup(){loadingStartup=true;startupPackage=await Recorder.Startup(false);loadingStartup=false;if(tab==1&&!closing&&!exiting)BuildPage();}
 void CustomColors(){
 var sample=Label(T("custom"),18);var block=Box(sample,14);block.Width=330;
 var sliders=new Slider[3];var values=new TextBlock[3];var c=Hue(6);int[] channel={c.R,c.G,c.B};
 string draft=accents[6];
 Action refresh=()=>{var rgb=Color.FromRgb((byte)sliders[0].Value,(byte)sliders[1].Value,(byte)sliders[2].Value);
 draft=rgb.ToString().Substring(3);for(int n=0;n<3;n++)values[n].Text=sliders[n].Value.ToString("0");
 block.Background=new SolidColorBrush(Color.FromRgb((byte)(12+rgb.R/7),(byte)(12+rgb.G/7),(byte)(17+rgb.B/7)));
 block.BorderBrush=sample.Foreground=new SolidColorBrush(rgb);block.BorderThickness=new Thickness(2);sample.Text=T("custom")+"  #"+draft;};
 Line("demo",block);
 for(int j=0;j<3;j++){var id=new[]{"redC","greenC","blueC"}[j];sliders[j]=Level(id,255,channel[j],350);values[j]=Label("");Line(id,sliders[j],values[j]);}
 var apply=Choice(T("applyKey"),true,()=>{accents[6]=draft;theme=6;},180);
 Action update=()=>{refresh();apply.IsEnabled=sliders.Max(s=>s.Value)>=150;};
 foreach(var slider in sliders)slider.ValueChanged+=delegate{update();};update();
 Line("",apply,Choice(T("resetKey"),false,()=>{accents[6]="DC74FF";theme=0;},180));
 page.Children.Add(Label(T("contrast"),12));}
 string PresetTitle(int n){return T(n==0?"softFx":n==1?"glassFx":n==2?"dustFx":"cue"+n);}
 void Presets(){
 InterfaceAudio();var face=new System.Windows.Controls.Image{Source=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(dir+"Orion.ico")),Width=68,Height=68};
 var demo=Btn(T("clickMe"),()=>{ClickFx(0,true);if(effects&&!light&&transitions){var pulse=new ScaleTransform();face.RenderTransformOrigin=new Point(.5,.5);face.RenderTransform=pulse;
 foreach(var dp in new[]{ScaleTransform.ScaleXProperty,ScaleTransform.ScaleYProperty})pulse.BeginAnimation(dp,new DoubleAnimation(.82,1,TimeSpan.FromMilliseconds(190)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});}},548,true);
 demo.Tag="sound";demo.Height=104;demo.Content=Row(face,Label("  "+T("clickMe"),22));demo.IsEnabled=!r.Active&&!r.Busy&&volume>0;
 page.Children.Add(demo);page.Children.Add(Label(T("paletteFx"),15));
 var list=new WrapPanel{Width=564};for(int i=0;i<13;i++){
 int n=i;var b=Btn(PresetTitle(n),()=>{preset=n;Save();BuildPage();ClickFx(0,true);},181,n==preset);b.Tag="sound";list.Children.Add(b);}page.Children.Add(list);} string T(string id){string[] row;return words.TryGetValue(id,out row)?row[Math.Min(row.Length-1,LanguageIndex)]:id;}
   Brush Paint(string hex){return Tint(hex);}
 TextBlock Label(string s,int size=13,string color="#F8F9FC"){
 return new TextBlock{Text=s,FontFamily=new FontFamily(size>=16?"Bahnschrift, Segoe UI":"Segoe UI"),Foreground=Paint(color),FontSize=size,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4)};}
 Border Glass(UIElement child){
 return new Border{CornerRadius=new CornerRadius(21),BorderThickness=new Thickness(1),BorderBrush=Paint("#505E6876"),Background=Paint("#F01C1F25"),Padding=new Thickness(14),Child=child};}
 void Fade(UIElement el,double from,double to,Action end=null){
 el.BeginAnimation(OpacityProperty,null);el.Opacity=to;
 if(!effects||light){if(end!=null)end();return;}
 var anim=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(17500/speed)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},FillBehavior=FillBehavior.Stop};
 if(end!=null)anim.Completed+=delegate{end();};
 el.BeginAnimation(OpacityProperty,anim);}
 Button MakeButton(string glyph,string hint,Action act){
 var b=new Button{Content=glyph,ToolTip=hint,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=17,Width=36,Height=36,Foreground=Brushes.White,Background=Paint("#322831"),Margin=new Thickness(3),Cursor=Cursors.Hand,Opacity=.85};
 var border=new FrameworkElementFactory(typeof(Border));
 border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));
 border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
 var cp=new FrameworkElementFactory(typeof(ContentPresenter));
 cp.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);cp.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
 border.AppendChild(cp);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
 var ring=new FrameworkElementFactory(typeof(Border));ring.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));ring.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Hue(theme)));ring.SetValue(Border.BorderThicknessProperty,new Thickness(2));var style=new Style(typeof(Control));style.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(Control)){VisualTree=ring}));b.FocusVisualStyle=style;
 System.Windows.Automation.AutomationProperties.SetName(b,hint);AnimateButton(b,glyph);ToolTipService.SetInitialShowDelay(b,440);b.GotKeyboardFocus+=delegate{if(!b.IsMouseOver||InputManager.Current.MostRecentInputDevice is KeyboardDevice)OpenHint(b,true);};b.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape&&hintOwner==b)CloseHint(true);};
 b.Click+=delegate{if((string)b.Tag!="sound")ClickFx();act();};return b;}
 StackPanel Row(params UIElement[] children){
 var row=new StackPanel{Orientation=Orientation.Horizontal};foreach(var c in children)row.Children.Add(c);return row;}

 Border Box(UIElement child,int pad=16){
 return new Border{Child=child,Background=Paint("#F4111016"),Padding=new Thickness(pad),Margin=new Thickness(5),CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),BorderBrush=Paint("#805D3847")};}
 Button Btn(string text,Action click,int w=128,bool red=false){
 var b=MakeButton(text,text,click);b.FontFamily=new FontFamily("Segoe UI");b.FontSize=14;b.Width=w;b.Height=36;b.Background=Paint(red?"#B61536":"#37242F");return b;}
 Button Tile(string glyph,string id,int key,Action click){
 var b=Btn("",click,full?231:210);b.Height=full?191:137;b.Margin=new Thickness(5);b.ToolTip=T(id);
 var stack=new StackPanel();var icon=Label(glyph,full?42:28,"#FF647A");icon.FontFamily=new FontFamily("Segoe MDL2 Assets");
 var main=Label(T(id),18);main.FontWeight=FontWeights.SemiBold;
 foreach(var t in new[]{icon,main,Label(key<0?T("quality"):KeyName(key),13,"#D4B6BF")}){t.HorizontalAlignment=HorizontalAlignment.Center;t.Margin=new Thickness(0,full?9:5,0,full?9:5);stack.Children.Add(t);}
 b.Content=stack;b.Tag="tile";b.Background=Paint("#DE1D1821");return b;}
 int pendingMod,pendingKey;readonly int[] defaults={79,82,80,88,83,66};
 static string Combo(int m,int k){return ((m&2)!=0?"Ctrl+":"")+((m&1)!=0?"Alt+":"")+((m&4)!=0?"Shift+":"")+((m&8)!=0?"Win+":"")+(k>=48&&k<=57?((char)k).ToString():((F.Keys)k).ToString());}
 string KeyName(int i){return Combo(mods[i],keys[i])+(!preview&&ids[i]==0?" ×":"");}
 static bool Legal(int m,int k){return OrionBoot.Legal(m,k);}
 bool Bind(int i,int m,int k){
 if(preview)return false;
 if(m==mods[i]&&k==keys[i]&&ids[i]!=0)return true;
 if(!Legal(m,k))return false;
 int id=ids[i]==100+i?200+i:100+i;
 #if !SYNTHETIC_UI
 if(!RegisterHotKey(handle,id,(uint)(0x4000|m),(uint)k))return false;
 #endif
 if(ids[i]!=0)UnregisterHotKey(handle,ids[i]);ids[i]=id;mods[i]=m;keys[i]=k;return true;}
 void Save(){
 if(preview)return;
 try{Directory.CreateDirectory(pref);var path=Path.Combine(pref,"studio.txt");var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllLines(temp,new[]{english.ToString(),effects.ToString(),avatar.ToString(),monitor.ToString(),"0",q.Height.ToString(),q.Fps.ToString(),q.Mbps.ToString(),q.Gpu.ToString(),q.SystemAudio.ToString(),String.Join(",",mods),String.Join(",",keys),Extras(),follow.ToString(),pinned,hudDevice,Recorder.Destination,q.InputId,q.OutputId,LanguageIndex.ToString(),accents[6],q.ShortSeconds.ToString(),r.AutoBorderless.ToString(),borderSeen.ToString(),routes[0],routes[1],RingVideo(),Recorder.ReplayDestination});if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);}
 catch{warning="prefs";}}
 void Read(){
 try{var a=File.ReadAllLines(Path.Combine(pref,"studio.txt"));
 english=bool.Parse(a[0]);effects=bool.Parse(a[1]);avatar=bool.Parse(a[2]);monitor=int.Parse(a[3]);
 var saved=new Quality{Height=int.Parse(a[5]),Fps=int.Parse(a[6]),Mbps=int.Parse(a[7]),Gpu=bool.Parse(a[8]),SystemAudio=bool.Parse(a[9])};if(saved.Valid())q=saved;if(a.Length>12)LoadExtras(a[12]);if(a.Length>=16){follow=a[13]!="False";pinned=a[14];hudDevice=a[15];}if(a.Length>=17&&ValidFolder(a[16]))Recorder.Destination=a[16];if(a.Length>=19){q.InputId=a[17];q.OutputId=a[18];}if(a.Length>=21){int code;if(int.TryParse(a[19],out code)&&code>=0&&code<languages.Length){locale=code;english=code>0;}if(System.Text.RegularExpressions.Regex.IsMatch(a[20],"^[a-fA-F0-9]{6}$"))accents[6]=a[20];}if(a.Length>=23){q.ShortSeconds=a[21]=="15"?15:a[21]=="30"?30:0;r.RestoreBorderless(a[22]=="True");borderSeen=r.AutoBorderless||(a.Length>=24&&a[23]=="True");}
 LoadProfiles(a);var m=a[10].Split(',').Select(int.Parse).ToArray();var k=a[11].Split(',').Select(int.Parse).ToArray();
 if(m.Length==6&&k.Length==6&&Enumerable.Range(0,6).All(i=>Legal(m[i],k[i]))){mods=m;keys=k;}
 }catch{}}
 void Position(){
 var screens=F.Screen.AllScreens;monitor=DisplayIndex(screens,pinned,monitor);
 var panelScreen=screens[follow?DisplayIndex(screens,currentDisplay,monitor):monitor];var rect=full?panelScreen.Bounds:panelScreen.WorkingArea;
 var scale=PresentationSource.FromVisual(this);var ratio=scale==null?1.0:scale.CompositionTarget.TransformFromDevice.M11;
 Top=rect.Top*ratio;Height=rect.Height*ratio;
 ArrangePanel(rect.Left*ratio,rect.Width*ratio);layout.Background=null;
 PlaceBadge();}
 void Build(){
 ResetMotion();Title=preview?T("mock"):T("app");body.Children.Clear();
 if(motion!=null)motion.Enable(false,false);
 mascot=Asset("Chibi.xaml");mascot.ToolTip=null;motion=new AvatarMotion((Canvas)mascot){Speed=avatarSpeed};mascot.MouseEnter+=delegate{if(AnimateAvatar)motion.Hover();};mascot.Visibility=avatar?Visibility.Visible:Visibility.Collapsed;
 brand=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Width=full?610:350,Margin=new Thickness(12,0,0,0)};
 brand.Children.Add(Asset(LanguageIndex==1||LanguageIndex==2?"Latin.xaml":"Logo.xaml"));caption=Label("",12,"#DBB7C3");brand.Children.Add(caption);
 brand.Visibility=showName?Visibility.Visible:Visibility.Collapsed;var identity=Row(mascot,brand);identity.HorizontalAlignment=HorizontalAlignment.Center;var head=Row();
 head.Children.Add(MakeButton("\uE768",T("last"),Last));head.Children.Add(MakeButton("\uE8B7",T("recent"),()=>Page(3)));
 head.Children.Add(MakeButton("\uE765",T("keypage"),()=>Page(2)));
 head.Children.Add(MakeButton("\uE713",T("set"),()=>Page(1)));
 head.Children.Add(MakeButton("\uE921",T("mini"),()=>HidePanel(true)));
 head.Children.Add(headerClose=MakeButton("\uE8BB",T(preview?"close":"hide"),HeaderClose));
 head.HorizontalAlignment=HorizontalAlignment.Center;var bar=Box(full?Row(identity,head):new StackPanel{Children={identity,head}},10);bar.HorizontalAlignment=HorizontalAlignment.Center;body.Children.Add(bar);
 var details=new StackPanel{Width=254};
 status=Label("",15,"#FF6178");status.MaxWidth=full?350:405;status.FontWeight=FontWeights.SemiBold;clock=Label("",31);clock.FontFamily=new FontFamily("Consolas");
 source=Label("",13);source.TextTrimming=TextTrimming.CharacterEllipsis;source.TextWrapping=TextWrapping.NoWrap;
 format=Label("",13,"#CABEC9");buffer=Label("",13,"#CABEC9");space=Label("",13,"#CABEC9");
 foreach(var l in new[]{status,clock,source,format,buffer,space})details.Children.Add(l);
 var controls=new StackPanel();
 record=Tile("\uEA3A","start",1,()=>Start(false));stop=Tile("\uE71A","stop",3,StopMovie);replay=Tile("\uE81C","replayTitle",5,ToggleReplay);
 var config=Tile("\uE713","capture", -1,()=>Page(4));tiles=full?Row(record,stop,replay,config):new StackPanel{Children={Row(record,stop),Row(replay,config)}};controls.Children.Add(tiles);
 pause=Btn(T("pause"),r.Pause,176);save=Btn(T("save"),r.SaveReplay,230);halt=Btn(T("disable"),r.DisableReplay,216);
 var sub=Row(pause,save,halt);save.ToolTip=KeyName(4);save.Width=194;halt.Width=195;sub.HorizontalAlignment=HorizontalAlignment.Center;controls.Children.Add(Box(sub,6));
 mainPanel=controls;body.Children.Add(controls);
 toolsRow=(Border)controls.Children[1];details.Children.Clear();status.Width=259;buffer.Width=185;
 safety=Btn(T("halt"),StopMovie,95,true);indicator=Box(full?Row(status,clock,buffer,format,space,safety):new StackPanel{Children={Row(status,clock,safety),Row(buffer,format),space}},6);body.Children.Insert(1,indicator);clock.FontSize=17;
 controls.HorizontalAlignment=indicator.HorizontalAlignment=HorizontalAlignment.Center;
 page=new StackPanel();drawer=Box(new ScrollViewer(),15);drawer.HorizontalAlignment=HorizontalAlignment.Center;body.Children.Add(drawer);
 BuildPage();Position();Update();motion.Enable(AnimateAvatar&&IsVisible&&!closing,false);}
 void Page(int i){Navigate(tab==i?0:i);}
 void Line(string title,params UIElement[] buttons){
 var t=Label(T(title),14,"#D9C3CF");if(Narrow){if(title!="")page.Children.Add(t);var wrap=new WrapPanel{Width=566};foreach(var child in buttons)wrap.Children.Add(child);page.Children.Add(wrap);return;}t.Width=216;var row=Row(t);foreach(var b in buttons)row.Children.Add(b);page.Children.Add(row);}
 Button Choice(string text,bool yes,Action act,int w=105){return Btn(text,()=>{var old=body.TranslatePoint(new Point(),layout);int previous=anchor;act();Save();Build();if(previous!=anchor&&effects&&!light&&transitions){layout.UpdateLayout();var now=body.TranslatePoint(new Point(),layout);var move=new TranslateTransform(old.X-now.X,old.Y-now.Y);body.RenderTransform=move;Tween(move,TranslateTransform.XProperty,0,240);Tween(move,TranslateTransform.YProperty,0,240);}},w,yes);}
 Button Setting(string name,bool on,Action act,int width=175){var b=Choice(ToggleTitle(name,on),on,act,width);b.Content=Label((string)b.ToolTip,13);((TextBlock)b.Content).MaxWidth=width-13;b.Height=Double.NaN;b.MinHeight=36;return b;}
 void QualityLine(string title,int[] vals,int current,Action<int> apply,string suffix){
 var row=vals.Select(v=>{int value=v;var b=Choice(value+suffix,value==current,()=>apply(value),115);
 b.IsEnabled=!r.Active&&!r.Busy&&(PageQuality.Gpu||((title!="fps"||value<=30)&&(title!="res"||value<=1080)));return (UIElement)b;}).ToArray();
 Line(title,row);}
 void BuildPage(){ClearHeader();StopDevices();headerClose.ToolTip=T(Subpage||tab==1||RecordingPage||tab==7||tab==8||preview?"close":"hide");System.Windows.Automation.AutomationProperties.SetName(headerClose,(string)headerClose.ToolTip);
 if(tab==0){drawer.Visibility=Visibility.Collapsed;drawer.Child=null;page.Children.Clear();mainPanel.Visibility=Visibility.Visible;return;}
 var next=new StackPanel{Width=Narrow?570:810};
 var view=new ScrollViewer{Content=next,Width=next.Width+23,MaxHeight=660,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
 page=next;PopulatePage();
 view.Measure(new Size(view.Width,660));
 drawer.Child=view;mainPanel.Visibility=Visibility.Collapsed;drawer.Visibility=Visibility.Visible;
 }
 void PopulatePage(){
 
 var title=Label(T(tab==18?"uTitle":tab==14?"rec":tab==15?"replayTitle":tab==16?"videoProfile":tab==17?"folders":tab==1?"set":tab==2?"keypage":tab==4?"capture":tab==5?"motion2":tab==6?"position":tab==7?"choose":tab==8?"confirmSource":tab==9?"recordHud":tab==10?"lang":tab==11?"custom":tab==12?"interfaceSounds":tab==13?"themes":"recent"),19,"#FF9CA8");title.Width=page.Width-64;page.Children.Add(Row(title,MakeButton("\uE8BB",T("close"),BackPage)));
 if(tab==1){
 FullRow("motion2",T("motionSetup"),5);FullRow("position",T("panelSetup"),6);FullRow("lang",languages[LanguageIndex],10);
 FullRow("recordHud",T("hudSetup"),9);FullRow("themes",T("openThemes"),13);FullRow("interfaceSounds",PresetTitle(preset)+"  ·  "+T(fx?"on":"off"),12);FullRow("uTitle","GitHub Releases",18);StartupRow();MixerLine(false);MixerLine(true);
 
 var rq=Btn(T("resetQuality"),ResetQuality,238);rq.IsEnabled=!r.Active&&!r.Saving&&!r.Busy;Line("defaults",Btn(T("resetLook"),ResetLook,235),rq);
 }else if(tab==18){FeedPage();}else if(tab==13){Themes();}else if(tab==10){Languages();}else if(tab==11){CustomColors();}else if(tab==12){Presets();}else if(tab==5){Animations();}else if(tab==6){
 PositionControls();
 Line("screen",Choice(T("follow"),follow,()=>{follow=true;Locate();},224),Choice(T("pin")+" "+(monitor+1)+" / "+F.Screen.AllScreens.Length,!follow,()=>SelectPanel(follow?monitor:monitor+1),265));
 page.Children.Add(Label(T("screenHint"),12,"#D9C3CF"));
 }else if(tab==9){HudPage();}else if(tab==8){ConfirmSource();}else if(tab==7){Sources();}else if(tab==4){
 FullRow("rec",RouteName(false),14);
 FullRow("replayTitle",T(r.Replay?"live":"off")+" · "+TimeSpan.FromSeconds(q.ReplaySeconds).ToString(@"mm\:ss"),15);
 FullRow("folders",T("foldersHint"),17);
 BorderOption();
 if(!String.IsNullOrEmpty(r.Problem)&&r.State!="ready")ProfileActions();
 }else if(tab==17){StorageLine();FolderRow();}
 else if(tab==14||tab==15){
 ringPage=tab==15; var pick=Btn(T("choose"),()=>SourcePage(0),230);pick.IsEnabled=!r.Active&&!r.Busy&&!r.Saving;
 var selected=Label(!ringPage&&routes[0]==""&&r.Replay?T("useBuffer"):RouteName(ringPage));selected.Width=220;selected.TextWrapping=TextWrapping.NoWrap;selected.TextTrimming=TextTrimming.CharacterEllipsis;selected.ToolTip=selected.Text;
 var clear=Btn("×",()=>{r.DropSelection(ringPage);routes[ringPage?1:0]="";r.ClearSource();Save();BuildPage();},50);clear.IsEnabled=pick.IsEnabled;Line("src",pick,selected,clear);
 var quality=Effective(ringPage);FullRow("videoProfile",quality.Height+"p · "+quality.Fps+" FPS · "+quality.Mbps+" Mbps",16);FullRow("folders",T(ringPage?"clipsDir":"directory"),17);
 if(ringPage){var toggle=Btn(T(r.Replay?"on":"off")+"  ·  "+KeyName(5),ToggleReplay,185,r.Replay);toggle.IsEnabled=!preview&&!r.Busy&&(!r.Saving&&(r.Replay||!r.Active));
 var clip=Btn(T("save"),r.SaveReplay,222);clip.IsEnabled=r.Replay&&!r.Saving&&!r.Busy;clip.ToolTip=KeyName(4);
 Line("replayTitle",toggle,clip);
 page.Children.Add(Label(T("ringHint"),12,"#D9C3CF"));
 Line("minutes",new[]{15,30,60,180,300,600}.Select(v=>{var b=Choice(TimeSpan.FromSeconds(v).ToString(@"mm\:ss"),q.ReplaySeconds==v,()=>{q.ShortSeconds=v<60?v:0;if(v>=60)q.Minutes=v/60;},86);b.IsEnabled=!r.Active&&!r.Busy&&!r.Saving;return (UIElement)b;}).ToArray());
 }
 }else if(tab==16){var sample=Effective(ringPage);int seconds=ringPage?q.ReplaySeconds:60;page.Children.Add(Box(Label(sample.Height+"p   ·   "+sample.Fps+" FPS   ·   "+sample.Mbps+" Mbps   ·   ≈ "+(sample.Mbps*seconds/8.0).ToString("0.#")+" MB / "+TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss"),15),9));if(ringPage){

 var same=Choice(T("sameVideo"),ringQuality==null,()=>ringQuality=null,242);
 var own=Choice(T("ownVideo"),ringQuality!=null,()=>{if(ringQuality==null)ringQuality=q.Clone();},232);
 same.IsEnabled=own.IsEnabled=!r.Active&&!r.Busy&&!r.Saving;Line("videoProfile",same,own);}
 if(!ringPage||ringQuality!=null){ QualityLine("res",new[]{720,1080,1440},PageQuality.Height,x=>PageQuality.Height=x,"p");
 QualityLine("fps",new[]{15,30,60,120},PageQuality.Fps,x=>PageQuality.Fps=x,"");
 QualityLine("rate",new[]{8,16,32,60},PageQuality.Mbps,x=>PageQuality.Mbps=x,"");
 var gpu=Choice(T("auto"),PageQuality.Gpu,()=>PageQuality.Gpu=true,215);
 var cpu=Choice(T("soft"),!PageQuality.Gpu,()=>{PageQuality.Gpu=false;PageQuality.Fps=Math.Min(PageQuality.Fps,30);PageQuality.Height=Math.Min(1080,PageQuality.Height);},230);
 gpu.IsEnabled=cpu.IsEnabled=!r.Active&&!r.Busy;Line("encoder",gpu,cpu);
} ProfileActions();
 page.Children.Add(Label(T(PageQuality.Fps==120?"high":"policy"),12,"#CDB5C2"));
 }else if(tab==2){
 for(int i=0;i<6;i++){int j=i;var bind=Btn(editing==j?(pendingKey==0?T("press"):Combo(pendingMod,pendingKey)):KeyName(j),()=>Edit(j,false),228,editing==j);
 var reset=Btn(T("resetKey"),()=>Edit(j,true),118);reset.IsEnabled=bind.IsEnabled=!preview;
 Line(actions[j],bind,reset,Label(!preview&&ids[j]==0?"×":"",14,"#FF8298"));}
 if(editing>=0){var ok=Btn(T("applyKey"),Commit,165,true);ok.IsEnabled=pendingKey!=0&&Legal(pendingMod,pendingKey);Line("editKey",ok,Btn(T("no"),CancelKeys,138));}
 page.Children.Add(Label(T(warning==""?"keyhelp":warning),13,"#FF9CA8"));
 }else{
 Gallery();}
 }
static bool ValidFolder(string path){
 try{return !String.IsNullOrWhiteSpace(path)&&path.Length>2&&path[1]==':'&&path[2]=='\\'&&new DriveInfo(Path.GetPathRoot(path)).DriveType==DriveType.Fixed;}catch{return false;}}
 int folderParent=4;
 void BorderOption(){ var border=Btn(ToggleTitle("border2",r.AutoBorderless),async ()=>{var task=r.ChooseBorderless(!r.AutoBorderless);BuildPage();await task;Save();if(!closing&&tab==4)BuildPage();},295,r.AutoBorderless);
 border.IsEnabled=!preview&&Recorder.BorderApi&&Recorder.Packaged&&!r.Requesting&&!r.Busy;
 var hint=Label(T(r.BorderInfo),12,"#CDB5C2");hint.Width=532;Line("next",border,hint);
}
 void StorageLine(){
 var pick=Btn(T("chooseFolder"),()=>{systemDialog=true;try{using(var dlg=new F.FolderBrowserDialog{SelectedPath=Recorder.Folder,Description=T("localOnly")}){
 if(dlg.ShowDialog()!=F.DialogResult.OK)return;
 if(!ValidFolder(dlg.SelectedPath)){caption.Text=T("localOnly");return;}Recorder.Destination=dlg.SelectedPath;Save();BuildPage();}}
 finally{Activate();systemDialog=false;}},164);
 var reset=Btn(T("resetKey"),()=>{Recorder.Destination="";Save();BuildPage();},110);
 pick.IsEnabled=reset.IsEnabled=!r.Active&&!r.Saving&&!r.Busy&&!preview;
 var label=Label(preview?"Videos / Orion":Recorder.Folder,12);label.Width=245;label.ToolTip=label.Text;label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;
 Line("directory",pick,reset,label);}
 void ResetLook(){theme=0;light=wide=full=fx=false;tileFX=iconFX=chibiFX=transitions=pop=avatar=showName=effects=follow=true;speed=tileSpeed=iconSpeed=avatarSpeed=zoom=100;volume=20;preset=0;anchor=3;gap=16;ResetHud();Locate();Save();Build();}
 void ResetQuality(){if(r.Active||r.Saving||r.Busy)return;q=new Quality();r.RestoreBorderless(false);ringQuality=null;routes[0]=routes[1]=Recorder.ReplayDestination="";r.DropSelection(false);r.DropSelection(true);r.ClearSource();Save();Build();}
 void Folder(){Open(Recorder.Folder);}
 void ToggleReplay(){if(preview)return;if(r.Replay)r.DisableReplay();else Start(true);}
 async void Start(bool replayMode){
 if(installing||tuning)return;StopProbe();candidate=null;tuneMessage="";
 if(!preview&&!replayMode&&r.Active&&r.Replay&&!r.Recording){if(!CanJoin()){Restore();caption.Text=T("different");record.ToolTip=T("different");return;}r.StartRegular();return;}
 if(preview||r.Active||r.Busy||r.Saving||r.Requesting||exiting)return;
 #if SYNTHETIC_UI
 await TestBegin(replayMode);return;
 #endif
 if(closing||!IsVisible)Restore();if(tab==8&&requested!=""){BuildPage();return;}if(!PrepareRoute(replayMode)){SourcePage(replayMode?2:1);return;}nav++;mainPanel.BeginAnimation(OpacityProperty,null);mainPanel.Opacity=1;tab=0;BuildPage();Position();
 Topmost=false;try{await r.Begin(handle,Effective(replayMode),replayMode,null,true);}finally{Topmost=true;if(!exiting)Save();}}
 int stopMovieSession=-1;
 void StopMovie(){
 if(!r.Recording||r.Busy)return;
 if(r.Shared&&r.Saving){stopMovieSession=r.SessionId;return;}
 r.StopRegular();}
 string RecordLabel(){return (r.Paused?T("pause"):"● REC")+(r.Silent?"  ·  "+T("silent"):"");}
 string TrayLabel(){if(r.Recording)return (r.Paused?T("pause"):"REC")+(r.Replay?" · "+T("live"):"");
 return r.Active&&r.Replay?T("live"):T(r.State);}
 void End(){if(!exitWhenDone&&r.Replay&&!r.Recording&&!r.Saving)r.DisableReplay();else r.Stop();}
 void Texts(){
 var time=r.DisplayTime.ToString(@"hh\:mm\:ss");
 Meters();if(badge.IsVisible)HudLabel(r.Active,r.Replay,r.Paused,time);
 if(closing)return;
 clock.Text=r.Recording?time:"";buffer.Visibility=Visibility.Collapsed;
 if(++ticks%8!=1)return;try{space.Text=T("free")+"   "+(new DriveInfo(Path.GetPathRoot(Recorder.Folder)).AvailableFreeSpace/1073741824)+" GB";}catch{space.Text="—";}
 }
 void StyleButton(Button b,bool enable,bool red){b.IsEnabled=enable;if((string)b.Tag=="tile"){b.Background=Paint("#DE1D1821");return;}b.Background=Paint(enable?(red?"#DC7D112D":"#DE1D1821"):"#C618161C");b.Foreground=Paint(enable?"#FFFFFF":"#A399A6");}
 bool audioNotified,routeMissing;
 DispatcherTimer recovery;
 bool CheckRoutes(bool chosen, Func<bool,System.Collections.Generic.Dictionary<string,string>> list){
 if(r.Active||r.Busy||r.Saving)return false;
 bool valid;
 try{valid=(!q.SystemAudio||Available(list(false),q.OutputId))&&(!q.Mic||Available(list(true),q.InputId));}
 catch{return false;}
 if(!valid){routeMissing=true;return false;}
 if(r.State!="audioerr"||(!chosen&&!routeMissing))return false;
 r.State="ready";r.Detail="";audioNotified=routeMissing=false;
 if(recovery!=null)recovery.Stop();
 return true;}
 bool FirstAudioWarning(){if(audioNotified)return false;audioNotified=true;return true;}
 void RouteChanged(){
 StopProbe();Save();
 if(!preview)CheckRoutes(true,SoundInput.List);
 Update();}
 void AudioStatus(){
 if(preview||exiting)return;
 if(r.State!="audioerr"){
 if(recovery!=null)recovery.Stop();
 if(r.Active||r.State=="ready"){routeMissing=false;audioNotified=false;}
 return;}
 if(r.Active||r.Busy||r.Saving||CheckRoutes(false,SoundInput.List))return;
 if(routeMissing&&!closing){
 if(recovery==null){recovery=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 recovery.Tick+=delegate{if(closing||exiting||r.State!="audioerr"){recovery.Stop();return;}if(CheckRoutes(false,SoundInput.List))Update();};}
 recovery.Start();}
 if(FirstAudioWarning()&&closing&&!compact)tray.ShowBalloonTip(3000,"Orion",T("audioerr"),F.ToolTipIcon.Warning);
 }

 void Update(){if(exiting)return;AudioStatus();
 if(stopMovieSession!=-1&&(!r.Saving||!r.Recording||stopMovieSession!=r.SessionId)){
 bool run=stopMovieSession==r.SessionId&&r.Recording;stopMovieSession=-1;if(run)StopMovie();}
 SyncReplayMark();HudTheme();if(r.State!="pick")Topmost=true;
 bool idle=!tuning&&!preview&&!r.Active&&!r.Busy&&!r.Saving;bool live=r.Active&&!r.Busy;
 StyleButton(record,idle||live&&r.Replay&&!r.Recording&&!r.Saving,true);StyleButton(stop,live&&r.Recording,true);StyleButton(replay,idle||live&&r.Replay&&!r.Saving,r.Replay);
 StyleButton(pause,live&&!r.Segmented,false);StyleButton(save,live&&r.Replay&&!r.Saving,false);StyleButton(halt,live&&r.Replay&&!r.Saving,false);
 pause.Content=pause.ToolTip=T(r.Paused?"resume":"pause");
 record.ToolTip=T(r.Replay&&!CanJoin()?"different":r.Replay&&routes[0]==""?"useBuffer":"start");replay.ToolTip=T(r.Replay?"disable":"ringOn");
 var mode=(TextBlock)((StackPanel)replay.Content).Children[2];mode.Text=T(r.Replay?"on":"off")+"   ·   "+KeyName(5);
 mode.Foreground=r.Replay?Brushes.MediumSpringGreen:Paint("#D4B6BF");
 ((TextBlock)((StackPanel)replay.Content).Children[0]).Foreground=r.Replay?Brushes.MediumSpringGreen:Paint("#FF647A");
 safety.Content=quick.Content=T("halt");
 bool problem=r.State=="badlive"||r.State=="bad"||r.State=="movieError";
 indicator.Visibility=(r.Active?r.Recording||problem:r.Busy||!new[]{"ready","cancel","done","end","saved","movieSaved","savedlive"}.Contains(r.State))?Visibility.Visible:Visibility.Collapsed;
 clock.Visibility=r.Recording?Visibility.Visible:Visibility.Collapsed;
 clock.Visibility=r.Active?Visibility.Visible:Visibility.Collapsed;
 toolsRow.Visibility=live&&tab==0&&(r.Replay||!r.Segmented)?Visibility.Visible:Visibility.Collapsed;
 pause.Visibility=r.Segmented?Visibility.Collapsed:Visibility.Visible;save.Visibility=halt.Visibility=r.Replay?Visibility.Visible:Visibility.Collapsed;
 status.Text=r.Recording?RecordLabel():T(preview?"mock":r.State);
 source.Text=String.IsNullOrEmpty(r.Source)?T("noSource"):r.Source;source.ToolTip=source.Text;
 var video=Effective(r.Replay);format.Text=video.Height+"p   /   "+video.Fps+" FPS   /   "+video.Mbps+" Mbps";
 caption.Text="Orion 0.2.0 Alpha   ·   "+(preview?T("mock"):ids[0]==0?T("conflict"):KeyName(0))+"     ·     MP4  /  H.264     ·     "+(q.SystemAudio?T("sound"):T("nosound"))+(q.Mic?"   + MIC":"")+(r.Detail==""?"":"    "+r.Detail);
 safety.Visibility=live&&r.Recording?Visibility.Visible:Visibility.Collapsed;quick.ToolTip=T("stop");quick.Visibility=r.Recording?Visibility.Visible:Visibility.Collapsed;
 if(!preview){var nextIcon=CurrentIcon();if(tray.Icon!=nextIcon)tray.Icon=nextIcon;tray.Text=new string(("Orion 0.2.0 Alpha · "+TrayLabel()).Take(62).ToArray());int i=0;foreach(var id in new[]{"open","enable","save","stop","exit"})tray.ContextMenuStrip.Items[i++].Text=T(id);tray.ContextMenuStrip.Items[1].Text=T(r.Replay?"disable":"ringOn")+"   "+KeyName(5);tray.ContextMenuStrip.Items[2].Text=T("save")+"   "+KeyName(4);
 tray.ContextMenuStrip.Items[1].Enabled=replay.IsEnabled;tray.ContextMenuStrip.Items[3].Enabled=stop.IsEnabled;tray.ContextMenuStrip.Items[2].Enabled=save.IsEnabled;}
 timer.Stop();badgeTimer.Stop();
 if(closing&&(r.Recording||compact&&!r.Active&&!r.Replay&&!r.Segmented)){if(!badge.IsVisible){badge.Show();if(hudMotion&&effects&&!light)Fade(badge,.8,1);}if(r.Active){badgeTimer.Interval=TimeSpan.FromMilliseconds(r.Replay&&!r.Recording?1000:q.Mic&&!light?80:250);badgeTimer.Start();}}else{badge.Hide();if(!closing&&r.Active)timer.Start();}
 Texts();
 if(tab!=0&&!closing)BuildPage();Position();

 if(exitWhenDone&&!r.Active&&!r.Busy&&!r.Saving){exitWhenDone=false;if(r.State=="done"||r.State=="end"){exiting=true;Dispatcher.BeginInvoke(new Action(Close));}else Restore();}
 }
 bool systemDialog;
 void LostActivation(){
 if(closing||exiting||systemDialog||r.Requesting||r.State=="pick"||preview)return;
 int token=generation;Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,new Action(()=>{
 if(token!=generation||closing||exiting||!IsVisible||IsActive||systemDialog||r.Requesting||r.State=="pick"||badge.IsActive||toast!=null&&toast.IsActive||OwnedWindows.Cast<Window>().Any(w=>w.IsActive))return;
 HidePanel(false);}));}
 void HidePanel(bool mini){ClearHeader();StopDevices();if(closing)return;var capture=Mouse.Captured as FrameworkElement;if(capture!=null&&Window.GetWindow(capture)==this)capture.ReleaseMouseCapture();ClickFx(2);body.IsHitTestVisible=false;
 if(tab==8&&requested!=""){r.ClearSource();requested="";}intent=0;
 if(preview&&!mini){exiting=true;closing=true;motion.Enable(false,false);Fold(false);return;}
 nav++;mainPanel.BeginAnimation(OpacityProperty,null);mainPanel.Opacity=1;drawer.BeginAnimation(OpacityProperty,null);drawer.Opacity=1;compact=mini;closing=true;editing=-1;motion.Enable(false,false);Update();Fold(false);}
 void Restore(){ClearHeader();Locate();if(mainPanel==null)Build();if(!closing&&IsVisible&&tab==0){Activate();return;}if(closing)ClickFx(1);closing=compact=false;nav++;tab=0;editing=-1;intent=0;body.IsHitTestVisible=true;
 mainPanel.BeginAnimation(OpacityProperty,null);mainPanel.Opacity=1;mainPanel.RenderTransform=Transform.Identity;drawer.RenderTransform=Transform.Identity;BuildPage();badge.Hide();Position();Show();Activate();Keyboard.Focus(layout);ClearHeader();Update();motion.Enable(AnimateAvatar,true);Fold(true);}
 bool exitWhenDone;
 bool borderSeen;
 static bool OfferBorder(bool packaged,bool supported,bool seen,bool enabled){return packaged&&supported&&!seen&&!enabled;}
 async void WelcomeBorder(){
 if(preview||closing||!IsVisible||systemDialog||r.Active||r.Busy||!OfferBorder(Recorder.Packaged,Recorder.BorderApi,borderSeen,r.AutoBorderless))return;
 var dialog=new Window{Owner=this,ShowInTaskbar=false,Title=T("border2"),Width=475,SizeToContent=SizeToContent.Height,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,Background=Paint("#101014")};
 var box=new StackPanel{Margin=new Thickness(22)};
 box.Children.Add(Label(T("border2"),22,"#FF7184"));
 var info=Label(T("introBorder"),15);info.Margin=new Thickness(4,16,4,18);box.Children.Add(info);
 var later=Btn(T("deferBorder"),()=>dialog.DialogResult=false,160);later.IsCancel=true;
 box.Children.Add(Row(later,Btn(T("askBorder"),()=>dialog.DialogResult=true,240,true)));dialog.Content=box;
 systemDialog=true;
 try{
 bool yes=dialog.ShowDialog()==true;borderSeen=true;
 if(yes&&!r.Active&&!r.Busy){
 await r.ChooseBorderless(true);
 var result=new Window{Owner=this,ShowInTaskbar=false,Title=T("border2"),Width=455,SizeToContent=SizeToContent.Height,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,Background=Paint("#101014")};
 var panel=new StackPanel{Margin=new Thickness(22)};panel.Children.Add(Label(T(r.BorderInfo),16));panel.Children.Add(Btn("OK",()=>result.Close(),110,true));result.Content=panel;Save();result.ShowDialog();}
 Save();
 }finally{systemDialog=false;}
 }

 void Quit(){
 if(installing||r.Busy||r.Saving||r.Requesting){Restore();return;}
 if(r.Active){
 var dialog=new Window{ShowInTaskbar=false,Title=T("app"),Width=370,SizeToContent=SizeToContent.Height,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,Background=Paint("#101014")};
 var box=new StackPanel{Margin=new Thickness(16)};box.Children.Add(Label(T("quit"),15));box.Children.Add(Row(Btn(T("no"),()=>dialog.DialogResult=false,145),Btn(T("yes"),()=>dialog.DialogResult=true,145,true)));dialog.Content=box;
 systemDialog=true;bool confirmed;try{if(IsVisible)dialog.Owner=this;confirmed=dialog.ShowDialog()==true;}finally{systemDialog=false;}if(!confirmed||!r.Active||r.Saving)return;exitWhenDone=true;End();return;}
 exiting=true;Close();}
 IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
 if(msg==0x312){handled=true;if(systemDialog&&!r.Active)return IntPtr.Zero;int i=Array.IndexOf(ids,w.ToInt32());if(i<0||w==IntPtr.Zero)return IntPtr.Zero;
 long packed=l.ToInt64();if(packed!=0&&(((packed>>16)&65535)!=keys[i]||(packed&15)!=mods[i]))return IntPtr.Zero;if(mainPanel==null)Build();if(editing>=0){Candidate(mods[i],keys[i]);return IntPtr.Zero;}
 switch(i){case 0:if(IsVisible&&!closing)HidePanel(false);else Restore();break;case 1:Start(false);break;case 2:r.Pause();break;case 3:StopMovie();break;case 4:r.SaveReplay();break;case 5:ToggleReplay();break;}}
 if(msg==0x7e||msg==0x2e0||msg==0x1a)Dispatcher.BeginInvoke(new Action(()=>{Position();if(tab==6||tab==9)BuildPage();}));return IntPtr.Zero;}
 void Edit(int i,bool reset){
 if(preview)return;editing=i;warning="";pendingKey=reset?defaults[i]:0;pendingMod=reset?3:0;BuildPage();Keyboard.Focus(layout);}
 void CancelKeys(){editing=-1;warning="";pendingKey=0;BuildPage();}
 void Candidate(int m,int k){
 if(editing<0)return;pendingMod=m;pendingKey=k;
 warning=!Legal(m,k)||Enumerable.Range(0,6).Any(i=>i!=editing&&ids[i]!=0&&keys[i]==k&&mods[i]==m)?"conflict":"";
 BuildPage();Keyboard.Focus(layout);}
 void Commit(){
 if(editing<0||pendingKey==0)return;
 if(!Bind(editing,pendingMod,pendingKey)){warning="conflict";BuildPage();Keyboard.Focus(layout);return;}
 editing=-1;warning="";Save();Build();}
 void OnKeys(object s,KeyEventArgs e){
 Key key=e.Key==Key.System?e.SystemKey:e.Key;
 if(key==Key.Escape){e.Handled=true;if(editing>=0)CancelKeys();else if(tab!=0)BackPage();else HidePanel(false);return;}
 if(editing<0||tab!=2||closing)return;
 e.Handled=true;if(e.IsRepeat)return;
 if(key==Key.Return){Commit();return;}
 int k=KeyInterop.VirtualKeyFromKey(key);
 if(k==0||k>=160&&k<=165||k==91||k==92||k==16||k==17||k==18)return;
 Candidate((int)Keyboard.Modifiers&15,k);}
 Orion(){
 using(var reader=new StreamReader(typeof(Orion).Assembly.GetManifestResourceStream("Strings.txt"))){while(!reader.EndOfStream){var p=reader.ReadLine().Split('|');if(p.Length>=3)words[p[0]]=p.Skip(1).ToArray();}}
 pref=Recorder.Packaged?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrionRecorder"):dir;Read();
 WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;
 Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(dir+"Orion.ico"));
 layout.Focusable=true;layout.FocusVisualStyle=null;Content=layout;layout.Children.Add(body);body.VerticalAlignment=VerticalAlignment.Top;body.HorizontalAlignment=HorizontalAlignment.Center;
 badge=new Window{Width=252,SizeToContent=SizeToContent.Manual,ShowActivated=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowInTaskbar=false,AllowsTransparency=true,Background=Brushes.Transparent};
 badgeText=Label("",14,"#FF7486");badgeText.FontFamily=new FontFamily("Consolas");badgeText.Width=177;quick=Btn("",StopMovie,88,true);meterBar=new Border{Background=Brushes.Crimson,Height=6,CornerRadius=new CornerRadius(3),Width=0};expand=MakeButton("\uE740","Orion",Restore);MicIcon();badge.Content=Card(badgeText,micGlyph,quick,expand,meterBar,false);
 badge.Closing+=(s,e)=>{CloseHint(true);StopDevices();if(!exiting){e.Cancel=true;Restore();}};
 if(!preview){tray.Icon=baseIcon=TrayResource(0);ringIcon=TrayResource(1);recordIcon=TrayResource(2);combinedIcon=TrayResource(3);tray.ContextMenuStrip=new F.ContextMenuStrip();
 foreach(var action in new Action[]{Restore,ToggleReplay,r.SaveReplay,StopMovie,Quit}){var a=action;tray.ContextMenuStrip.Items.Add("",null,delegate{a();});}
 tray.DoubleClick+=delegate{Restore();};tray.BalloonTipClicked+=delegate{if(!r.Active&&!String.IsNullOrEmpty(r.Problem)&&r.State!="ready"){Restore();ringPage=r.LastReplay;Navigate(4);}};tray.Visible=true;}
 SourceInitialized+=delegate{Locate();handle=new WindowInteropHelper(this).Handle;HwndSource.FromHwnd(handle).AddHook(Hook);
 #if !SYNTHETIC_UI
 if(!preview)for(int i=0;i<6;i++)Bind(i,mods[i],keys[i]);
 #endif
 if(!closing)Build();else{tray.Text="Orion 0.2.0 Alpha";int i=0;foreach(var key in new[]{"open","enable","save","stop","exit"})tray.ContextMenuStrip.Items[i++].Text=T(key);tray.ContextMenuStrip.Items[3].Enabled=tray.ContextMenuStrip.Items[2].Enabled=false;}};
 ContentRendered+=delegate{if(schedule==null)SetupFeed();WelcomeBorder();}; Loaded+=delegate{Position();motion.Enable(AnimateAvatar,true);Fold(true);};
 PreviewMouseDown+=delegate{if(headerClose!=null&&headerClose.Parent is Panel&&((Panel)headerClose.Parent).IsKeyboardFocusWithin)Keyboard.Focus(layout);};Deactivated+=delegate{var mouse=Mouse.Captured as FrameworkElement;if(mouse!=null&&Window.GetWindow(mouse)==this)mouse.ReleaseMouseCapture();ClearHeader();LostActivation();};PreviewKeyDown+=OnKeys;
 r.MovieSaved+=(path,duration)=>{int id=r.SessionId;Dispatcher.BeginInvoke(new Action(()=>{if(!exiting&&id==r.SessionId&&!r.Recording&&!r.Replay)Toast(path,duration);}));};timer.Interval=TimeSpan.FromMilliseconds(120);timer.Tick+=delegate{Texts();};
 badgeTimer.Interval=TimeSpan.FromMilliseconds(80);badgeTimer.Tick+=delegate{Texts();};
 // Deliver terminal messages only on the originating recorder transition.
 // Rebuilding, hiding and restoring the overlay must be side-effect free.
 r.Changed+=delegate{
 string state=r.State;int sessionId=r.SessionId;bool savedAtStop=r.StopSaved;
 bool terminal=!r.Active&&!r.Busy&&!r.Saving;
 Dispatcher.BeginInvoke(new Action(()=>{
 if(exiting||sessionId!=r.SessionId)return;
 if(terminal&&!String.IsNullOrEmpty(r.Problem)&&r.State==state&&!preview&&!closing){ringPage=r.LastReplay;if(tab==0)Navigate(4);}
 if(!closing&&RecordingPage&&!systemDialog){var scroll=(ScrollViewer)drawer.Child;double pos=scroll.VerticalOffset;BuildPage();((ScrollViewer)drawer.Child).ScrollToVerticalOffset(pos);}
 Update();
 if(!preview&&(closing&&!compact||r.Recording)&&state==r.State){
 if(state=="badlive"||state=="movieError"||state=="bad"&&r.Active)tray.ShowBalloonTip(3000,"Orion",T(state),F.ToolTipIcon.Error);
 else if(terminal&&state!="audioerr"&&state!="ready"&&state!="cancel"&&state!="done"&&state!="saved"&&!(state=="end"&&savedAtStop))
 tray.ShowBalloonTip(3000,"Orion",T(state),F.ToolTipIcon.Info);
 }
 if(state=="done"||state=="end"||state=="encode"||state=="launch")ClickFx(3);
 if(r.Active&&!closing)motion.Confirm();
 if(r.Active&&r.Replay&&state=="live"&&r.State==state&&!closing&&tab==0)HidePanel(false);
 }));};
 Closing+=(s,e)=>{CloseHint(true);StopDevices();if(!exiting&&!preview){e.Cancel=true;HidePanel(false);return;}exiting=true;if(recovery!=null)recovery.Stop();Save();if(toast!=null)toast.Close();timer.Stop();badgeTimer.Stop();if(motion!=null)motion.Enable(false,false);foreach(int id in ids)if(id!=0)UnregisterHotKey(handle,id);tray.Visible=false;tray.Dispose();if(replayMarkWindow!=null)replayMarkWindow.Close();if(recordIcon!=null)recordIcon.Dispose();if(combinedIcon!=null)combinedIcon.Dispose();if(ringIcon!=null)ringIcon.Dispose();if(baseIcon!=null)baseIcon.Dispose();badge.Close();};
 }
}



partial class Orion {
 static Orion(){
 EventManager.RegisterClassHandler(typeof(FrameworkElement),ToolTipService.ToolTipOpeningEvent,new ToolTipEventHandler(OpeningHint));
 }
 static void OpeningHint(object sender,ToolTipEventArgs e){
 var target=sender as FrameworkElement;
 if(target==null||!(target.ToolTip is string))return;
 var owner=Window.GetWindow(target) as Orion??Application.Current.MainWindow as Orion;
 if(owner==null)return;
 e.Handled=true;
 if(target.IsMouseOver||target.IsKeyboardFocusWithin&&InputManager.Current.MostRecentInputDevice is KeyboardDevice)owner.OpenHint(target,!target.IsMouseOver);
 }
 System.Windows.Controls.Primitives.Popup hintPopup;
 Border hintCard;TextBlock hintText;FrameworkElement hintOwner;
 DispatcherTimer hintTimeout;int hintGeneration;bool hintKeyboard;
 void InitHint(){
 hintText=Label("",13);hintText.Margin=new Thickness(0);hintText.MaxWidth=340;hintText.Foreground=Brushes.WhiteSmoke;
 hintText.TextWrapping=TextWrapping.Wrap;hintText.FontFamily=new FontFamily("Segoe UI");
 hintCard=new Border{Padding=new Thickness(12,7,12,8),CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),Child=hintText,UseLayoutRounding=true,SnapsToDevicePixels=true};
 hintPopup=new System.Windows.Controls.Primitives.Popup{AllowsTransparency=true,Focusable=false,StaysOpen=true,IsHitTestVisible=false,Child=hintCard,VerticalOffset=6};
 hintTimeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};hintTimeout.Tick+=delegate{CloseHint(false);};
 }
 void OpenHint(FrameworkElement target,bool keyboard){
 if((Window.GetWindow(target)==this&&(closing||!IsActive))||!target.IsVisible||String.IsNullOrWhiteSpace(target.ToolTip as string)||exiting)return;
 if(hintOwner==target&&hintKeyboard==keyboard)return;
 CloseHint(true);if(hintPopup==null)InitHint();
 hintGeneration++;hintOwner=target;hintKeyboard=keyboard;
 var c=Hue(theme);
 hintCard.Background=new SolidColorBrush(Color.FromRgb((byte)(15+c.R*.065),(byte)(15+c.G*.065),(byte)(21+c.B*.065)));
 hintCard.BorderBrush=new SolidColorBrush(Color.FromRgb((byte)(64+c.R*.55),(byte)(60+c.G*.55),(byte)(70+c.B*.55)));
 hintText.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("ToolTip"){Source=target,Mode=System.Windows.Data.BindingMode.OneWay});
 System.Windows.Automation.AutomationProperties.SetName(hintCard,target.ToolTip as string);
 hintPopup.PlacementTarget=target;
 hintPopup.Placement=keyboard||target.ActualWidth<80?System.Windows.Controls.Primitives.PlacementMode.Bottom:System.Windows.Controls.Primitives.PlacementMode.Mouse;
 target.MouseLeave+=HintLeave;target.LostKeyboardFocus+=HintBlur;target.IsVisibleChanged+=HintVisibility;target.Unloaded+=HintUnload;target.PreviewMouseDown+=HintClick;
 hintCard.BeginAnimation(OpacityProperty,null);hintCard.Opacity=1;hintPopup.IsOpen=true;
 if(pop&&effects&&!light)Fade(hintCard,0,1);
 hintTimeout.Start();
 }
 void HintLeave(object sender,MouseEventArgs e){CloseHint(false);}
 void HintBlur(object sender,KeyboardFocusChangedEventArgs e){CloseHint(false);}
 void HintVisibility(object sender,DependencyPropertyChangedEventArgs e){if(!(bool)e.NewValue)CloseHint(true);}
 void HintUnload(object sender,RoutedEventArgs e){CloseHint(true);}
 void HintClick(object sender,MouseButtonEventArgs e){CloseHint(true);}
 void CloseHint(bool now){
 if(hintPopup==null||!hintPopup.IsOpen)return;
 int token=++hintGeneration;hintTimeout.Stop();
 var t=hintOwner;hintOwner=null;
 if(t!=null){t.MouseLeave-=HintLeave;t.LostKeyboardFocus-=HintBlur;t.IsVisibleChanged-=HintVisibility;t.Unloaded-=HintUnload;t.PreviewMouseDown-=HintClick;}
 Action done=delegate{if(token!=hintGeneration)return;hintPopup.IsOpen=false;hintPopup.PlacementTarget=null;System.Windows.Data.BindingOperations.ClearBinding(hintText,TextBlock.TextProperty);System.Windows.Automation.AutomationProperties.SetName(hintCard,"");};
 if(now||!pop||!effects||light){hintCard.BeginAnimation(OpacityProperty,null);done();}else Fade(hintCard,hintCard.Opacity,0,done);
 }
}


















sealed class OrionBoot:F.NativeWindow{
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 readonly bool[] bound=new bool[6];int action=-1;F.ApplicationContext loop;
 void Wake(int i){action=i;loop.ExitThread();}
 protected override void WndProc(ref F.Message m){if(m.Msg==0x312){int i=m.WParam.ToInt32()-100;if(i>=0&&i<6&&bound[i]&&(i==0||i==1||i==5))Wake(i);return;}base.WndProc(ref m);}
 internal static bool Legal(int m,int k){
 if(m<0||m>15||k==123||k==27||k==13||k==9||(m==1&&(k==90||k==115||k==32))||(m==3&&k==46)||(m==2&&k==27))return false;
 if(m==8&&(k>=48&&k<=90||k==32||k>=37&&k<=40)||m==12&&k==83)return false;
 if(k>=112&&k<=135)return true;
 if((m&11)==0)return false;
 return k>=48&&k<=90||k>=96&&k<=111||k>=186&&k<=192||k>=219&&k<=222||k>=33&&k<=40||k==45||k==46||k==32||k==8;}
 [STAThread]static void Main(){
 bool preview=AppDomain.CurrentDomain.FriendlyName.StartsWith("Preview");bool own;
 using(var single=new System.Threading.Mutex(true,preview?null:@"Local\Orion.LocalRecorder.HUD",out own)){
 if(!own)return;int request=0;
 if(!preview&&Environment.GetCommandLineArgs().Contains("--tray"))request=new OrionBoot().Wait();
 if(request>=0)Orion.RunApp(request);}}
 internal int Wait(){
 int[] mods={3,3,3,3,3,3},keys={79,82,80,88,83,66};int lang=0;
 try{var dir=Recorder.Packaged?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrionRecorder"):AppDomain.CurrentDomain.BaseDirectory;
 var a=File.ReadAllLines(Path.Combine(dir,"studio.txt"));lang=a.Length>19?Math.Max(0,Math.Min(3,int.Parse(a[19]))):a[0]=="True"?1:0;
 var m=a[10].Split(',').Select(int.Parse).ToArray();var k=a[11].Split(',').Select(int.Parse).ToArray();
 if(m.Length==6&&k.Length==6&&Enumerable.Range(0,6).All(i=>Legal(m[i],k[i]))){mods=m;keys=k;}}catch{}
 var labels=new System.Collections.Generic.Dictionary<string,string>();
 foreach(var line in ReadLabels()){var parts=line.Split('|');if(parts.Length>lang+1)labels[parts[0]]=parts[lang+1];}
 using(loop=new F.ApplicationContext())
 using(var menu=new F.ContextMenuStrip())
 using(var resource=typeof(OrionBoot).Assembly.GetManifestResourceStream("Tray0.ico"))
 using(var icon=new System.Drawing.Icon(resource,F.SystemInformation.SmallIconSize))
 using(var tray=new F.NotifyIcon{Icon=icon,ContextMenuStrip=menu}){
 CreateHandle(new F.CreateParams{Parent=new IntPtr(-3)});
 try{
 #if !SYNTHETIC_UI
 for(int i=0;i<6;i++)bound[i]=RegisterHotKey(Handle,100+i,(uint)(mods[i]|0x4000),(uint)keys[i]);
 #endif
 tray.Text=new string((labels["app"]+" · "+labels[bound[0]?"ready":"conflict"]).Take(62).ToArray());
 tray.DoubleClick+=delegate{Wake(0);};
 menu.Items.Add(labels["open"],null,delegate{Wake(0);});menu.Items.Add(labels["ringOn"],null,delegate{Wake(5);});
 menu.Items.Add(labels["save"]).Enabled=false;menu.Items.Add(labels["stop"]).Enabled=false;
 menu.Items.Add(labels["exit"],null,delegate{Wake(-1);});tray.Visible=true;
 using(var wakeFeed=new F.Timer{Interval=20000}){
 try{var folder=Recorder.Packaged?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrionRecorder"):AppDomain.CurrentDomain.BaseDirectory;
 var saved=File.ReadAllLines(Path.Combine(folder,"updates.txt"));
 if(saved.Length>=2&&(saved[1]=="1"||saved[1]=="2")){wakeFeed.Tick+=delegate{wakeFeed.Stop();Wake(6);};wakeFeed.Start();}}catch(IOException){}catch(UnauthorizedAccessException){}
 F.Application.Run(loop);return action;}
 }finally{tray.Visible=false;for(int i=0;i<6;i++)if(bound[i])UnregisterHotKey(Handle,100+i);DestroyHandle();}}}
 static string[] ReadLabels(){using(var rd=new StreamReader(typeof(OrionBoot).Assembly.GetManifestResourceStream("Strings.txt")))return rd.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);}
}









partial class Orion {
 string repo="Kapriznuy/Orion-Recorder",feedState="uIdle";int policy;bool checking,installing,staged;
 UpdateFeed available;
 DispatcherTimer schedule;
 string FeedPath {get{return Path.Combine(pref,"updates.txt");}}
 bool CaptureBusy{get{return exiting||r.Active||r.Replay||r.Saving||r.Busy||r.Requesting||tuning||systemDialog||probeTimer!=null;}}
 long feedDate;
 volatile int feedGeneration;
 TextBlock feedLabel;
 Border meter;
 bool canInstall=Recorder.Packaged;
 Func<string,UpdateFeed> queryFeed=UpdateFeed.Latest;
 Func<UpdateFeed,Action<int>,Func<bool>,byte[]> retrieve=(item,progress,cancel)=>item.Download(progress,cancel);
 Func<UpdateFeed,byte[],System.Threading.Tasks.Task> applyUpdate=(item,data)=>item.Deploy(data);
 void LoadFeed(){
 try{var lines=File.ReadAllLines(FeedPath);var path=UpdateFeed.Repository(lines[0]);int p=int.Parse(lines[1]);
 if(p<0||p>2)return;repo=path;policy=p;
 if(lines.Length>2){long ticks;if(long.TryParse(lines[2],out ticks)&&ticks>0&&ticks<=DateTime.UtcNow.Ticks)feedDate=ticks;}}catch{}
 }
 void SaveFeed(string path,int mode,long ticks){
 Directory.CreateDirectory(pref);string tmp=FeedPath+".new";
 File.WriteAllLines(tmp,new[]{path,mode.ToString(),ticks.ToString()});
 if(File.Exists(FeedPath))File.Replace(tmp,FeedPath,null);else File.Move(tmp,FeedPath);
 repo=path;policy=mode;feedDate=ticks;
 }
 void PlanCheck(int seconds){
 if(schedule==null)return;schedule.Stop();
 if(policy==0||exiting||staged||checking)return;
 schedule.Interval=TimeSpan.FromSeconds(seconds);schedule.Start();
 }
 void SetupFeed(){
 if(preview||schedule!=null)return;
 LoadFeed();schedule=new DispatcherTimer();
 schedule.Tick+=delegate{schedule.Stop();if(policy!=0)CheckFeed(false);};
 PlanCheck(25);
 }
 int percent=-1;
 void ShowProgress(int value){
 percent=value;if(tab!=18||closing||feedLabel==null)return;
 feedLabel.Text=value<0?T(feedState):value==100?T("uVerify"):T("uProgress")+"   "+value+"%";
 meter.Width=Math.Max(0,value)*5;
 }
 void FeedPage(){
 var card=new StackPanel();
 card.Children.Add(Label("Orion "+UpdateFeed.Current+" Alpha   ·   "+(canInstall?"MSIX":"Portable"),18,"#FF9CA8"));
 card.Children.Add(Label(T("uAvailable")+"   "+(available==null?"—":available.Tag),14));
 card.Children.Add(Label(T("uLast")+"   "+(feedDate==0?"—":new DateTime(feedDate,DateTimeKind.Utc).ToLocalTime().ToString("g")),14));
 card.Children.Add(feedLabel=Label("",15,"#FF9CA8"));
 meter=new Border{Height=4,CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left,Background=Paint("#FF647A")};
 card.Children.Add(meter);ShowProgress(percent);page.Children.Add(Glass(card));
 var input=new TextBox{Width=540,FontSize=14,Padding=new Thickness(7),MaxLength=170,Background=Paint("#101014"),Foreground=Brushes.White,BorderBrush=Paint("#FF647A"),Text="https://github.com/"+repo,IsEnabled=!checking&&!preview&&!staged};
 System.Windows.Automation.AutomationProperties.SetName(input,T("uRepo"));
 Func<int,bool> store=next=>{
 try{var path=UpdateFeed.Repository(input.Text);bool changed=repo!=path;
 SaveFeed(path,next,changed?0:feedDate);feedGeneration++;if(changed)available=null;
 feedState=available==null?"uIdle":"uFound";percent=-1;PlanCheck(25);return true;}
 catch(FormatException){feedState="uInvalid";}catch{feedState="uError";}return false;};
 bool auto=policy==2&&canInstall;
 var toggle=Btn(T(auto?"on":"off"),()=>{store(auto?0:2);BuildPage();},130,auto);
 toggle.IsEnabled=canInstall&&!preview&&!installing&&!staged&&(!checking||auto);
 Line("uAuto",toggle);
 if(!auto){
 var modes=new[]{"uManual","uNotify"}.Select((key,i)=>{var b=Btn(T(key),()=>{store(i);BuildPage();},230,policy==i||i==1&&policy==2);b.IsEnabled=input.IsEnabled;return (UIElement)b;}).ToArray();
 Line("uMode",modes);}
 var check=Btn(T("uCheck"),()=>{if(store(policy))CheckFeed(false);else BuildPage();},258,true);
 var install=Btn(T("uInstall"),()=>CheckFeed(true),210);
 check.IsEnabled=input.IsEnabled;install.IsEnabled=input.IsEnabled&&available!=null&&canInstall;
 page.Children.Add(Row(check,install));page.Children.Add(Label(T(canInstall?"uHint":"uPortable"),13));Line("uRepo",input);
 }
 async void CheckFeed(bool install){
 if(preview||checking||exiting||staged||repo==""||install&&(!canInstall||available==null))return;
 int id=feedGeneration;string source=repo;bool manual=tab==18&&!closing;
 checking=true;feedState="uChecking";percent=-1;if(schedule!=null)schedule.Stop();
 try{
 if(manual)BuildPage();
 if(CaptureBusy){feedState="uBusy";return;}
 var item=install?available:await System.Threading.Tasks.Task.Run(()=>queryFeed(source));
 if(exiting||id!=feedGeneration)return;
 if(!install)SaveFeed(source,policy,DateTime.UtcNow.Ticks);
 available=item;if(item==null){feedState="uCurrent";return;}
 feedState="uFound";
 if(install||policy==2&&canInstall){
 if(CaptureBusy){feedState="uBusy";return;}
 ShowProgress(0);
 Action<int> progress=n=>Dispatcher.BeginInvoke(new Action(()=>{if(checking&&feedGeneration==id&&!installing)ShowProgress(n);}));
 var bytes=await System.Threading.Tasks.Task.Run(()=>retrieve(item,progress,()=>id!=feedGeneration));
 if(exiting||id!=feedGeneration)return;
 if(CaptureBusy){feedState="uBusy";return;}
 installing=true;ShowProgress(100);if(!closing&&tab==18)BuildPage();
 await applyUpdate(item,bytes);staged=true;feedState="uReady";}
 if(!exiting&&!manual&&!CaptureBusy)tray.ShowBalloonTip(5000,"Orion "+item.Tag,T(feedState),F.ToolTipIcon.Info);
 }catch{if(id==feedGeneration)feedState="uError";}finally{
 checking=installing=false;percent=-1;PlanCheck(id!=feedGeneration?25:feedState=="uBusy"?60:feedState=="uError"?900:21600);
 if(!exiting&&!closing&&tab==18)BuildPage();}
 }
}

