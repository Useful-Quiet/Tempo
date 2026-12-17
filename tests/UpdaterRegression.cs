using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Net;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
static class UpdaterRegression {
 sealed class RequestProbe : GitHubUpdater.Client {
  public HttpWebRequest Request(string url){return (HttpWebRequest)GetWebRequest(new Uri(url));}
 }
 static int count;
 static void Check(bool value,string name){if(!value)throw new Exception(name);count++;}
 static void Reject(Action action,string name){try{action();}catch(IOException){count++;return;}throw new Exception("Accepted "+name);}
 static string Metadata(string repo,string digest,long size,string tag="v0.2.5",string name="Tempo-0.2.5.zip",string url=null){
  return new JavaScriptSerializer().Serialize(new {tag_name=tag,draft=false,prerelease=false,assets=new[]{new {name=name,browser_download_url=url??("https://github.com/"+repo+"/releases/download/"+tag+"/"+name),digest=digest,size=size}}});
 }
 static int Main(string[] args){
  string root=Path.Combine(Path.GetTempPath(),"TempoRegression-"+Guid.NewGuid().ToString("N"));
  try{
   using(var client=new RequestProbe()){
    foreach(string url in new[]{"https://api.github.com/repositories/1495896171","https://api.github.com/repositories/1495896171/releases/latest","https://github.com/Useful-Quiet/Tempo/releases/download/v0.2.6/Tempo-0.2.6.zip"}){
     var request=client.Request(url);
     Check(request.UserAgent=="Tempo/"+typeof(GitHubUpdater).Assembly.GetName().Version,"User-Agent on "+url);
     Check(request.Accept=="application/vnd.github+json","Accept on "+url);
     Check(request.Timeout==20000,"timeout on "+url);
     request.Abort();
    }
   }
   var current=new Version(0,2,4,0);string digest="sha256:"+new string('a',64);
   foreach(string repo in new[]{GitHubUpdater.LegacyRepository,GitHubUpdater.CanonicalRepository}){
    Check(GitHubUpdater.ValidateRepository("{\"id\":1495896171,\"full_name\":\""+repo+"\"}")==repo,"repository identity "+repo);
    Check(GitHubUpdater.Parse(Metadata(repo,digest,123),current)!=null,"metadata "+repo);
    Check(GitHubUpdater.Parse(Metadata(repo,digest,123,tag:"v0.2.6",name:"Tempo-0.2.6.zip"),new Version(0,2,5,0))!=null,"post-migration newer metadata "+repo);
    Check(GitHubUpdater.Parse(Metadata(repo,digest,123,tag:"v0.2.7",name:"Tempo-0.2.7.zip"),new Version(0,2,6,0))!=null,"final migration newer metadata "+repo);
   }
   Reject(()=>GitHubUpdater.ValidateRepository("{\"id\":1,\"full_name\":\"Useful-Quiet/Tempo\"}"),"wrong ID");
   Reject(()=>GitHubUpdater.ValidateRepository("{\"id\":1495896171,\"full_name\":\"other/Tempo\"}"),"wrong owner");
   Reject(()=>GitHubUpdater.Parse(Metadata("other/Tempo",digest,123),current),"unrelated repo");
   foreach(string url in new[]{"http://github.com/Useful-Quiet/Tempo/releases/download/v0.2.5/Tempo-0.2.5.zip","https://github.com.evil.test/Useful-Quiet/Tempo/releases/download/v0.2.5/Tempo-0.2.5.zip","https://github.com/Useful-Quiet/Tempo-copy/releases/download/v0.2.5/Tempo-0.2.5.zip","https://github.com/Useful-Quiet/Tempo/releases/download/v0.2.6/Tempo-0.2.5.zip","https://github.com/Useful-Quiet/Tempo/releases/download/v0.2.5/other.zip","https://github.com:444/Useful-Quiet/Tempo/releases/download/v0.2.5/Tempo-0.2.5.zip","https://user@github.com/Useful-Quiet/Tempo/releases/download/v0.2.5/Tempo-0.2.5.zip"})
    Reject(()=>GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,123,url:url),current),url);
   Reject(()=>GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo","sha256:bad",123),current),"bad digest");
   Reject(()=>GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,0),current),"bad size");
   Reject(()=>GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,123,tag:"invalid"),current),"bad version");
   Reject(()=>GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,123,name:"other.zip"),current),"bad asset name");
   Check(GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,123),new Version(0,2,5,0))==null,"same version");
   byte[] bytes;using(var m=new MemoryStream()){using(var z=new ZipArchive(m,ZipArchiveMode.Create,true)){var e=z.CreateEntry("Tempo.exe");using(var stream=e.Open()){var exe=File.ReadAllBytes(args[0]);stream.Write(exe,0,exe.Length);}}bytes=m.ToArray();}
   using(var sha=SHA256.Create())digest="sha256:"+BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
   var compiled=AssemblyName.GetAssemblyName(args[0]).Version;
   var previous=new Version(0,0,0,0); // Staging fixture must also support minor/major releases.
   var tag="v"+compiled.ToString(3);var name="Tempo-"+compiled.ToString(3)+".zip";
   var update=GitHubUpdater.Parse(Metadata("Useful-Quiet/Tempo",digest,bytes.Length,tag:tag,name:name),previous);
   Check(update!=null,"compiled candidate is newer");
   Check(File.Exists(GitHubUpdater.Stage(bytes,update,Path.Combine(root,"valid"))),"verified staging");
   Reject(()=>GitHubUpdater.Stage(new byte[0],update,Path.Combine(root,"size")),"size mismatch");
   var corrupt=(byte[])bytes.Clone();corrupt[0]^=1;Reject(()=>GitHubUpdater.Stage(corrupt,update,Path.Combine(root,"digest")),"digest mismatch");
   update.Version=new Version(compiled.Major,compiled.Minor,compiled.Build+1,0);Reject(()=>GitHubUpdater.Stage(bytes,update,Path.Combine(root,"version")),"assembly version mismatch");
   Console.WriteLine("Passed "+count+" updater regression checks.");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(Directory.Exists(root))Directory.Delete(root,true);}
 }
}
