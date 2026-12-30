using System;
using System.IO;
using System.Security.Cryptography;
class CheckUpdates {
 static void Reject(Action test){try{test();}catch(Exception){return;}throw new Exception("expected rejection");}
 static void Main(string[] args){
 string repo="Kapriznuy/Orion-Recorder";var old=new Version("0.1.13");
 string json="[{\"tag_name\":\"v0.1.14-alpha\",\"draft\":false,\"assets\":[{\"name\":\"Orion.msix\",\"size\":23,\"digest\":\"sha256:"+new string('a',64)+"\"}]}]";
 var a=UpdateFeed.Parse(repo,json,old);
 if(a==null||a.Tag!="v0.1.14-alpha"||UpdateFeed.Parse(repo,json,new Version("0.1.14"))!=null||UpdateFeed.Parse(repo,json.Replace("false","true"),old)!=null)throw new Exception();
 Reject(()=>UpdateFeed.Repository("https://github.com.evil.com/a/b"));
 Reject(()=>UpdateFeed.Repository("a/.."));Reject(()=>UpdateFeed.Parse(repo,json.Replace("sha256","broken"),old));
 Reject(()=>UpdateFeed.Parse(repo,json.Replace("23,","33554433,"),old));
 if(UpdateFeed.Allowed(new Uri("https://github.com.example.org/"))||UpdateFeed.Allowed(new Uri("http://github.com/")))throw new Exception();
 Console.WriteLine("PASS versions, draft, URL, redirects, invalid digest, limit");
 if(args.Length>0){
 byte[] data=File.ReadAllBytes(args[0]);a.Size=data.Length;using(var sha=SHA256.Create())a.Hash=BitConverter.ToString(sha.ComputeHash(data)).Replace("-","");
 a.Verify(data,new Version("0.3.0.22"));
 Reject(()=>a.Verify(data,new Version("0.3.0.23")));
 a.Tag="v0.1.99-alpha";Reject(()=>a.Verify(data,old));
 a.Tag="v0.1.14-alpha";data[0]^=1;Reject(()=>a.Verify(data,old));
 Console.WriteLine("PASS signed MSIX, pin, downgrade, tag mismatch, damaged package");}
 }
}
