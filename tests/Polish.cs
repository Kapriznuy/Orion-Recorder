using System.Windows.Input;using System.Windows.Media;using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
partial class Orion{
 string testDir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UI-"+Guid.NewGuid().ToString("N"));
 Task TestBegin(bool replay){typeof(Recorder).GetField("testSource",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(r,routes[replay?1:0]=="test-B"?16384:0);return (Task)typeof(Recorder).GetMethod("Synthetic",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(r,new object[]{Effective(replay),replay,testDir,40});}
 static async Task WaitTest(Func<bool> check,string id){for(int i=0;i<130;i++){await Task.Delay(100);if(check()){Console.WriteLine("PASS "+id);return;}}throw new Exception(id);}
 static void Press(Button b){if(!b.IsEnabled)throw new Exception("disabled "+b.ToolTip);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 static System.Collections.Generic.IEnumerable<Button> Buttons(DependencyObject o){
 if(o is Button)yield return (Button)o;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(o);i++)foreach(var b in Buttons(System.Windows.Media.VisualTreeHelper.GetChild(o,i)))yield return b;}
 Button RowButton(string key){foreach(var obj in page.Children){if(obj is Button&&(string)((Button)obj).Tag==key)return (Button)obj;if(obj is TextBlock&&((TextBlock)obj).Text==T(key)){var wrap=page.Children[page.Children.IndexOf((UIElement)obj)+1] as WrapPanel;if(wrap!=null)return wrap.Children.OfType<Button>().First();}var row=obj as StackPanel;if(row==null||row.Children.Count<2)continue;var title=row.Children[0] as TextBlock;if(title!=null&&title.Text==T(key))return (Button)row.Children[1];}throw new Exception(key+" tab="+tab+" closing="+closing);}
 void CheckMeters(){tab=1;BuildPage();var old=q.Clone();Meters();if(probeTimer!=null||bars.Any(x=>x.Width!=0)||q.Mic!=old.Mic||q.MicGain!=old.MicGain||q.SystemGain!=old.SystemGain||q.InputId!=old.InputId||q.OutputId!=old.OutputId)throw new Exception("live probe");tab=0;BuildPage();Console.WriteLine("PASS settings meters idle");}
 static System.Collections.Generic.IEnumerable<Slider> Sliders(DependencyObject o){
 if(o is Slider)yield return (Slider)o;for(int i=0;i<VisualTreeHelper.GetChildrenCount(o);i++)foreach(var s in Sliders(VisualTreeHelper.GetChild(o,i)))yield return s;}
 async Task Polish(){
 int count=0;var orig=q.Clone();int vol=volume;
 for(int l=0;l<4;l++){
 locale=l;english=l!=0;theme=l;tab=1;Build();UpdateLayout();
 foreach(string key in new[]{"motion2","position","lang","recordHud","themes","interfaceSounds"}){
 var b=RowButton(key);if(b.ActualWidth<545||!(b.Content is StackPanel)||((StackPanel)b.Content).ActualHeight>b.Height)throw new Exception("layout "+l+" "+key);
 Keyboard.Focus(b);if(!b.IsKeyboardFocused)throw new Exception("keyboard "+key);
 if(!b.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)))throw new Exception("tab");
 foreach(double scale in new[]{1.0,1.5,2.0}){
 var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)(b.ActualWidth*scale),(int)(b.Height*scale),96*scale,96*scale,PixelFormats.Pbgra32);var visual=new DrawingVisual();using(var dc=visual.RenderOpen())dc.DrawRectangle(new VisualBrush(b),null,new Rect(0,0,b.ActualWidth,b.Height));bmp.Render(visual);}
 }
 foreach(int dest in new[]{1,9,11,12,5}){
 tab=dest;BuildPage();UpdateLayout();foreach(var s in Sliders(page)){
 var current=s.Value;var fill=(Border)s.Template.FindName("fill",s);
 if(!s.IsEnabled)continue;
 for(int i=0;i<150;i++){s.Value=s.Minimum+(i*31)%((int)(s.Maximum-s.Minimum)+1);if(Math.Abs(fill.Width-(s.Width-20)*(s.Value-s.Minimum)/(s.Maximum-s.Minimum))>.01)throw new Exception("fill lag");}
 s.Focus();var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(s),Environment.TickCount,Key.Right){RoutedEvent=Keyboard.PreviewKeyDownEvent};s.RaiseEvent(key);
 var outline=(Border)s.Template.FindName("focus",s);if(outline.BorderBrush==null)throw new Exception("keyboard outline");
 s.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
 s.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonUpEvent});
 if(s.IsMouseCaptured||outline.BorderBrush!=null)throw new Exception("release");
 s.Value=current;count++;}
 }
 tab=17;ringPage=false;BuildPage();RowButton("directory");ringPage=true;BuildPage();RowButton("clipsDir");ringPage=false;
 }
 Console.WriteLine("PASS rows four locales 3 scales, sliders "+count);
 locale=0;english=false;theme=0;q=orig;volume=vol;tab=0;Build();UpdateLayout();
 int oldId=ids[0],oldK=keys[0],oldM=mods[0];ids[0]=100;keys[0]=90;mods[0]=3;
 for(int j=0;j<2;j++)foreach(var b in ((Panel)headerClose.Parent).Children.OfType<Button>().ToArray()){
 Keyboard.Focus(b);OpenHint(b,true);if(hintOwner!=b)throw new Exception("tooltip "+b.ToolTip);
 b.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseLeaveEvent});
 bool handled=false;if(j==0)HidePanel(true);else Hook(handle,0x312,new IntPtr(100),new IntPtr(0x5A0003),ref handled);
 Hook(handle,0x312,new IntPtr(100),new IntPtr(0x5A0003),ref handled);await Task.Delay(35);
 if(!handled||closing||hintOwner!=null||b.IsKeyboardFocusWithin||b.IsMouseCaptured||hintPopup.IsOpen)throw new Exception("sticky "+b.ToolTip);
 }
 ids[0]=oldId;keys[0]=oldK;mods[0]=oldM;Console.WriteLine("PASS header focus/hide/reopen");
 Recorder.Destination=Path.Combine(testDir,"MovieDir");Recorder.ReplayDestination=Path.Combine(testDir,"ReplayDir");Save();var saved=new Orion();saved.pref=pref;Recorder.Destination=Recorder.ReplayDestination="";saved.Read();
 if(!Recorder.Folder.EndsWith("MovieDir")||!Recorder.ReplayFolder.EndsWith("ReplayDir"))throw new Exception("storage");
 saved.exiting=true;saved.Close();Recorder.Destination=Recorder.ReplayDestination="";Console.WriteLine("PASS storage roundtrip");Build();UpdateLayout();}
 async Task TestSettings(){
 foreach(var b in Buttons(body))if((string)b.ToolTip==T("set")){Press(b);break;}
 await WaitTest(()=>tab==1,"gear");if(!RowButton("startup").IsEnabled||RowButton("interfaceSounds")==null)throw new Exception("settings");
 foreach(var k in new[]{"motion2","position","lang","recordHud","themes","interfaceSounds","custom"}){
 for(int i=0;i<2;i++){
 if(k=="custom")Press(RowButton("themes"));Press(RowButton(k));UpdateLayout();if(!Subpage)throw new Exception(k);
 var cross=i==0?(Button)((StackPanel)page.Children[0]).Children[1]:headerClose;Press(cross);UpdateLayout();
 if(k=="custom"&&tab==13)Press(headerClose);if(tab!=1||closing)throw new Exception("close "+k);}
 Console.WriteLine("PASS both X "+k);}
  for(int i=0;i<2;i++){Probe(i==1,new TextBlock());await Task.Delay(320);
 if(bars[i].Width<=0||bars[1-i].Width!=0)throw new Exception("probe meter "+i);
 StopProbe();if(bars[i].Width!=0||probeTimer!=null)throw new Exception("probe reset");}
 Console.WriteLine("PASS isolated synthetic probe meters");
 if(StartupState(false)!=0)throw new Exception("startup default");
 Press(RowButton("startup"));if(StartupState(false)!=1)throw new Exception("shortcut");
 Press(RowButton("interfaceSounds"));Press(RowButton("uiSound"));var slider=(Slider)((WrapPanel)RowButton("uiSound").Parent).Children[1];slider.Value=47;
 UpdateLayout();Press(Buttons(page).First(b=>b.Tag as string=="sound"&&b.Content is StackPanel));UpdateLayout();Press(Buttons(page).First(b=>b.Content.ToString()==T("cue12")));Press(headerClose);
 Press(RowButton("themes"));UpdateLayout();Press(Buttons(page).First(b=>b.Content.ToString()==T("theme3")));Press(headerClose);
 Press(RowButton("recordHud"));Press(RowButton("replayTitle"));var hr=(StackPanel)RowButton("arrangement").Parent;Press((Button)hr.Children[2]);Press(headerClose);
 Press(RowButton("lang"));UpdateLayout();Press(Buttons(page).First(b=>b.Content.ToString()=="Español"));Press(headerClose);
 for(int i=0;i<2;i++){var pick=(Button)((StackPanel)testButtons[i].Parent).Children[0];var menu=(ContextMenu)pick.Resources["RouteMenu"];if(menu.Items.Count>1)((MenuItem)menu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));}
 Press((Button)((StackPanel)page.Children[0]).Children[1]);if(tab!=0)throw new Exception("home");UpdateLayout();
 Press(Buttons(body).First(b=>b.ToolTip as string==T("keypage")));Press(RowButton("keys"));Candidate(6,75);Press(RowButton("editKey"));
 var copy=new Orion();copy.pref=pref;copy.Read();
 Console.WriteLine(string.Join(",",new object[]{copy.wide,copy.LanguageIndex,copy.theme,copy.preset,copy.volume,copy.fx,copy.StartupState(false),copy.keys[0],copy.mods[0],copy.q.InputId.Length,copy.q.OutputId.Length}));if(copy.miniReplay||!copy.wide||copy.LanguageIndex!=2||copy.theme!=3||copy.preset!=12||copy.volume!=47||!copy.fx||copy.StartupState(false)!=1||copy.keys[0]!=75||copy.mods[0]!=6||copy.q.InputId==""||copy.q.OutputId==""||copy.q.InputId!=q.InputId||copy.q.OutputId!=q.OutputId)throw new Exception("settings round trip");
 copy.exiting=true;copy.Close();using(var child=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"\""+pref+"\""){UseShellExecute=false,CreateNoWindow=true})){if(!child.WaitForExit(10000)||child.ExitCode!=0)throw new Exception("fresh process");}
 if(StartupState(true)!=0)throw new Exception("off");Console.WriteLine("PASS isolated settings + startup link toggle");fx=false;Press(headerClose);
 }
 [STAThread]public static int MainTest(){
 var app=new Application();var w=new Orion();
 var argv=Environment.GetCommandLineArgs();if(argv.Length==2){w.pref=Path.GetFullPath(argv[1]);w.Read();if(!w.wide||w.LanguageIndex!=2||w.theme!=3||w.preset!=12||w.volume!=47||!w.fx||w.StartupState(false)!=1||w.keys[0]!=75||w.mods[0]!=6||w.q.InputId==""||w.q.OutputId=="")return 4;
 Console.WriteLine("PASS second process");w.exiting=true;w.Close();return 0;}
 Directory.CreateDirectory(w.testDir);w.pref=w.testDir;
 w.q=new Quality{Height=720,Fps=15,Mbps=4,Minutes=1,SystemAudio=true,Mic=true};w.effects=false;w.fx=false;int rc=1;
 w.Loaded+=async delegate{try{await Task.Delay(300);await w.Polish();await w.TestSettings();w.miniReplay=true;
 w.routes[0]="test-A";w.routes[1]="test-B";w.ringQuality=w.q.Clone();w.ringQuality.Mbps=8;w.q.ShortSeconds=15;w.Save();
 var reload=new Orion();reload.pref=w.pref;reload.Read();
 if(reload.routes[0]!="test-A"||reload.routes[1]!="test-B"||reload.CanJoin()||reload.Effective(true).Mbps!=8||reload.Effective(false).Mbps!=4||reload.q.ReplaySeconds!=15)throw new Exception("profiles");
 reload.exiting=true;reload.Close();Console.WriteLine("PASS separate routes A/B and quality persistence "+w.testDir);
 w.Restore();w.tab=4;w.ringPage=false;w.BuildPage();foreach(int dest in new[]{15,14}){Press(w.RowButton(dest==15?"replayTitle":"rec"));w.UpdateLayout();w.RowButton("src");if(dest==15)w.RowButton("minutes");foreach(var link in new[]{"videoProfile","folders"}){Press(w.RowButton(link));w.UpdateLayout();if(link=="folders"){w.RowButton("directory");w.RowButton("clipsDir");}Press(w.headerClose);if(w.tab!=dest)throw new Exception(link);}Press(w.headerClose);if(w.tab!=4)throw new Exception("parent");Console.WriteLine("PASS section "+dest);}w.tab=0;w.Build();w.Restore();Press(w.replay);
 await WaitTest(()=>w.r.Replay&&w.r.Active&&!w.IsVisible&&!w.badge.IsVisible&&w.tray.Visible&&w.tray.Text.Contains(w.T("live"))&&w.tray.ContextMenuStrip.Items[1].Enabled,"replay only / tray");
 if(w.replayMarkWindow==null||!w.replayMarkWindow.IsVisible||w.replayMarkWindow.Width!=24)throw new Exception("mark");for(int k=0;k<6;k++){w.theme=k;w.Update();if(w.tray.Icon!=w.ringIcon)throw new Exception("theme");}w.miniReplay=false;w.Update();if(w.replayMarkWindow.IsVisible||!w.tray.Visible||w.tray.Icon!=w.ringIcon)throw new Exception("hidden mark");w.miniReplay=true;w.Update();w.ids[4]=104;bool handled=false;w.Hook(IntPtr.Zero,0x312,new IntPtr(104),IntPtr.Zero,ref handled);await WaitTest(()=>handled&&w.r.Active&&!w.r.Saving&&Directory.GetFiles(Path.Combine(w.testDir,"Replays"),"Replay*.mp4").Length==1,"hotkey");if(w.toast!=null||w.badge.IsVisible||!w.replayMarkWindow.IsVisible)throw new Exception("replay card");Console.WriteLine("PASS icon only + hidden + no card");w.Restore();await Task.Delay(1100);w.CheckMeters();if(w.indicator.IsVisible||w.badge.IsVisible)throw new Exception("panel status");
 Press(w.record);await Task.Delay(300);if(w.r.Recording||!w.r.Replay||w.caption.Text!=w.T("different"))throw new Exception("mismatch");
 Console.WriteLine("PASS mismatch no capture swap");w.routes[0]="test-B";w.ringQuality=null;Press(w.record);
 await WaitTest(()=>w.r.Shared&&w.tray.Icon==w.combinedIcon,"shared");w.HidePanel(false);
 await WaitTest(()=>w.badge.IsVisible&&!w.replayMarkWindow.IsVisible&&w.badgeText.Text.Contains("REC"),"shared REC");await Task.Delay(1000);
  if(w.r.DisplayTime.TotalSeconds>=w.r.Seconds-0.5||w.badgeText.Text.Contains(w.T("cache")))throw new Exception("clock");
 w.Restore();await Task.Delay(200);w.CheckMeters();Press(w.save);await WaitTest(()=>!w.r.Saving&&w.r.Shared,"save while REC");await Task.Delay(250);
 if(w.toast!=null||!w.status.Text.Contains("REC")||w.status.Text.Contains(w.T("live"))||w.clock.Text==""||w.buffer.IsVisible)throw new Exception("mix");
 w.HidePanel(false);await Task.Delay(400);Press(w.quick);await WaitTest(()=>!w.r.Saving&&w.r.Active&&!w.r.Recording,"replay continues");await Task.Delay(300);if(w.badge.IsVisible||!w.replayMarkWindow.IsVisible||w.tray.Text.Contains(w.T("movieSaved")))throw new Exception("badge");
 w.tray.ContextMenuStrip.Items[1].PerformClick();await WaitTest(()=>!w.r.Active&&!w.r.Saving&&Directory.GetFiles(Path.Combine(w.testDir,"Replays"),"Replay*.mp4").Length==3,"tray off saved"); await Task.Delay(400);w.Restore();Press(w.replay);await WaitTest(()=>w.r.Replay&&w.r.Active&&!w.IsVisible,"restart replay");await Task.Delay(800);w.Restore();Press(w.record);await WaitTest(()=>w.r.Shared,"restart REC");await Task.Delay(900);w.tray.ContextMenuStrip.Items[1].PerformClick();
 await WaitTest(()=>w.r.Recording&&!w.r.Replay&&!w.r.Saving,"REC remains after replay off");
 w.HidePanel(false);await Task.Delay(1200);if(!w.badge.IsVisible||!w.badgeText.Text.Contains("REC")||w.toast!=null)throw new Exception("off stole HUD");Press(w.quick);await WaitTest(()=>!w.r.Active&&!w.r.Busy&&!w.r.Saving,"stop regular only");await Task.Delay(500);
 w.routes[0]="test-A";
 w.Restore();Press(w.record);await WaitTest(()=>w.r.Recording&&w.tray.Icon==w.recordIcon,"normal");w.HidePanel(false);await WaitTest(()=>w.badge.IsVisible&&!w.replayMarkWindow.IsVisible&&w.badgeText.Text.Contains("REC"),"normal HUD");await Task.Delay(1050);w.Restore();Press(w.stop);await WaitTest(()=>!w.r.Active&&!w.r.Busy&&w.tray.Icon==w.baseIcon,"stop");rc=0;
 }catch(Exception e){Console.WriteLine(e.ToString());}finally{w.exiting=true;w.Close();app.Shutdown();}};
 app.Run(w);return rc;}}
class UiTest{[STAThread]static int Main(){return Orion.MainTest();}}












