using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Storage;
using Windows.Media;
using Windows.Media.Core;
using Windows.Media.Transcoding;
using Windows.Media.MediaProperties;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.Foundation;
public class Quality {
 public string InputId="",OutputId="";public int Height=1080,Fps=60,Mbps=16;public bool Gpu=true,SystemAudio=true,Mic;public int ShortSeconds;
 public int ReplaySeconds{get{return ShortSeconds>0?ShortSeconds:60*Minutes;}}
 public int Minutes=5,SystemGain=100,MicGain=100;
 public Quality Clone(){return (Quality)MemberwiseClone();}
 public bool Valid(){return (ShortSeconds==0||ShortSeconds==15||ShortSeconds==30)&&Minutes>=1&&Minutes<=10&&new[]{720,1080,1440}.Contains(Height)&&new[]{15,30,60,120}.Contains(Fps)&&Mbps>=4&&Mbps<=80&&(Gpu||(Height<=1080&&Fps<=30));}
}
public sealed partial class Recorder {
 public static string Destination="";public static string Folder{get{return Destination!=""?Destination:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"Orion");}}
 public static string ReplayDestination="";public static string ReplayFolder{get{return ReplayDestination!=""?ReplayDestination:Path.Combine(Folder,"Replays");}} public string State="ready",Source="",Detail="";
 public bool Active{get;private set;}public bool Busy{get;private set;}public volatile bool Saving;
 public volatile bool Paused,Replay;
 public event Action Changed;public int SessionId{get;private set;} public volatile bool StopSaved;
 public TimeSpan Elapsed{get{return clock.Elapsed;}}
 public int Dropped,Frames,Duplicates,Rejected,Received;
 public long CacheBytes;
 public double Seconds{get{lock(files)return Math.Min(Limit,parts.Sum(p=>p.Seconds)+(Replay?Math.Max(0,Elapsed.TotalSeconds-baseTime):0));}}
 readonly Stopwatch clock=new Stopwatch();
 readonly object gate=new object();
 GraphicsCaptureSession session;GraphicsCaptureItem item;Direct3D11CaptureFramePool pool;IDirect3DDevice device;
 volatile Mixer mixer;
 public int SystemPeak{get{var m=mixer;return m==null?0:m.Left;}}
 public int MicPeak{get{var m=mixer;return m==null?0:m.Right;}}
 public bool Silent{get{var m=mixer;return m!=null&&!m.Audible&&Elapsed.TotalSeconds>4;}}
 public void Gains(int sys,int mic){var m=mixer;if(m!=null){m.SystemGain=sys;m.MicGain=mic;}}
 int Limit{get{return q==null?300:q.ReplaySeconds;}}
 public volatile string LastFile,CurrentFile,ExportFile;
 public event Action<string,double> Saved,MovieSaved;
  volatile GraphicsCaptureItem prepared;
 GraphicsCaptureItem[] selections=new GraphicsCaptureItem[2];
 public void DropSelection(bool replay){int i=replay?1:0;var old=selections[i];selections[i]=null;if(old!=null&&old!=prepared)old.Closed-=Forget;}
 public void CommitSelection(bool replay){DropSelection(replay);selections[replay?1:0]=prepared;}
 public string SelectionName(bool replay){try{return selections[replay?1:0].DisplayName;}catch{return "";}}
 public bool UseSelection(bool replay){ClearSource();prepared=selections[replay?1:0];return Selected!="";}
 public string Dimensions{get{try{return prepared.Size.Width+" × "+prepared.Size.Height;}catch{return "";}}}
 public string Selected{get{try{var s=prepared;return s==null?"":s.DisplayName;}catch{return "";}}}
 [System.Runtime.InteropServices.ComImport,System.Runtime.InteropServices.Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
 interface CaptureFactory {
 void CreateForWindow(IntPtr hwnd,ref Guid iid,[System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.IInspectable)]out object result);
 void CreateForMonitor(IntPtr monitor,ref Guid iid,[System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.IInspectable)]out object result);}
 static CaptureFactory Factory(){
 return (CaptureFactory)System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));}
 public static bool CanTarget{get{try{return GraphicsCaptureSession.IsSupported()&&Factory()!=null;}catch{return false;}}}
 public bool Target(IntPtr target,bool monitor){
 if(target==IntPtr.Zero||Active||Busy||Saving||Requesting||!CanTarget)return false;
 try{var factory=Factory();Guid iid=new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");object result;
 if(monitor)factory.CreateForMonitor(target,ref iid,out result);else factory.CreateForWindow(target,ref iid,out result);
 var selected=(GraphicsCaptureItem)result;
 if(selected.Size.Width<1||selected.Size.Height<1)return false;
 selected.Closed+=Forget;ClearSource();prepared=selected;return true;
 }catch{return false;}}
 public void SourceError(Exception error,Quality profile,bool replay){
 if(Active||Saving||Busy)return;SessionId++;q=profile.Clone();Stage="source";LastReplay=replay;Frames=Dropped=0;CodecFailure="";Detail=error.HResult.ToString("X8");LogResult(FailureAt(Stage,error.HResult));Notify(Problem);}
 public async Task<bool> SelectSource(IntPtr hwnd){

 if(Active||Busy||Saving)return false;Busy=true;
 try{var p=new GraphicsCapturePicker();((InitializeWindow)(object)p).Initialize(hwnd);
 var s=await Await(p.PickSingleItemAsync());if(s!=null){ClearSource();prepared=s;s.Closed+=Forget;return true;}return false;}
 finally{Busy=false;}}
 void Forget(GraphicsCaptureItem s,object o){if(prepared==s)prepared=null;for(int i=0;i<2;i++)if(selections[i]==s)selections[i]=null;}
 public void ClearSource(){var old=prepared;prepared=null;if(old!=null&&!selections.Contains(old))old.Closed-=Forget;}
 static long UInt32BE(BinaryReader r){return (uint)System.Net.IPAddress.NetworkToHostOrder(r.ReadInt32());}
 static void Tracks(BinaryReader reader,long end,ref int found){
 var stream=reader.BaseStream;
 while(stream.Position+8<=end){
 long start=stream.Position,size=UInt32BE(reader);var type=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));
 if(size==1)size=System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt64());
 if(size==0)size=end-start;
 if(size<stream.Position-start||size>end-start)throw new InvalidDataException();
 if(type=="moov"||type=="trak"||type=="mdia")Tracks(reader,start+size,ref found);
 if(type=="hdlr"&&stream.Position+12<=start+size){
 stream.Position+=8;var codec=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));found|=codec=="vide"?1:codec=="soun"?2:0;}
 stream.Position=start+size;}}
 void Complete(string file,double duration){Validate(file,duration);ReportSaved(file,duration);}
 void Validate(string file,double duration){
 int found=0;using(var reader=new BinaryReader(File.OpenRead(file)))Tracks(reader,reader.BaseStream.Length,ref found);
 if((found&1)==0)throw new InvalidDataException();
 if((q.Mic||q.SystemAudio)&&(found&2)==0){if(!segmented)failure="missingAudio";throw new InvalidDataException();}
 
 if(duration<=0||new FileInfo(file).Length<1024)throw new IOException();
 }
 void ReportSaved(string file,double duration,bool replayClip=false){if(!replayClip){var movieHandler=MovieSaved;if(movieHandler!=null)movieHandler(file,duration);}LastFile=file;var handler=Saved;if(handler!=null)handler(file,duration);}
 public static async Task<Tuple<double,byte[]>> Metadata(string path){
 var f=await Await(StorageFile.GetFileFromPathAsync(path));
 var v=await Await(f.Properties.GetVideoPropertiesAsync());byte[] data=null;
 try{using(var t=await Await(f.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.VideosView,160))){
 if(t!=null&&t.Size<2000000)using(var d=new DataReader(t.GetInputStreamAt(0))){var n=await Await(d.LoadAsync((uint)t.Size));data=new byte[n];d.ReadBytes(data);}}}catch{}
 return Tuple.Create(v.Duration.TotalSeconds,data);}

 volatile bool stopping,split;
 volatile string failure;
 Quality q;int width,height;double baseTime;
 string cache,folder,clipFolder;
 Task worker;
 bool test;int testDuration;
 readonly List<VideoFrame> patterns=new List<VideoFrame>();
 class Frame {
 public Direct3D11CaptureFrame Native;public IDirect3DSurface Surface;
 public int Uses=1;
 public void Release(){if(Interlocked.Decrement(ref Uses)==0&&Native!=null)Native.Dispose();}
 }
 volatile Frame latest;long serial,used;
 void Arrived(Direct3D11CaptureFramePool sender,object unused){
 try{lock(gate){
 if(sender!=pool||stopping)return;
 var frame=sender.TryGetNextFrame();if(frame==null)return;
 if(Paused){frame.Dispose();return;}
 Received++;
 var size=frame.ContentSize;
 if(size.Width<=0||size.Height<=0){frame.Dispose();return;}
 if(size.Width!=width||size.Height!=height){
 frame.Dispose();width=size.Width;height=size.Height;
 sender.Recreate(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,3,size);return;}
 if(serial!=used)Rejected++;
 var old=latest;latest=new Frame{Native=frame,Surface=frame.Surface};serial++;if(old!=null)old.Release();}}
 catch{Fail("failed");}}
 void Closed(GraphicsCaptureItem s,object unused){if(s==item)stopping=true;}
 void Fail(string id){failure=id;stopping=true;}
 static Task WaitRun(IAsyncActionWithProgress<double> op){
 var t=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
 op.Completed=(a,s)=>{try{a.GetResults();t.TrySetResult(true);}catch(Exception e){t.TrySetException(e);}};return t.Task;}
 static Task WaitCopy(IAsyncAction op){
 var t=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
 op.Completed=(a,s)=>{try{a.GetResults();t.TrySetResult(true);}catch(Exception e){t.TrySetException(e);}};return t.Task;}
 async Task Patterns(){
 width=1920;height=1080;var raw=new byte[width*height*4];
 for(int n=0;n<4;n++){
 if(n==1){width=1280;height=720;}else if(n==2){width=1600;height=900;}else{width=1920;height=1080;}
 for(int i=0;i<width*height*4;i+=4){int x=i/4%width,y=i/4/width;raw[i]=(byte)((x+n*20)%256);raw[i+1]=(byte)(y%256);raw[i+2]=(byte)((x/80+y/80+n)%2*200);if(x<22||y<22||x>=width-22||y>=height-22)raw[i]=raw[i+1]=raw[i+2]=255;raw[i+3]=255;}
 {var data=new Windows.Storage.Streams.Buffer((uint)(width*height*4));data.Length=data.Capacity;IntPtr ptr;((ByteAccess)(object)data).Buffer(out ptr);System.Runtime.InteropServices.Marshal.Copy(raw,0,ptr,(int)data.Length);
 using(var bmp=SoftwareBitmap.CreateCopyFromBuffer(data,BitmapPixelFormat.Bgra8,width,height))
 using(var image=VideoFrame.CreateWithSoftwareBitmap(bmp)){
 var f=VideoFrame.CreateAsDirect3D11SurfaceBacked(DirectXPixelFormat.B8G8R8A8UIntNormalized,width,height,device);
 await WaitCopy(image.CopyToAsync(f));patterns.Add(f);}}}}
 void Notify(string state){State=state;if(Changed!=null)Changed();}
 bool direct;string surfaceError="";public bool DirectSurface{get{return direct;}}internal int testSource=0;
 internal Task Synthetic(Quality quality,bool replay,string path,int duration){
 test=true;testDuration=duration;return Begin(IntPtr.Zero,quality,replay,path);}
 public async Task Begin(IntPtr hwnd,Quality quality,bool replay,string path=null,bool requireSelection=false){
 if(Busy||Active||Saving||Requesting)return;
 SessionId++;StopSaved=false;q=quality.Clone();Stage="profile";CodecFailure="";LastReplay=replay;Problem=Detail="";Frames=Dropped=0;
 if(!q.Valid()){LogResult("profile");Notify("profile");return;}
 
 disableAfterSave=false;keepCache=false;segmented=replay;shared=false;cut=0;Evicted=0;movie.Clear();exportTask=Task.FromResult(false);context=SynchronizationContext.Current;Busy=true;stopping=Paused=split=false;failure=null;Detail="";Source="";clock.Reset();Dropped=Frames=Received=Rejected=Duplicates=0;CacheBytes=serial=used=0;parts.Clear();baseTime=0;
 Notify("pick");
 try{
 Stage="storage";folder=path??Folder;clipFolder=path==null?ReplayFolder:Path.Combine(folder,"Replays");
 long reserve=64L*1024*1024+q.Mbps*125000L*5;
 CheckDirectory(folder,reserve);if(replay)CheckDirectory(clipFolder,reserve);
 Stage="source";
 if(!test){
 item=prepared;if(item!=null){try{if(item.Size.Width<1)item=null;}catch{item=null;}if(item==null)ClearSource();}if(item==null&&requireSelection){failure="again";return;}if(item==null){var picker=new GraphicsCapturePicker();((InitializeWindow)(object)picker).Initialize(hwnd);
 item=await Await(picker.PickSingleItemAsync());if(item==null){failure="cancel";return;}}
 if(!GraphicsCaptureSession.IsSupported()||item.Size.Width<=0||item.Size.Height<=0){failure="srcError";return;}width=item.Size.Width;height=item.Size.Height;Source=item.DisplayName;await RefreshBorderPermission();
 }
 Stage="device";device=Device();direct=q.Gpu;surfaceError="";
 Stage="encoder";await CheckEncoder();Stage="capture";
 if(test){await Patterns();Source="Synthetic";}
 else{
 pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,3,item.Size);
 session=pool.CreateCaptureSession(item);ConfigureNextSession();pool.FrameArrived+=Arrived;item.Closed+=Closed;}
 Replay=replay;
 if(replay){ownedParts.Clear();Directory.CreateDirectory(clipFolder);cache=Path.Combine(folder,".OrionReplay-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(cache);}
 if(q.Mic||q.SystemAudio){
 try{Stage="audio";if(!test)CheckAudio(q,SoundInput.List);mixer=new Mixer(q,test);}
 catch(Exception error){Detail=error.HResult.ToString("X8");failure="audioerr";return;}}
 Stage="capture";if(session!=null)session.StartCapture();
 clock.Start();Active=true;Busy=false;
 Notify(replay?"live":"record");
 worker=Task.Run((Func<Task>)Write);await worker;
 }catch(Exception ex){if(!test&&Stage=="source")ClearSource();if(Detail=="")Detail=ex.HResult.ToString("X8");failure=failure??FailureAt(Stage,ex.HResult);}
 finally{
 stopping=true;clock.Stop();ReleaseSource();
 foreach(var f in patterns)f.Dispose();patterns.Clear();
 if(device!=null)device.Dispose();device=null;
 Busy=true;
 if(split){Saving=false;split=false;failure=failure??"bad";}
 
 Cleanup();CurrentFile=null;Active=Paused=Busy=Replay=shared=false;Source="";
 LogResult(failure);Notify(failure??(Saving?"writing":replay?"end":"done"));}}
 void ReleaseSource(){
 var m=mixer;mixer=null;if(m!=null)m.Dispose();
 if(item!=null)item.Closed-=Closed;
 try{if(session!=null)session.Dispose();}catch{}session=null;
 var old=pool;lock(gate){pool=null;if(latest!=null)latest.Release();latest=null;}
 if(old!=null){old.FrameArrived-=Arrived;old.Dispose();}item=null;}
 public void Stop(){if(!Active||stopping)return;stopping=true;clock.Stop();Busy=true;ReleaseSource();Notify("finishing");}
 public void Pause(){if(!Active||segmented||stopping)return;Paused=!Paused;if(mixer!=null)mixer.Pause(Paused);if(Paused)clock.Stop();else clock.Start();Notify(Paused?"pause":"record");}
 bool WaitFor(long target){
 while(!stopping){
 if(test&&clock.Elapsed.TotalSeconds>=testDuration){stopping=true;break;}
 if(segmented&&((split&&(cut!=1||disableAfterSave)&&clock.Elapsed.TotalSeconds-baseTime>.35)||clock.Elapsed.TotalSeconds-baseTime>=Segment))break;
 long ms=(target-clock.Elapsed.Ticks)/10000;
 if(!Paused&&ms<=0)return true;
 Thread.Sleep(Paused?12:(int)Math.Min(8,Math.Max(1,ms)));}
 return false;}
 const int Segment=2;
 double replayMark;
 sealed class Surfaces:IDisposable {
 readonly Dictionary<VideoFrame,IBuffer> buffers=new Dictionary<VideoFrame,IBuffer>();
 public IBuffer Pixels(VideoFrame f){IBuffer data;lock(available){if(!buffers.TryGetValue(f,out data)){var b=f.SoftwareBitmap;buffers[f]=data=new Windows.Storage.Streams.Buffer((uint)(b.PixelWidth*b.PixelHeight*3/2));}}f.SoftwareBitmap.CopyToBuffer(data);return data;}
 readonly Stack<VideoFrame> available=new Stack<VideoFrame>();int created;bool closed;
 public VideoFrame Rent(Recorder owner){lock(available){
 int waits=0;while(!closed&&!owner.stopping&&available.Count==0&&created>=6){if(++waits>150)throw new TimeoutException();Monitor.Wait(available,15);}
 if(closed||owner.stopping)return null;
 while(available.Count>0){var slot=available.Pop();if(owner.direct||slot.SoftwareBitmap!=null)return slot;slot.Dispose();created--;}created++;try{
 if(owner.direct)return VideoFrame.CreateAsDirect3D11SurfaceBacked((DirectXPixelFormat)103,owner.q.Height*16/9,owner.q.Height,owner.device);return new VideoFrame(BitmapPixelFormat.Nv12,owner.q.Height*16/9,owner.q.Height);}catch{created--;throw;}}}
 public void Reject(VideoFrame f){lock(available){created--;f.Dispose();Monitor.PulseAll(available);}}
 public void Give(VideoFrame f){lock(available){if(closed)f.Dispose();else available.Push(f);Monitor.PulseAll(available);}}
 public void Dispose(){lock(available){closed=true;buffers.Clear();while(available.Count!=0)available.Pop().Dispose();Monitor.PulseAll(available);}}}
 MediaStreamSource NewInput(){ var input=VideoEncodingProperties.CreateUncompressed(MediaEncodingSubtypes.Nv12,(uint)(q.Height*16/9),(uint)q.Height);
 input.FrameRate.Numerator=(uint)q.Fps;input.FrameRate.Denominator=1;
 var video=new VideoStreamDescriptor(input);bool audio=q.SystemAudio||q.Mic;
 var src=audio?new MediaStreamSource(video,new AudioStreamDescriptor(AudioEncodingProperties.CreatePcm(48000,2,16))):new MediaStreamSource(video);
 src.BufferTime=TimeSpan.Zero;src.CanSeek=false;
return src;}
 MediaEncodingProfile NewProfile(){ var profile=MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD1080p);
 if(!q.SystemAudio&&!q.Mic)profile.Audio=null;else profile.Audio=AudioEncodingProperties.CreateAac(48000,2,160000);
 profile.Video.Width=(uint)(q.Height*16/9);profile.Video.Height=(uint)q.Height;profile.Video.FrameRate.Numerator=(uint)q.Fps;profile.Video.FrameRate.Denominator=1;profile.Video.Bitrate=(uint)q.Mbps*1000000;
return profile;}
 async Task CheckEncoder(){
 using(var stream=new InMemoryRandomAccessStream()){
 var tc=new MediaTranscoder{HardwareAccelerationEnabled=q.Gpu,AlwaysReencode=true};
 var p=await Await(tc.PrepareMediaStreamSourceTranscodeAsync(NewInput(),stream,NewProfile()));
 if(!p.CanTranscode){CodecFailure=p.FailureReason.ToString();throw new InvalidOperationException(CodecFailure);}}}
 async Task EncodeFrames(string file,Surfaces copies){
 var src=NewInput(); var code=test?new byte[q.Height*16/9*16]:null;long at=0,vt=0,origin=(long)(baseTime*10000000);
 TypedEventHandler<MediaStreamSource,MediaStreamSourceStartingEventArgs> started=(s,e)=>e.Request.SetActualStartPosition(TimeSpan.Zero);src.Starting+=started;
 TypedEventHandler<MediaStreamSource,MediaStreamSourceSampleRequestedEventArgs> request=(s,e)=>{
 var req=e.Request;
 var deferral=req.GetDeferral();
 ThreadPool.QueueUserWorkItem(_=>{
 try{
 if(req.StreamDescriptor is AudioStreamDescriptor){
 if(!WaitFor(origin+at+200000))return;var m=mixer;if(m==null)return;
 IBuffer samples;try{samples=m.Read();}catch(Exception err){Stage="audio";Detail=err.HResult.ToString("X8");Fail("audioerr");return;}var pcm=MediaStreamSample.CreateFromBuffer(samples,TimeSpan.FromTicks(at));pcm.Duration=TimeSpan.FromTicks(200000);at+=200000;req.Sample=pcm;return;}
 long expected=Math.Max(0,(clock.Elapsed.Ticks-origin)*q.Fps/10000000);
 // Let the encoder catch up after a segment rollover, bounded to 200 ms.
 if(expected>vt+Math.Max(2,q.Fps/5)){Dropped+=(int)(expected-vt);vt=expected;}
 long stamp=vt*10000000/q.Fps;if(!WaitFor(origin+stamp))return;
 if(!test){while(!stopping&&latest==null){if(clock.Elapsed.TotalSeconds>5){Fail("noFrames");return;}Thread.Sleep(3);}}
 Frame f;
 lock(gate){
 if(stopping)return;
 if(test){f=new Frame{Surface=patterns[Frames%4].Direct3DSurface};Received++;}
 else{f=latest;if(f==null)return;Interlocked.Increment(ref f.Uses);if(used==serial)Duplicates++;used=serial;}}
 VideoFrame output=null;MediaStreamSample sample;
 try{
 using(var inputFrame=VideoFrame.CreateWithDirect3D11Surface(f.Surface)){
 for(;;){
 bool gpu=direct;
 try{
 output=copies.Rent(this);if(output==null)return;
 WaitCopy(inputFrame.CopyToAsync(output)).GetAwaiter().GetResult();
 if(gpu)sample=MediaStreamSample.CreateFromDirect3D11Surface(output.Direct3DSurface,TimeSpan.FromTicks(stamp));
 else{
 var data=copies.Pixels(output);
 if(test){int stride=q.Height*16/9;for(int n=0;n<code.Length;n++)code[n]=(byte)((((Frames+testSource)>>((n%stride)*16/stride))&1)==0?32:220);
 IntPtr bytes;((ByteAccess)(object)data).Buffer(out bytes);System.Runtime.InteropServices.Marshal.Copy(code,0,IntPtr.Add(bytes,stride*32),code.Length);}
 sample=MediaStreamSample.CreateFromBuffer(data,TimeSpan.FromTicks(stamp));}
 break;
 }catch(Exception err){
 if(output!=null){copies.Reject(output);output=null;}
 if(!gpu||stopping)throw;direct=false;surfaceError=err.HResult.ToString("X8");
 }
 }
 }
 }finally{f.Release();} TypedEventHandler<MediaStreamSample,object> done=null;done=(a,b)=>{a.Processed-=done;copies.Give(output);};sample.Processed+=done;sample.Duration=TimeSpan.FromTicks((vt+1)*10000000/q.Fps-stamp);vt++;Frames++;req.Sample=sample;
 }catch(Exception ex){Detail=ex.HResult.ToString("X8");Fail("failed");}finally{deferral.Complete();}});};
 src.SampleRequested+=request;try{
 Stage="output";var profile=NewProfile(); var target=await Await(StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(file)));
 var dest=await Await(target.CreateFileAsync(Path.GetFileName(file),CreationCollisionOption.FailIfExists));
 using(var stream=await Await(dest.OpenAsync(FileAccessMode.ReadWrite))){
 Stage="encoder";var tc=new MediaTranscoder{HardwareAccelerationEnabled=q.Gpu,AlwaysReencode=true};
 var p=await Await(tc.PrepareMediaStreamSourceTranscodeAsync(src,stream,profile));if(!p.CanTranscode){CodecFailure=p.FailureReason.ToString();throw new InvalidOperationException(CodecFailure);}
 if(Frames==0&&!Paused&&!stopping)clock.Restart();Stage="stream";await WaitRun(p.TranscodeAsync());}
 lastDuration=(double)vt/q.Fps;}finally{src.SampleRequested-=request;src.Starting-=started;}
 }

 [System.Runtime.InteropServices.ComImport,System.Runtime.InteropServices.Guid("905A0FEF-BC53-11DF-8C49-001E4FC686DA"),System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
 interface ByteAccess{void Buffer(out IntPtr ptr);}
 double lastDuration;
 sealed class Part {public string File;public double Seconds;public long Bytes;public int Pins;public bool InRing;}
 readonly List<Part> parts=new List<Part>(),movie=new List<Part>();
 const long MaxBytes=3300L*1024*1024;
 readonly object files=new object();readonly HashSet<string> ownedParts=new HashSet<string>();
 SynchronizationContext context;
 void Post(string state){int sessionId=SessionId;if(context!=null)context.Post(_=>{if(sessionId==SessionId&&Active&&!Busy)Notify(state);},null);else if(Active&&!Busy)Notify(state);}
 string Name(string prefix){return prefix+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,6)+".mp4";}
 bool segmented;volatile bool shared;int cut;
 double movieStart;
 Task exportTask=Task.FromResult(false);
 public bool Segmented{get{return segmented&&Active;}}
 public bool Recording{get{return Active&&(!segmented||shared);}}
 public bool Shared{get{return Active&&Replay&&shared;}}
 public TimeSpan DisplayTime{get{return shared?TimeSpan.FromSeconds(Math.Max(0,Elapsed.TotalSeconds-movieStart)):Elapsed;}}
 public int Retained{get{lock(files)return parts.Count;}}
 public int Evicted{get;private set;}
 void Drop(Part p){p.InRing=false;CacheBytes-=p.Bytes;Evicted++;if(p.Pins==0){File.Delete(p.File);ownedParts.Remove(p.File);}}
 void Trim(){
 while(parts.Count>0&&(!Replay||CacheBytes>MaxBytes||parts.Count>1&&parts.Sum(p=>p.Seconds)-parts[0].Seconds>=Limit)){
 var first=parts[0];Drop(first);parts.RemoveAt(0);}}
 void ReleasePart(Part p){if(--p.Pins==0&&!p.InRing){File.Delete(p.File);ownedParts.Remove(p.File);}}
 void QueueCut(int action){
 lock(files){
 if(!Active||stopping||Busy||Saving||!segmented)return;
 if((action==1||action==4)&&!Replay||action==2&&(!Replay||shared)||action==3&&!shared)return;
 if(action==1||action==4)replayMark=clock.Elapsed.TotalSeconds;
 disableAfterSave=action==4;cut=action;Saving=true;split=true;}
 Notify(action==1||action==4?"saving":action==2?"joining":"finishing");}
 public void SaveReplay(){QueueCut(1);}
 public void StartRegular(){QueueCut(2);}
 public void StopRegular(){if(!Recording)return;if(!segmented||!Replay)Stop();else QueueCut(3);}
 public void DisableReplay(){
 lock(files){if(!Active||!Replay||stopping)return;if(Saving){if(split&&cut==1){replayMark=clock.Elapsed.TotalSeconds;disableAfterSave=true;}return;}}
 QueueCut(4);}
 void FinalizeMovie(){
 if(movie.Count==0){shared=false;return;}
 var batch=movie.ToArray();movie.Clear();shared=false;Saving=true;
 exportTask=Task.Run(()=>Export(batch,false));}
 async Task Write(){Exception error=null;try{await Segments();}catch(Exception ex){error=ex;}stopping=true;clock.Stop();await exportTask;if(shared){FinalizeMovie();await exportTask;}if(error!=null)throw error;}
 async Task Segments(){using(var copies=new Surfaces()){await WriteSegments(copies);}}
 async Task WriteSegments(Surfaces copies){
 while(!stopping){
 var path=Path.Combine(segmented?cache:folder,Name("Orion"));
 Stage="output";CurrentFile=path;if(segmented)lock(files)ownedParts.Add(path);int initial=Frames;
 try{await EncodeFrames(path,copies);}catch{
 if(!segmented||!stopping||Frames!=initial||split)throw;
 if(File.Exists(path))File.Delete(path);break;}
 if(!segmented){if(Frames==initial&&failure==null)failure="noFrames";if(failure==null)Complete(path,lastDuration);return;}
 if(Frames==initial){if(File.Exists(path))File.Delete(path);if(!stopping)Fail("noFrames");break;}
 string update=null;
 lock(files){
 var part=new Part{File=path,Seconds=lastDuration,Bytes=new FileInfo(path).Length,InRing=Replay};
 if(part.Bytes<1024)throw new IOException();
 if(shared){part.Pins++;movie.Add(part);}
 if(Replay){parts.Add(part);CacheBytes+=part.Bytes;}
 baseTime+=part.Seconds;
 if(split){
 int action=cut;cut=0;split=false;
 if((action==1||action==4)&&parts.Count>0){
 var batch=parts.ToArray();foreach(var p in batch)p.Pins++;
 double end=Math.Min(batch.Sum(p=>p.Seconds),batch.Sum(p=>p.Seconds)-(baseTime-replayMark));
 if(disableAfterSave&&!shared){stopping=true;clock.Stop();}
 exportTask=Task.Run(()=>Export(batch,true,end));}
 else if(action==2&&!stopping){shared=true;movieStart=baseTime;Saving=false;update="both";}
 else if(action==3&&movie.Count!=0)FinalizeMovie();
 else{Saving=false;update=action==1?"badlive":"live";}
 }
 if(Replay)Trim();}
 if(update!=null)Post(update);
 }}
 void Export(Part[] batch,bool replayFile,double end=0){
 bool ok=false;string tmp=null;
 try{
 if(batch.Length==0)throw new IOException(); double duration=replayFile?end:batch.Sum(p=>p.Seconds);if(duration<=0)throw new InvalidDataException();
 double skip=replayFile?Math.Max(0,duration-Limit):0;
 var target=ExportFile=Path.Combine(replayFile?clipFolder:folder,Name(replayFile?"Replay":"Orion"));
 tmp=target+".part.mp4";
 Joiner.Join(batch,tmp,skip,duration); Validate(tmp,duration-skip);File.Move(tmp,target);if(replayFile&&disableAfterSave||!replayFile&&stopping)StopSaved=true;ReportSaved(target,duration-skip,replayFile);ok=true;
 }catch(Exception ex){Detail=ex.HResult.ToString("X8");if(!replayFile){Fail("movieError");}else if(stopping)failure="bad";}
 finally{
 if(tmp!=null)try{File.Delete(tmp);}catch{}
 lock(files){if(!ok&&!replayFile)foreach(var part in batch){try{var path=Path.Combine(cache,"Recovery_"+Path.GetFileName(part.File));File.Move(part.File,path);}catch{part.Pins++;keepCache=true;}}foreach(var part in batch)try{ReleasePart(part);}catch{Fail("disk");}bool off=replayFile&&disableAfterSave;if(off){disableAfterSave=false;Replay=false;try{Trim();}catch{Fail("disk");}}ExportFile=null;Saving=false;}
 if(!stopping)Post(ok?(replayFile?(Replay?"savedlive":"saved"):"movieSaved"):(replayFile?(Replay?"badlive":"bad"):"movieError"));}}
 volatile bool disableAfterSave;bool keepCache;void Cleanup(){lock(files){if(!keepCache&&cache!=null&&Directory.Exists(cache)&&Path.GetFileName(cache).StartsWith(".OrionReplay-")){
 try{foreach(var f in ownedParts)File.Delete(f);ownedParts.Clear();if(!Directory.EnumerateFileSystemEntries(cache).Any())Directory.Delete(cache);}catch{failure=failure??"cacheError";}}
 parts.Clear();movie.Clear();CacheBytes=0;cache=null;}}
}



