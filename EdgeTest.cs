using System.Windows.Input;using System;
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
 int Edges(){
 UpdateLayout();
 int x=(int)ActualWidth,y=(int)ActualHeight;
 var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(x,y,96,96,System.Windows.Media.PixelFormats.Pbgra32);
 bmp.Render(this);byte[] pixels=new byte[y*4];bmp.CopyPixels(new Int32Rect(x-1,0,1,y),pixels,4,0);
 return pixels.Where((v,i)=>i%4==3&&v>0).Count();
 }
 async Task CheckNav(){
 try{
 await Task.Delay(350);
 var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
 var always=typeof(KeyboardNavigation).GetProperty("AlwaysShowFocusVisual",flags);
 always.SetValue(null,true,null);
 ids[0]=100;keys[0]=90;mods[0]=3;bool handled=false;effects=false;
 Action hot=()=>Hook(handle,0x312,new IntPtr(100),new IntPtr(0x5A0003),ref handled);
 int total=0,fail=0;
 foreach(var sc in System.Windows.Forms.Screen.AllScreens){
 SelectPanel(Array.IndexOf(System.Windows.Forms.Screen.AllScreens.Select(v=>v.DeviceName).ToArray(),sc.DeviceName));
 for(int i=0;i<10;i++){
 theme=i%6;Build();hot();hot();await Task.Delay(50);
 if(!handled||!IsVisible||closing||!layout.IsKeyboardFocused)throw new Exception("focus "+Keyboard.FocusedElement);
 var layer=System.Windows.Documents.AdornerLayer.GetAdornerLayer(layout);var a=layer.GetAdorners(layout);int border=Edges();
 if(i==0)Console.WriteLine("x="+Left+" y="+Top+" size="+layout.RenderSize+" adorner="+(a==null?"none":a[0].GetType().Name)+" edge pixels="+border);
 if(border>0||a!=null)fail++;
 var b=Buttons(body).First(z=>z.ToolTip as string==T("set"));
 Keyboard.Focus(b);await Task.Delay(25);if(layer.GetAdorners(b)==null)throw new Exception("missing gear focus");
 Press(b);await Task.Delay(25);if(tab!=1||drawer.ActualHeight<100)throw new Exception("settings");
 Press(headerClose);if(tab!=0)throw new Exception("close");
 total++;
 }}
 Console.WriteLine("total "+total+" artifacts "+fail);Environment.Exit(fail==0?0:2);
 }catch(Exception e){Console.WriteLine(e);Environment.Exit(1);}
 }
}
