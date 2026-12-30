using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Threading;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;

public sealed partial class Recorder {
 [ComImport,Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface InitializeWindow {void Initialize(IntPtr hwnd);}
 [DllImport("d3d11.dll")]static extern int D3D11CreateDevice(IntPtr adapter,int driver,IntPtr sw,uint flags,IntPtr levels,uint n,uint sdk,out IntPtr dev,out int level,out IntPtr ctx);
 [DllImport("d3d11.dll")]static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi,out IntPtr obj);
 [ComImport,Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Multithread{[PreserveSig]void Enter();[PreserveSig]void Leave();[PreserveSig]int Protect(int on);[PreserveSig]int Enabled();}
 internal static IDirect3DDevice Device(){
 IntPtr dev=IntPtr.Zero,ctx=IntPtr.Zero,dxgi=IntPtr.Zero,obj=IntPtr.Zero;int level;
 try{Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero,1,IntPtr.Zero,32,IntPtr.Zero,0,7,out dev,out level,out ctx));
 var safety=(Multithread)Marshal.GetObjectForIUnknown(ctx);safety.Protect(1);Marshal.ReleaseComObject(safety);
 var id=new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
 Marshal.ThrowExceptionForHR(Marshal.QueryInterface(dev,ref id,out dxgi));
 Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out obj));
 return (IDirect3DDevice)Marshal.GetObjectForIUnknown(obj);}
 finally{foreach(var p in new[]{obj,dxgi,ctx,dev})if(p!=IntPtr.Zero)Marshal.Release(p);}}
 internal static Task<T> Await<T>(Windows.Foundation.IAsyncOperation<T> op){
 var t=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
 op.Completed=(a,status)=>{try{t.TrySetResult(a.GetResults());}catch(Exception e){t.TrySetException(e);}};
 return t.Task;}

}
