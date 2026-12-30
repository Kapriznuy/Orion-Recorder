using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.IO.Compression;
using System.Xml;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using Windows.Management.Deployment;

public sealed class UpdateFeed {
 public const string Current="0.2.0", Build="0.3.0.25";
 const string Pin="236C52B2B5339D826C65A2758096D7169617FA736530DA57A1EC95CFC8ED5602";
 public sealed class Asset {public string name,digest;public int size;}
 public sealed class Item {public string tag_name;public bool draft;public Asset[] assets;}
 public string Repo,Tag,Hash;
 public int Size;
 public static string Repository(string value){
 var s=Regex.Replace(value.Trim(),@"^https://github\.com/","",RegexOptions.IgnoreCase).TrimEnd('/');
 if(!Regex.IsMatch(s,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_-][A-Za-z0-9_.-]{0,99}\z")||s.Contains(".."))throw new FormatException();
 return s;}
 static void Require(bool valid){if(!valid)throw new InvalidDataException();}
 public static UpdateFeed Parse(string repo,string json,Version current){
 var all=new JavaScriptSerializer{MaxJsonLength=2097152,RecursionLimit=32}.Deserialize<Item[]>(json);
 var best=current;UpdateFeed found=null;
 foreach(var rel in all){
 Version v;if(rel.draft||!Regex.IsMatch(rel.tag_name??"",@"\Av\d{1,5}\.\d{1,5}\.\d{1,5}-alpha\z")||!Version.TryParse(rel.tag_name.Split('-')[0].Substring(1),out v)||v<=best)continue;
 var a=(rel.assets??new Asset[0]).SingleOrDefault(x=>x.name=="Orion.msix");if(a==null)continue;
 Require(a.size>0&&a.size<=33554432&&Regex.IsMatch(a.digest??"",@"\Asha256:[a-fA-F0-9]{64}\z"));
 best=v;found=new UpdateFeed{Repo=Repository(repo),Tag=rel.tag_name,Hash=a.digest.Substring(7),Size=a.size};
 }return found;}
 internal static bool Allowed(Uri u){
 return u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo==""&&new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(u.Host);}
 static byte[] Fetch(string url,int max,Action<int> report=null,Func<bool> cancel=null){
 var u=new Uri(url);
 for(int n=0;n<5;n++){
 Require(Allowed(u));
 // Framework csc may otherwise default to SSL 3.0 / TLS 1.0.
 if(ServicePointManager.SecurityProtocol!=0)
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12|(ServicePointManager.SecurityProtocol & (SecurityProtocolType)12288);
 var req=(HttpWebRequest)WebRequest.Create(u);req.UserAgent="OrionRecorder/"+Current;req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;
 using(var res=(HttpWebResponse)req.GetResponse()){
 if((int)res.StatusCode>=300&&(int)res.StatusCode<400){u=new Uri(u,res.Headers["Location"]);continue;}
 Require(res.StatusCode==HttpStatusCode.OK&&res.ContentLength<=max);
 using(var stream=res.GetResponseStream())using(var mem=new MemoryStream()){
 byte[] chunk=new byte[32768];int len,last=-1;while((len=stream.Read(chunk,0,chunk.Length))>0){Require(mem.Length+len<=max);if(cancel!=null&&cancel())throw new OperationCanceledException();mem.Write(chunk,0,len);int pct=(int)(100L*mem.Length/max);if(report!=null&&pct!=last)report(last=pct);}return mem.ToArray();}}}
 throw new InvalidDataException();}
 public static UpdateFeed Latest(string repo){
 return Parse(repo,System.Text.Encoding.UTF8.GetString(Fetch("https://api.github.com/repos/"+Repository(repo)+"/releases?per_page=30",2097152)),new Version(Current));}
 static string Digest(byte[] b){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");}
 internal void Verify(byte[] data,Version installed){
 Require(data.Length==Size&&String.Equals(Digest(data),Hash,StringComparison.OrdinalIgnoreCase));
 using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
 var sig=zip.Entries.Single(e=>e.FullName=="AppxSignature.p7x");Require(sig.Length<262144);
 var cms=new SignedCms();using(var s=sig.Open())using(var buf=new MemoryStream()){s.CopyTo(buf);cms.Decode(buf.ToArray().Skip(4).ToArray());}
 Require(cms.SignerInfos.Count==1);cms.CheckSignature(true);var cert=cms.SignerInfos[0].Certificate;
 Require(cert!=null&&Digest(cert.RawData)==Pin&&cert.Subject=="CN=Orion Local"&&DateTime.Now>=cert.NotBefore&&DateTime.Now<cert.NotAfter);
 using(var store=new X509Store(StoreName.TrustedPeople,StoreLocation.LocalMachine)){
 store.Open(OpenFlags.ReadOnly|OpenFlags.OpenExistingOnly);Require(store.Certificates.Cast<X509Certificate2>().Any(c=>Digest(c.RawData)==Pin));}
 var manifest=zip.Entries.Single(e=>e.FullName=="AppxManifest.xml");Require(manifest.Length<131072);
 var doc=new XmlDocument{XmlResolver=null};using(var s=manifest.Open())using(var reader=XmlReader.Create(s,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(reader);
 var id=doc.DocumentElement["Identity"];
 Require(id.GetAttribute("Name")=="Orion.LocalRecorder"&&id.GetAttribute("Publisher")==cert.Subject&&id.GetAttribute("ProcessorArchitecture")=="x64"&&new Version(id.GetAttribute("Version"))>installed);
 Require(doc.DocumentElement["Properties"]["DisplayName"].InnerText=="Orion "+Tag.Split('-')[0].Substring(1)+" Alpha");}}
 public byte[] Download(){return Download(null,null);} public byte[] Download(Action<int> report,Func<bool> cancel){
 var data=Fetch("https://github.com/"+Repository(Repo)+"/releases/download/"+Tag+"/Orion.msix",Size,report,cancel);
 Verify(data,new Version(Build));return data;}
 public async Task Deploy(byte[] data){
 if(!Recorder.Packaged)throw new InvalidOperationException();
 string path=Path.Combine(Path.GetTempPath(),"Orion-"+Guid.NewGuid().ToString("N")+".msix");
 try{
 using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(data,0,data.Length);
 using(var hold=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
 Verify(File.ReadAllBytes(path),new Version(Build));
 var options=new AddPackageOptions{DeferRegistrationWhenPackagesAreInUse=true};
 var t=new TaskCompletionSource<DeploymentResult>(TaskCreationOptions.RunContinuationsAsynchronously);var op=new PackageManager().AddPackageByUriAsync(new Uri(path),options);op.Completed=(a,status)=>{try{t.TrySetResult(a.GetResults());}catch(Exception e){t.TrySetException(e);}};var result=await t.Task;
 Require(result.ExtendedErrorCode==null||result.ExtendedErrorCode.HResult>=0);
 }}finally{try{File.Delete(path);}catch(IOException){}}}
}

