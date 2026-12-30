using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
class RingCheck{
 static void Assert(bool yes,string msg){if(!yes)throw new Exception(msg);}
 static int Main(){
 var r=new Recorder();var q=new Quality{Height=720,Fps=30,Minutes=1,ShortSeconds=15,Mbps=4,SystemAudio=true,Mic=true};var dir=Path.GetFullPath("RingTest-"+Guid.NewGuid().ToString("N").Substring(0,6));Directory.CreateDirectory(dir);Console.WriteLine(dir);
 r.SaveReplay();Assert(!r.Saving,"off"); int saved=0;var proc=Process.GetCurrentProcess();var initial=proc.TotalProcessorTime;var sw=Stopwatch.StartNew();
 r.Changed+=delegate{Console.WriteLine(r.State+" "+r.Detail+" "+r.Elapsed.TotalSeconds.ToString("F2"));};
 r.Saved+=(file,s)=>{Console.WriteLine(Path.GetFileName(file)+" "+s);Interlocked.Increment(ref saved);};
 var task=r.Synthetic(q,true,dir,89);int step=0;long peak=0,cache=0;int count=0;
 while(!task.IsCompleted){Thread.Sleep(75);double s=r.Elapsed.TotalSeconds;proc.Refresh();peak=Math.Max(peak,proc.WorkingSet64);cache=Math.Max(cache,r.CacheBytes);count=Math.Max(count,r.Retained);
 if(r.Saving||!r.Active)continue;
 if(step==0&&s>5){r.StopRegular();Assert(r.Active&&r.Replay,"ordinary stop");r.SaveReplay();r.SaveReplay();step++;}
 else if(step==1&&s>9){r.StartRegular();step++;}
 else if(step==2&&s>16){Assert(r.Shared,"shared");r.SaveReplay();step++;}
 else if(step==3&&s>21){r.StopRegular();step++;}
 else if(step==4&&s>24&&r.Evicted>0){Assert(r.Active&&!r.Recording&&r.Evicted>0,"wrap");r.SaveReplay();step++;}
 else if(step==5&&s>27){r.SaveReplay();step++;}
 else if(step==6&&s>31){r.DisableReplay();step++;}
 if(sw.Elapsed.TotalSeconds>110)return 3;}
 task.Wait();Console.WriteLine("saved {0} evicted {1} cache {2} parts {3} frames {4} dropped {5} RAM {6} cpu {7:F2}",saved,r.Evicted,cache,count,r.Frames,r.Dropped,peak/1048576,(proc.TotalProcessorTime-initial).TotalSeconds*100/sw.Elapsed.TotalSeconds/Environment.ProcessorCount);
 Assert(saved==6&&step==7&&!r.Active&&!r.Saving&&r.CacheBytes==0&&Directory.GetDirectories(dir,".OrionReplay-*").Length==0,"cleanup");
 r.SaveReplay();Assert(!r.Saving,"off");r.Synthetic(q,true,dir,2).Wait();Assert(!r.Active&&r.State=="end","restart");Console.WriteLine("PASS");return 0;}}