// Remux only the H.264/AAC files emitted by our Windows MediaTranscoder.
// Carry the compressed payload over unchanged. Decode preroll is hidden by elst.
public sealed partial class Recorder {
 static class Joiner {
 static void Need(bool ok){if(!ok)throw new InvalidDataException("Orion MP4");}
 static uint U(byte[] b,int i){return (uint)(b[i]<<24|b[i+1]<<16|b[i+2]<<8|b[i+3]);}
 static void Put(Stream s,long n){s.WriteByte((byte)(n>>24));s.WriteByte((byte)(n>>16));s.WriteByte((byte)(n>>8));s.WriteByte((byte)n);}
 static void Wide(Stream s,long n){Put(s,n>>32);Put(s,n);}
 static byte[] Bytes(Action<Stream> write){using(var s=new MemoryStream()){write(s);return s.ToArray();}}
 static void Add(Stream s,byte[] a){s.Write(a,0,a.Length);}
 static byte[] Box(string type,params byte[][] data){return Bytes(s=>{Put(s,8+data.Sum(x=>x.Length));Add(s,System.Text.Encoding.ASCII.GetBytes(type));foreach(var d in data)Add(s,d);});}
 static byte[] Data(byte[] a,string type,int n=0){
 for(int i=0;i+8<=a.Length;){int size=(int)U(a,i);Need(size>=8&&size<=a.Length-i);
 if(System.Text.Encoding.ASCII.GetString(a,i+4,4)==type&&n--==0){var b=new byte[size-8];System.Buffer.BlockCopy(a,i+8,b,0,b.Length);return b;}i+=size;}return null;}
 static byte[] Read(FileStream f,string name){
 var head=new byte[8];f.Position=0;
 while(f.Read(head,0,8)==8){int n=(int)U(head,0);Need(n>=8&&f.Position+n-8<=f.Length);
 if(System.Text.Encoding.ASCII.GetString(head,4,4)==name){Need(n<16777216);var b=new byte[n-8];Need(f.Read(b,0,b.Length)==b.Length);return b;}f.Position+=n-8;}throw new InvalidDataException();}
 static byte[] Header(string type,byte[] h,long duration){
 Need(h[0]==0);int pos=type=="tkhd"?20:16;
 return Box(type,Bytes(s=>{Put(s,U(h,0)|0x1000000);Wide(s,U(h,4));Wide(s,U(h,8));s.Write(h,12,pos-12);Wide(s,duration);s.Write(h,pos+4,h.Length-pos-4);}));}
 static int[] Times(byte[] b,int n){
 int[] result=new int[n];if(b==null)return result;int k=0;
 for(int i=8;i<b.Length;i+=8){int count=(int)U(b,i);Need(count>0&&count<=n-k);int d=(int)U(b,i+4);while(count-->0)result[k++]=d;}
 Need(k==n);return result;}
 static byte[] Runs(string name,List<int> values){
 return Box(name,Bytes(s=>{Put(s,values.Any(v=>v<0)?0x1000000:0);Put(s,0);int n=0;
 for(int i=0;i<values.Count;){int j=i+1;while(j<values.Count&&values[j]==values[i])j++;Put(s,j-i);Put(s,values[i]);i=j;n++;}
 s.Position=4;Put(s,n);}));}
 sealed class Track {
 byte[] tk,md,hd,media,dinf,desc;bool video;int rate;long total;
 List<long> offsets=new List<long>();List<int> sizes=new List<int>(),delta=new List<int>(),comp=new List<int>(),sync=new List<int>();
 public void Append(byte[] track,FileStream src,Stream dst,double seconds,byte[] buffer){
 var m=Data(track,"mdia");var min=Data(m,"minf");var table=Data(min,"stbl");var mdhd=Data(m,"mdhd");var codec=Data(table,"stsd");
 if(tk==null){tk=Data(track,"tkhd");md=mdhd;rate=(int)U(md,12);hd=Data(m,"hdlr");video=U(hd,8)==0x76696465;
 media=Data(min,video?"vmhd":"smhd");dinf=Data(min,"dinf");desc=codec;}
 Need(rate>0&&U(mdhd,12)==rate&&U(codec,12)==U(desc,12));
 var sz=Data(table,"stsz");int n=(int)U(sz,8);Need(n>0&&n<100000);
 var ticks=Times(Data(table,"stts"),n);var pts=Times(Data(table,"ctts"),n);
 var sc=Data(table,"stsc");var co=Data(table,"stco");bool wide=co==null;if(wide)co=Data(table,"co64");
 var ss=Data(table,"stss");int si=8,k=0,rule=8;long goal=(long)Math.Round(seconds*rate);
 for(int c=1;c<=U(co,4)&&k<n;c++){
 if(rule+12<sc.Length&&U(sc,rule+12)==c)rule+=12;
 int at=8+(c-1)*(wide?8:4);long where=wide?((long)U(co,at)<<32)+U(co,at+4):U(co,at);
 src.Position=where;
 for(int j=0;j<U(sc,rule+4)&&k<n;j++,k++){
 if(total>=goal)return;
 int size=(int)(U(sz,4)!=0?U(sz,4):U(sz,12+4*k));Need(size>0&&src.Position+size<=src.Length);
 if(video&&(ss==null||si<ss.Length&&U(ss,si)==k+1)){sync.Add(sizes.Count+1);si+=4;}
 sizes.Add(size);offsets.Add(dst.Position);comp.Add(pts[k]);
 int span=(int)Math.Min(goal-total,ticks[k]);Need(span>0);delta.Add(span);total+=span;
 while(size>0){int l=src.Read(buffer,0,Math.Min(buffer.Length,size));Need(l>0);dst.Write(buffer,0,l);size-=l;}
 }}
 Need(k==n);
 if(total<goal){delta[delta.Count-1]+=(int)(goal-total);total=goal;}
 }
 public byte[] Finish(long length,double skip){
 var stbl=Box("stbl",Box("stsd",desc),Runs("stts",delta),comp.Any(x=>x!=0)?Runs("ctts",comp):new byte[0],
 Box("stsc",Bytes(s=>{foreach(int x in new[]{0,1,1,1,1})Put(s,x);})),
 Box("stsz",Bytes(s=>{Put(s,0);Put(s,0);Put(s,sizes.Count);foreach(int x in sizes)Put(s,x);})),
 Box("co64",Bytes(s=>{Put(s,0);Put(s,offsets.Count);foreach(long x in offsets)Wide(s,x);})),
 video?Box("stss",Bytes(s=>{Put(s,0);Put(s,sync.Count);foreach(int x in sync)Put(s,x);})):new byte[0]);
 var edit=Box("edts",Box("elst",Bytes(s=>{Put(s,0x1000000);Put(s,1);Wide(s,length);Wide(s,(long)Math.Round(skip*rate));Put(s,65536);})));
 return Box("trak",Header("tkhd",tk,length),edit,Box("mdia",Header("mdhd",md,total),Box("hdlr",hd),Box("minf",Box(video?"vmhd":"smhd",media),Box("dinf",dinf),stbl)));}
 }
 public static void Join(Part[] parts,string path,double skip,double end){
 var buffer=new byte[131072];var tracks=new List<Track>();byte[] header=null;long start=0;double t=0;
 using(var dst=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072)){
 foreach(var p in parts){
 if(t+p.Seconds<=skip){skip-=p.Seconds;end-=p.Seconds;continue;}
 if(t>=end)break;
 using(var src=File.OpenRead(p.File)){
 var moov=Read(src,"moov");bool first=header==null;
 if(first){header=Data(moov,"mvhd");Add(dst,Box("ftyp",Read(src,"ftyp")));start=dst.Position;Put(dst,1);Add(dst,System.Text.Encoding.ASCII.GetBytes("mdat"));Wide(dst,0);}
 t+=p.Seconds;int i=0;for(;;i++){var tr=Data(moov,"trak",i);if(tr==null)break;
 if(first)tracks.Add(new Track());tracks[i].Append(tr,src,dst,Math.Min(t,end),buffer);}
 Need(i==tracks.Count&&i>0);}}
 long pos=dst.Position;dst.Position=start+8;Wide(dst,pos-start);dst.Position=pos;
 long length=(long)Math.Round((end-skip)*U(header,12));Need(length>0);
 Add(dst,Box("moov",new[]{Header("mvhd",header,length)}.Concat(tracks.Select(x=>x.Finish(length,skip))).ToArray()));}
 }
 }
}







