using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;
using Windows.Storage.Streams;

public sealed class SoundInput:IDisposable {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices{void Enum(int f,uint flags,out Collection col);void GetDefaultAudioEndpoint(int f,int role,out Endpoint endpoint);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoint {void Activate(ref Guid iid,uint clsctx,IntPtr pars,[MarshalAs(UnmanagedType.IUnknown)]out object result);void Open(uint mode,out Properties store);void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);}
 [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Client{
 void Initialize(int share,uint flags,long dur,long period,IntPtr fmt,IntPtr session);
 void Size(out uint n);void Latency(out long t);void Padding(out uint n);void Supported();void Mix(out IntPtr fmt);void Period();
 void Start();void Stop();void Reset();void Event();void GetService(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)]out object service);}
 [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Capture{void GetBuffer(out IntPtr p,out uint n,out uint flags,out ulong pos,out ulong time);void ReleaseBuffer(uint n);void GetNextPacketSize(out uint n);}
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format{public ushort tag,channels;public uint rate,bytes;public ushort align,bits,extra;}
 Client client;Capture capture;
 readonly short[] ring=new short[48000];int head,count;
 byte[] packet=new byte[8192];Format fmt;int kind;long phase;
 [StructLayout(LayoutKind.Explicit)]struct Bits{[FieldOffset(0)]public int bits;[FieldOffset(0)]public float value;}
 int Sample(int i){
 if(kind==3){float v=new Bits{bits=BitConverter.ToInt32(packet,i)}.value;return (int)(Math.Max(-1,Math.Min(1,v))*32767);}
 return fmt.bits==8?(packet[i]-128)*256:BitConverter.ToInt16(packet,i+fmt.bits/8-2);}
 void Push(int v){if(count==ring.Length){head=(head+1)%ring.Length;count--;}ring[(head+count++)%ring.Length]=(short)Math.Max(-32768,Math.Min(32767,v));}
 void ConvertPacket(int frames){
 int stride=fmt.bits/8;
 for(int j=0;j<frames;j++){
 int i=j*fmt.align;int l=Sample(i),r=fmt.channels==1?l:Sample(i+stride);
 if(fmt.channels>2){int center=Sample(i+stride*2);l+=center*7/10;r+=center*7/10;
 for(int k=4;k<fmt.channels;k++)if(k%2==0)l+=Sample(i+k*stride)/2;else r+=Sample(i+k*stride)/2;}
 phase+=48000;while(phase>=fmt.rate){Push(l);Push(r);phase-=fmt.rate;}}}
 
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Collection{void Count(out uint n);void Item(uint n,out Endpoint device);}
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Properties{void Count();void At();void Value(ref Key key,out Variant value);}
 [StructLayout(LayoutKind.Sequential)]struct Key{public Guid guid;public uint index;}
 [StructLayout(LayoutKind.Explicit,Size=24)]struct Variant{[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr ptr;}
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant value);
 static Devices Factory(){return (Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));}
 static void Drop(object x){if(x!=null)Marshal.ReleaseComObject(x);}
 static string Name(Endpoint device,string id){
 Properties props=null;Variant value=new Variant();
 try{device.Open(0,out props);var key=new Key{guid=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),index=14};
 props.Value(ref key,out value);return value.type==31?Marshal.PtrToStringUni(value.ptr):id;}
 catch{return id;}finally{PropVariantClear(ref value);Drop(props);}}
 public static Dictionary<string,string> List(bool mic){
 var result=new Dictionary<string,string>();Devices d=null;Collection c=null;Endpoint def=null;
 try{d=Factory();int flow=mic?1:0;
 try{d.GetDefaultAudioEndpoint(flow,0,out def);string id;def.Id(out id);result[""]=Name(def,id);}catch(COMException){}
 d.Enum(flow,1,out c);uint n;c.Count(out n);
 for(uint i=0;i<n;i++){Endpoint e=null;try{c.Item(i,out e);string id;e.Id(out id);result[id]=Name(e,id);}catch(COMException){}finally{Drop(e);}}
 }finally{Drop(def);Drop(c);Drop(d);}return result;}
 static Endpoint Select(Devices d,bool mic,string selected){
 int flow=mic?1:0;Endpoint e;
 if(String.IsNullOrEmpty(selected)){d.GetDefaultAudioEndpoint(flow,0,out e);return e;}
 Collection c=null;
 try{d.Enum(flow,1,out c);uint n;c.Count(out n);
 for(uint i=0;i<n;i++){c.Item(i,out e);bool keep=false;try{string id;e.Id(out id);if(id==selected){keep=true;return e;}}finally{if(!keep)Drop(e);}}
 throw new InvalidOperationException("Endpoint unavailable");}finally{Drop(c);}}
 public static string Route(Quality q,bool mic){return mic?(q.Mic?q.InputId:null):(q.SystemAudio?q.OutputId:null);}
 public readonly string EndpointId;
 public static string DefaultId(bool mic){
 Devices d=null;Endpoint ep=null;
 try{d=Factory();d.GetDefaultAudioEndpoint(mic?1:0,0,out ep);string value;ep.Id(out value);return value;}
 finally{Drop(ep);Drop(d);}}
 public static bool FollowsDefault(string route,string current,string next){
 return route==""&&!String.IsNullOrEmpty(next)&&!String.Equals(current,next,StringComparison.OrdinalIgnoreCase);}

 public SoundInput(bool mic,bool fake,string selected){
 if(fake)return;
 Devices devices=null;Endpoint endpoint=null;
 try{
 devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 endpoint=Select(devices,mic,selected);endpoint.Id(out EndpointId);
 Guid id=typeof(Client).GUID;object obj;endpoint.Activate(ref id,23,IntPtr.Zero,out obj);client=(Client)obj;
 IntPtr native;client.Mix(out native);
 try{fmt=(Format)Marshal.PtrToStructure(native,typeof(Format));kind=fmt.tag==65534?(int)Marshal.ReadInt16(native,24):fmt.tag;
 if(fmt.rate==0||fmt.channels<1||!(kind==3&&fmt.bits==32||kind==1&&(fmt.bits==8||fmt.bits==16||fmt.bits==24||fmt.bits==32)))throw new NotSupportedException();
 client.Initialize(0,mic?0u:0x20000u,2000000,0,native,IntPtr.Zero);}
 finally{Marshal.FreeCoTaskMem(native);}
 id=typeof(Capture).GUID;client.GetService(ref id,out obj);capture=(Capture)obj;client.Start();
 }catch{Dispose();throw;}finally{if(endpoint!=null)Marshal.ReleaseComObject(endpoint);if(devices!=null)Marshal.ReleaseComObject(devices);}}
 public void Poll(bool pause){
 uint n;
 if(pause)head=count=0;
 for(int j=0;j<24;j++){
 capture.GetNextPacketSize(out n);if(n==0)break;
 IntPtr p;uint flags;ulong pos,time;capture.GetBuffer(out p,out n,out flags,out pos,out time);
 try{if(pause)continue;int len=(int)n*fmt.align;if(len>packet.Length)Array.Resize(ref packet,len);
 if((flags&2)!=0)Array.Clear(packet,0,len);else Marshal.Copy(p,packet,0,len);
 ConvertPacket((int)n);}
 finally{capture.ReleaseBuffer(n);}}}
 int lastTone;public int Mix(short[] dst,int gain,int tone){
 if(tone>0){head=count=0;kind=3;fmt=new Format{channels=1,bits=32,align=4,rate=44100};
 if(lastTone!=tone){lastTone=tone;for(int i=0;i<882;i++){int raw=new Bits{value=(float)(Math.Sin(2*Math.PI*i*tone/44100)*.275)}.bits;for(int k=0;k<4;k++)packet[4*i+k]=(byte)(raw>>(8*k));}}ConvertPacket(882);}
 int peak=0;
 if(count>9600){head=(head+count-3840)%ring.Length;count=3840;}
 for(int j=0;j<dst.Length&&count>0;j++){int sample=ring[head]*gain/100;peak=Math.Max(peak,Math.Abs(sample));dst[j]=(short)Math.Max(-32768,Math.Min(32767,(int)dst[j]+sample));head=(head+1)%ring.Length;count--;}return peak;}
 public void Dispose(){
 if(client!=null)try{client.Stop();}catch{}
 if(capture!=null)Marshal.ReleaseComObject(capture);if(client!=null)Marshal.ReleaseComObject(client);capture=null;client=null;}
}
sealed class Mixer:IDisposable{
 readonly object gate=new object();
 readonly bool fake;readonly short[] block=new short[1920];readonly byte[] bytes=new byte[3840];
 SoundInput system,mic;Thread thread;volatile bool done,paused;Exception error;
 readonly ManualResetEvent ready=new ManualResetEvent(false);
 public volatile int Left,Right,SystemGain,MicGain;
 public volatile bool Audible;
 void Refresh(ref SoundInput device,bool input,string route,bool force){
 if(route!=""||device==null)return;
 if(!force&&!SoundInput.FollowsDefault(route,device.EndpointId,SoundInput.DefaultId(input)))return;
 var next=new SoundInput(input,false,route);
 SoundInput old;lock(gate){old=device;device=next;}old.Dispose();}
 void PollDevice(ref SoundInput device,bool input,string route){
 if(device==null)return;
 try{lock(gate)device.Poll(paused);}
 catch(COMException){if(route!="")throw;Refresh(ref device,input,route,true);}
 }

