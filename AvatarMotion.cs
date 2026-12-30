using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

sealed class AvatarMotion {
 readonly Random random=new Random();
 readonly TranslateTransform lift=new TranslateTransform(),look=new TranslateTransform(),breath=new TranslateTransform(),talk=new TranslateTransform();
 readonly RotateTransform tilt=new RotateTransform(0,36,52);
 readonly ScaleTransform lids=new ScaleTransform(1,1,18,5);
 readonly DispatcherTimer[] clocks=new DispatcherTimer[5];
 bool running, speaking;
 static TransformGroup Group(params Transform[] parts){
 var g=new TransformGroup();foreach(var p in parts)g.Children.Add(p);return g;}
 public AvatarMotion(Canvas root){
 var eyes=(FrameworkElement)root.FindName("Eyes");
 eyes.RenderTransform=Group(lids,look);
 // Keep the badge stationary. Move the original vector paths together.
 var body=new Canvas{Width=72,Height=72,RenderTransform=Group(tilt,lift,breath,talk)};
 while(root.Children.Count>1){var item=root.Children[1];root.Children.RemoveAt(1);body.Children.Add(item);}
 root.Children.Add(body);
 for(int j=0;j<clocks.Length;j++){int index=j;clocks[j]=new DispatcherTimer();
 clocks[j].Tick+=delegate{clocks[index].Stop();if(running)Tick(index);};}
 }
 void Schedule(int i,int low,int high){
 clocks[i].Stop();clocks[i].Interval=TimeSpan.FromMilliseconds(random.Next(low,high+1));clocks[i].Start();}
 public int Speed=100;public void Hover(){if(running&&!Busy()){Play(tilt,A,115,0,-5,2,0);Play(lift,Y,115,0,-3,-1,0);}}
 void Play(Animatable target,DependencyProperty property,int step,params double[] values){
 var a=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
 Timeline.SetDesiredFrameRate(a,step>500?15:30);
 for(int i=0;i<values.Length;i++)a.KeyFrames.Add(new EasingDoubleKeyFrame(values[i],KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i*step*100.0/Speed)),new SineEase{EasingMode=EasingMode.EaseInOut}));
 target.BeginAnimation(property,a);}
 static readonly DependencyProperty Y=TranslateTransform.YProperty,X=TranslateTransform.XProperty,A=RotateTransform.AngleProperty,S=ScaleTransform.ScaleYProperty;
 bool Busy(){return Math.Abs(tilt.Angle)>.01||Math.Abs(lift.Y)>.01;}
 void Tick(int i){
 switch(i){
 case 0:
 Play(breath,Y,random.Next(1400,1900),0,-1.45,0);Schedule(0,3900,5500);break;
 case 1:
 if(random.Next(6)==0)Play(lids,S,95,1,.07,1,1,.09,1);
 else Play(lids,S,95,1,.07,1);
 Schedule(1,3000,7000);break;
 case 2:
 if(!speaking&&!Busy()){double x=random.Next(2)==0?-1.25:1.25;Play(look,X,190,0,x,x,0);}
 Schedule(2,10500,22500);break;
 case 3:
 if(speaking||Busy()){Schedule(3,1200,2000);return;}
 double d=random.Next(2)==0?-1:1;
 Play(tilt,A,112,0,-4*d,4.5*d,-3*d,2*d,-.8*d,0);Schedule(3,20000,40000);break;
 case 4:
 if(speaking){Play(talk,Y,155,0,-1.6,.3,-.8,0);Schedule(4,650,940);}break;
 }}
 public void Enable(bool on,bool greet){
 if(!on){
 running=false;foreach(var timer in clocks)timer.Stop();
 foreach(var t in new[]{lift,breath,talk})t.BeginAnimation(Y,null);
 look.BeginAnimation(X,null);lids.BeginAnimation(S,null);tilt.BeginAnimation(A,null);return;}
 if(!running){
 running=true;Schedule(0,850,1450);Schedule(1,3000,7000);Schedule(2,10500,22500);Schedule(3,20000,40000);if(speaking)Tick(4);}
 if(greet){Play(tilt,A,165,0,-6,3,-1,0);Play(lift,Y,155,0,-3,0);}}
 public void Speech(bool active){
 speaking=active;clocks[4].Stop();talk.BeginAnimation(Y,null);if(active&&running)Tick(4);}
 public void Recognized(){if(running)Play(tilt,A,140,0,-4,0);}
 public void Confirm(){if(running)Play(lift,Y,135,0,0,2.4,-.8,0);}

#if MOTION_TEST
 [STAThread] static void Main(){
 var root=(Canvas)System.Windows.Markup.XamlReader.Parse(System.IO.File.ReadAllText("Chibi.xaml"));
 var m=new AvatarMotion(root);m.Enable(true,true);
 if(!m.tilt.HasAnimatedProperties)throw new Exception();
 for(int i=0;i<200;i++){m.Tick(1);m.Tick(3);
 double b=m.clocks[1].Interval.TotalMilliseconds,h=m.clocks[3].Interval.TotalMilliseconds;
 if(b<3000||b>7000||h<20000||h>40000)throw new Exception();}
 m.Recognized();m.Confirm();m.Speech(true);
 if(!m.clocks[4].IsEnabled)throw new Exception();
 m.Enable(false,false);foreach(var t in m.clocks)if(t.IsEnabled)throw new Exception();
 if(m.lids.ScaleY!=1||m.tilt.Angle!=0||m.lift.Y!=0)throw new Exception();
 m.Speech(false);m.Enable(true,false);if(!m.clocks[1].IsEnabled||m.clocks[4].IsEnabled)throw new Exception();
 Console.WriteLine("Motion OK");}
#endif
}
