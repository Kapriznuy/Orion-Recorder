using System;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Windows.Foundation.Metadata;
using Windows.Graphics.Capture;
using Windows.Security.Authorization.AppCapabilityAccess;

public sealed partial class Recorder {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetCurrentPackageFullName(ref uint length,IntPtr name);
 public static bool Packaged {get{uint length=0;return GetCurrentPackageFullName(ref length,IntPtr.Zero)==122;}}
 public static bool BorderApi {get{try{return GraphicsCaptureSession.IsSupported()&&
 ApiInformation.IsWriteablePropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession","IsBorderRequired")&&
 ApiInformation.IsMethodPresent("Windows.Graphics.Capture.GraphicsCaptureAccess","RequestAccessAsync");}catch{return false;}}}
 public static async Task<int> Startup(bool toggle){
 try{var t=await Await(Windows.ApplicationModel.StartupTask.GetAsync("OrionTray"));
 if(toggle){if(t.State==Windows.ApplicationModel.StartupTaskState.Enabled)t.Disable();
 else if(t.State==Windows.ApplicationModel.StartupTaskState.Disabled)await Await(t.RequestEnableAsync());}
 return t.State==Windows.ApplicationModel.StartupTaskState.Enabled?1:t.State==Windows.ApplicationModel.StartupTaskState.Disabled?0:-1;
 }catch{return -1;}}
 public string Permission {get;private set;}
 public bool AutoBorderless{get;private set;}
 public void RestoreBorderless(bool enabled){AutoBorderless=enabled;Permission=null;}
 bool approved;
 public static bool CanApplyBorderless(bool enabled,bool packaged,bool api,bool permission){return enabled&&packaged&&api&&permission;}
 public bool Requesting{get;private set;}
 public string BorderInfo{get{return !BorderApi?"unsupported":!Packaged?"package":Permission??(AutoBorderless?"autoCheck":"ask");}}
 public async Task ChooseBorderless(bool selected){
 if(Requesting)return;
 approved=false;AutoBorderless=false;
 if(!selected){Permission=null;return;}
 if(!BorderApi||!Packaged){Permission=null;return;}
 Requesting=true;Permission="asking";
 try{
 var access=await Await(GraphicsCaptureAccess.RequestAccessAsync(GraphicsCaptureAccessKind.Borderless));
 AutoBorderless=access==AppCapabilityAccessStatus.Allowed;
 Permission=AutoBorderless?"allowed":"denied";
 }catch{Permission="denied";}finally{Requesting=false;}
 }
 async Task RefreshBorderPermission(){
 approved=false;
 if(!AutoBorderless||!Packaged||!BorderApi)return;
 try{
 var result=await Await(GraphicsCaptureAccess.RequestAccessAsync(GraphicsCaptureAccessKind.Borderless));
 approved=result==AppCapabilityAccessStatus.Allowed;
 }catch{approved=false;}
 if(!approved){AutoBorderless=false;Permission="denied";}
 }
 void ConfigureNextSession(){
 if(!CanApplyBorderless(AutoBorderless,Packaged,BorderApi,approved))return;
 approved=false;
 try{session.IsBorderRequired=false;Permission=session.IsBorderRequired?"retained":"applied";}
 catch{Permission="retained";}
 }
}