public sealed partial class Recorder{
 public string Stage{get;private set;}string CodecFailure="";
 public string Diagnostic{get;private set;}
 public string Problem{get;private set;}
 public bool LastReplay{get;private set;}

 static string FailureAt(string stage,int hr){
 if(hr==unchecked((int)0x80070070))return "disk";
 if(stage=="audio")return "audioerr";
 if(stage=="storage"||stage=="output")return "path";
 if(hr==unchecked((int)0x80070005))return "permission";
 if(stage=="source"||stage=="capture")return "srcError";
 if(stage=="device")return "gpuError";
 return "encode";}
 internal static void CheckVolume(long free,long need){if(free<need)throw new IOException("disk",unchecked((int)0x80070070));}
 static void CheckDirectory(string dir,long need){
 Directory.CreateDirectory(dir);CheckVolume(new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace,need);
 using(var file=new FileStream(Path.Combine(dir,".orion-"+Guid.NewGuid().ToString("N")),FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.DeleteOnClose)){file.WriteByte(1);file.Flush(true);}}
 internal static void CheckAudio(Quality v,Func<bool,Dictionary<string,string>> list){
 if(v.SystemAudio&&!list(false).ContainsKey(v.OutputId)||v.Mic&&!list(true).ContainsKey(v.InputId))throw new InvalidOperationException();}
 static string WindowsBuild(){try{var f=FileVersionInfo.GetVersionInfo(Path.Combine(Environment.SystemDirectory,"ntdll.dll"));return f.FileBuildPart+"."+f.FilePrivatePart;}catch{return "n/a";}}
 void LogResult(string error){
 Problem=error??"";if(error=="cancel"){Problem="";return;}
 Diagnostic="Orion 0.1.14 Alpha | "+DateTime.UtcNow.ToString("s")+"Z | "+(LastReplay?"replay":"record")+" | "+(error??"ok")+" | stage="+Stage+" | HRESULT="+(Detail==""?"n/a":"0x"+Detail)+" | "+q.Height+"p"+q.Fps+" "+q.Mbps+"Mbps | MF="+(q.Gpu?"auto":"software")+" | framesVia="+(direct?"D3D11":"CPU")+" "+surfaceError+" | MFReason="+CodecFailure+" | loopback="+q.SystemAudio+" mic="+q.Mic+" | frames="+Frames+" dropped="+Dropped+" | CPU threads="+Environment.ProcessorCount+" | Windows build="+WindowsBuild()+" | packaged="+Packaged;
 if(test)return;
 try{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrionRecorder");Directory.CreateDirectory(dir);
 string file=Path.Combine(dir,"capture.log");if(File.Exists(file)&&new FileInfo(file).Length>65536)File.WriteAllText(file,"");File.AppendAllText(file,Diagnostic+Environment.NewLine);}catch{}}
 public static async Task<string> Evaluate(Quality profile,bool ring=false){
 var dir=Path.Combine(Path.GetTempPath(),"OrionProbe-"+Guid.NewGuid().ToString("N"));
 var rec=new Recorder();
 try{
 Directory.CreateDirectory(dir);using(var process=Process.GetCurrentProcess()){
 var cpu=process.TotalProcessorTime;var watch=Stopwatch.StartNew();
 await rec.Synthetic(profile,ring,dir,10);
 double load=(process.TotalProcessorTime-cpu).TotalSeconds/(watch.Elapsed.TotalSeconds*Environment.ProcessorCount);
 if(rec.State!=(ring?"end":"done")||rec.Frames<profile.Fps*9.8||rec.Dropped>0||load>.85||watch.Elapsed.TotalSeconds>15)return "FAIL "+rec.Frames+" / "+rec.Dropped+" "+rec.State;
 return rec.Frames+" / "+rec.Dropped+"  · CPU "+(int)Math.Round(load*100)+"%";}}
 catch{return "";}finally{try{foreach(var file in Directory.EnumerateFiles(dir,"Orion_*.mp4"))File.Delete(file);if(ring&&Directory.Exists(Path.Combine(dir,"Replays")))Directory.Delete(Path.Combine(dir,"Replays"));Directory.Delete(dir);}catch{}}}
}









