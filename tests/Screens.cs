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
 await Task.Delay(380);effects=false;preview=true;Build();UpdateLayout();
 foreach(int dest in new[]{0,4,18}){
 if(dest==4)Press(Buttons(body).First(b=>b.ToolTip as string==T("capture")));
 if(dest==18){Press(headerClose);Press(Buttons(body).First(b=>b.ToolTip as string==T("set")));Press(RowButton("uTitle"));}
 UpdateLayout();await Task.Delay(100);
 if(tab!=dest)throw new Exception("navigation");
 var el=dest==0?(FrameworkElement)body:drawer;
 int w=(int)el.ActualWidth+1,h=(int)el.ActualHeight+1;
 var visual=new System.Windows.Media.DrawingVisual();
 using(var dc=visual.RenderOpen())dc.DrawRectangle(new System.Windows.Media.VisualBrush(el),null,new Rect(0,0,w,h));
 var img=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,96,96,System.Windows.Media.PixelFormats.Pbgra32);
 img.Render(visual);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));using(var f=File.Create("screen"+dest+".png"))enc.Save(f);
 }
 Press(headerClose);if(tab!=1)throw new Exception("back");preview=false;Press(RowButton("uTitle"));UpdateLayout();
 Press(Buttons(page).First(b=>b.ToolTip as string==T("uNotify")));if(policy!=1)throw new Exception("policy");
 policy=0;LoadFeed();if(policy!=1)throw new Exception("settings");
 tuning=true;CheckFeed(false);if(feedState!="uBusy")throw new Exception("capture gate");
 tuning=false;Console.WriteLine("PASS menu, back, notify preference, busy gate");Environment.Exit(0);
 }catch(Exception e){Console.WriteLine(e);Environment.Exit(1);}
 }
}
