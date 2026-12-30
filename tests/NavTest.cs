using System;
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
 Button RowButton(string key){foreach(var obj in page.Children){if(obj is Button&&(string)((Button)obj).Tag==key)return (Button)obj;if(obj is TextBlock&&((TextBlock)obj).Text==T(key)){var wrap=page.Children[page.Children.IndexOf((UIElement)obj)+1] as WrapPanel;if(wrap!=null)return wrap.Children.OfType<Button>().First();}var row=obj as StackPanel;if(row==null||row.Children.Count<2)continue;var title=row.Children[0] as TextBlock;if(title!=null&&title.Text==T(key))return (Button)row.Children[1];}throw new Exception(key);}
 async Task CheckNav(){
 try{
 Console.WriteLine("tray ms "+OrionBoot.sw.ElapsedMilliseconds);
 await Task.Delay(280);
 Recorder.Destination=testDir;Recorder.ReplayDestination=testDir;var times=new System.Collections.Generic.List<long>();
 int count=0;
 Func<string,Button> find=key=>Buttons(body).First(b=>b.ToolTip as string==T(key)||b.Tag as string==key);
 Func<Button,int,Task> go=async (b,target)=>{
 var sw=System.Diagnostics.Stopwatch.StartNew();
 Press(b);
 do{await Task.Delay(12);if(sw.ElapsedMilliseconds>2200)throw new Exception("timeout "+tab+" -> "+target+" height "+drawer.ActualHeight+" opacity "+drawer.Opacity+" count "+page.Children.Count+" closed "+closing);}
 while(tab!=target||!IsVisible||(target==0?mainPanel.Opacity<.95:drawer.Opacity<.95||drawer.ActualHeight<60||page.Children.Count<2));
 await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);
 var elapsed=sw.ElapsedMilliseconds;
 if(count<4||elapsed>520)Console.WriteLine("target "+target+" ms "+elapsed);
 times.Add(elapsed);
 var v=target==0?(FrameworkElement)mainPanel:drawer;
 var visual=new System.Windows.Media.DrawingVisual();
 using(var dc=visual.RenderOpen())dc.DrawRectangle(new System.Windows.Media.VisualBrush(v),null,new Rect(0,0,300,180));
 var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(300,180,96,96,System.Windows.Media.PixelFormats.Pbgra32);
 bitmap.Render(visual);byte[] bytes=new byte[300*180*4];bitmap.CopyPixels(bytes,1200,0);
 int lightPixels=0;for(int i=0;i<bytes.Length;i+=4)if(bytes[i+2]>145)lightPixels++;
 if(lightPixels<30||v.ActualHeight<60||!v.IsVisible||body.Opacity<.5)throw new Exception("blank "+target+" pixels "+lightPixels+" dims "+v.RenderSize+" page "+page.RenderSize+" op "+v.Opacity+" body "+body.Opacity+" valid "+v.IsMeasureValid+" visible "+v.IsVisible+" scroll "+(drawer.Child==null?"none":drawer.Child.RenderSize.ToString()));
 count++;};
 for(int i=0;i<20;i++){
 theme=i%6;speed=i==0?100:200;Build();UpdateLayout();
 await go(find("capture"),4);
 foreach(int n in new[]{14,15}){await go(RowButton(n==14?"rec":"replayTitle"),n);
 preview=true;await go(RowButton("src"),7);await go(headerClose,n);preview=false;await go(RowButton("videoProfile"),16);await go(headerClose,n);
 await go(RowButton("folders"),17);await go(headerClose,n);await go(headerClose,4);}
 await go(headerClose,0);await go(find("set"),1);
 int j=0;foreach(string key in new[]{"motion2","position","lang","recordHud","themes","interfaceSounds"}){
 await go(RowButton(key),new[]{5,6,10,9,13,12}[j++]);if(tab==13){await go(RowButton("custom"),11);await go(headerClose,13);}await go(headerClose,1);}
 await go(headerClose,0);await go(find("keypage"),2);await go(find("keypage"),0);await go(find("recent"),3);await go(find("recent"),0);
 Press(find("capture"));await Task.Delay(12);await go(find("set"),1);await go(headerClose,0);
 Console.WriteLine("cycle "+i+" checks "+count);
 }
 times.Sort();Console.WriteLine("PASS median "+times[count/2]+" p95 "+times[count*95/100]+" max "+times.Last());Environment.Exit(0);
 }catch(Exception e){Console.WriteLine(e);Environment.Exit(1);}
 }
}