 public Mixer(Quality q,bool synthetic){
 fake=synthetic;SystemGain=q.SystemGain;MicGain=q.MicGain;
 thread=new Thread(new ThreadStart(delegate{
 try{
 var route0=SoundInput.Route(q,false);if(route0!=null)system=new SoundInput(false,fake,route0);
 var route1=SoundInput.Route(q,true);if(route1!=null)mic=new SoundInput(true,fake,route1);
 ready.Set();
 var poll=System.Diagnostics.Stopwatch.StartNew();while(!done&&!fake){
 if(poll.ElapsedMilliseconds>=1250){poll.Restart();Refresh(ref system,false,route0,false);Refresh(ref mic,true,route1,false);}PollDevice(ref system,false,route0);PollDevice(ref mic,true,route1);
 Thread.Sleep(7);}
 }catch(Exception ex){error=ex;ready.Set();}
 finally{lock(gate){if(system!=null)system.Dispose();if(mic!=null)mic.Dispose();}}
 })){IsBackground=true};
 thread.Start();ready.WaitOne();if(error!=null){Dispose();throw error;}}
 public void Pause(bool value){paused=value;Left=Right=0;}
 int sampleBlock;public IBuffer Read(){
 lock(gate){
 if(error!=null)throw error;
 Array.Clear(block,0,block.Length);
 Left=system==null?0:Math.Max(Left*9/10,system.Mix(block,SystemGain,fake?500+50*((sampleBlock++/50)%10):0));
 Right=mic==null?0:Math.Max(Right*9/10,mic.Mix(block,MicGain,fake?1000:0));
 if(Left>8||Right>8)Audible=true;
 System.Buffer.BlockCopy(block,0,bytes,0,bytes.Length);
 using(var writer=new DataWriter()){writer.WriteBytes(bytes);return writer.DetachBuffer();}}}
 public void Dispose(){done=true;thread.Join();ready.Dispose();}
}

