using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class GitHubUpdater
{
    public const string Repository="dlee0864/Tempo";
    const string Api="https://api.github.com/repos/"+Repository+"/releases/latest";
    internal sealed class Asset { public string name,browser_download_url,digest;public long size; }
    internal sealed class Release { public string tag_name,html_url;public bool draft,prerelease;public Asset[] assets; }
    internal sealed class Update { public Version Version;public Asset Asset; }
    internal static Update Parse(string json,Version current)
    {
        var release=new JavaScriptSerializer().Deserialize<Release>(json);
        if(release==null||release.draft||release.prerelease)return null;
        Version version;if(!Version.TryParse((release.tag_name??"").TrimStart('v','V'),out version))throw new IOException("The release version is invalid.");
        version=new Version(version.Major,version.Minor,Math.Max(0,version.Build),Math.Max(0,version.Revision));
        if(version<=current)return null;
        string name="Tempo-"+version.ToString()+".zip";
        // Assembly versions include .0; release asset names normally use three parts.
        if(version.Revision==0)name="Tempo-"+version.ToString(3)+".zip";
        Asset selected=null;
        foreach(var asset in release.assets??new Asset[0])if(asset.name==name){if(selected!=null)throw new IOException("Duplicate update assets.");selected=asset;}
        if(selected==null)throw new IOException("This release has no matching Tempo ZIP asset.");
        Uri url;
        if(!Uri.TryCreate(selected.browser_download_url,UriKind.Absolute,out url)||url.Scheme!="https"||url.Host!="github.com"||!url.AbsolutePath.StartsWith("/"+Repository+"/releases/download/",StringComparison.Ordinal))throw new IOException("The update download is outside your Tempo repository.");
        if(selected.size<=0||selected.size>100*1024*1024)throw new IOException("The update package size is invalid.");
        if(selected.digest==null||!selected.digest.StartsWith("sha256:")||selected.digest.Length!=71)throw new IOException("The release asset must have a GitHub SHA-256 digest.");
        foreach(char c in selected.digest.Substring(7))if(!Uri.IsHexDigit(c))throw new IOException("Invalid release digest.");
        return new Update { Version=version,Asset=selected };
    }
    internal static string Stage(byte[] bytes,Update update,string destination)
    {
        if(bytes.LongLength!=update.Asset.size)throw new IOException("Update size verification failed.");
        using(var sha=SHA256.Create())
            if(!string.Equals(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-",""),update.Asset.digest.Substring(7),StringComparison.OrdinalIgnoreCase))throw new IOException("Update checksum verification failed.");
        Directory.CreateDirectory(destination);
        using(var memory=new MemoryStream(bytes))
        using(var archive=new ZipArchive(memory,ZipArchiveMode.Read))
        {
            ZipArchiveEntry executable=null;
            foreach(var entry in archive.Entries)
                if(string.Equals(Path.GetFileName(entry.FullName.Replace('\\','/')),"Tempo.exe",StringComparison.OrdinalIgnoreCase))
                {if(executable!=null)throw new IOException("The package contains multiple Tempo executables.");executable=entry;}
            if(executable==null||executable.Length<=0||executable.Length>64*1024*1024)throw new IOException("The package has no valid Tempo executable.");
            // Never extract arbitrary archive paths or run scripts from the download.
            string output=Path.Combine(destination,"Tempo.exe");
            using(var source=executable.Open())using(var target=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))source.CopyTo(target);
            Version actual=AssemblyName.GetAssemblyName(output).Version;
            Version expected=new Version(update.Version.Major,update.Version.Minor,Math.Max(0,update.Version.Build),Math.Max(0,update.Version.Revision));
            if(actual!=expected){File.Delete(output);throw new IOException("Executable version does not match the release.");}
            return output;
        }
    }
    sealed class Client : WebClient
    {
        protected override WebRequest GetWebRequest(Uri address)
        {var request=base.GetWebRequest(address);request.Timeout=20000;return request;}
    }
    static bool Alive(IWin32Window owner)
    {var control=owner as Control;return control==null||(!control.IsDisposed&&!control.Disposing);}
    static async Task<T> WithTimeout<T>(Task<T> task,WebClient client)
    {
        if(await Task.WhenAny(task,Task.Delay(20000))!=task){client.CancelAsync();throw new IOException("GitHub did not respond within 20 seconds. Try again later.");}
        return await task;
    }
    public static async Task CheckAsync(IWin32Window owner)
    {
        if(!Installer.IsInstalled){MessageBox.Show(owner,"Install Tempo first to use in-place updates.","Tempo");return;}
        try
        {
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
            using(var client=new Client())
            {
                client.Headers[HttpRequestHeader.UserAgent]="Tempo/"+typeof(GitHubUpdater).Assembly.GetName().Version;
                client.Headers[HttpRequestHeader.Accept]="application/vnd.github+json";
                string json; try { json=await WithTimeout(client.DownloadStringTaskAsync(Api),client); } catch(WebException ex) { var response=ex.Response as HttpWebResponse; if(response!=null && response.StatusCode==HttpStatusCode.NotFound) throw new IOException("No accessible published release. Tempo updates require a public release repository."); throw; }
                if(!Alive(owner))return;
                var update=Parse(json,typeof(GitHubUpdater).Assembly.GetName().Version);
                if(update==null){MessageBox.Show(owner,"You have the latest published Tempo version.","Tempo");return;}
                if(MessageBox.Show(owner,"Install Tempo "+update.Version+" from "+Repository+"?\n\nYour calendar preferences will be preserved. Tempo will restart during the update.","Tempo update",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                byte[] bytes=await WithTimeout(client.DownloadDataTaskAsync(update.Asset.browser_download_url),client);
                if(!Alive(owner))return;
                string directory=Path.Combine(Path.GetTempPath(),"TempoUpdates",Guid.NewGuid().ToString("N"));
                string executable=Stage(bytes,update,directory);
                Process.Start(new ProcessStartInfo(executable,"--install --quiet --parent "+Process.GetCurrentProcess().Id) { UseShellExecute=false,WorkingDirectory=directory });
                Application.Exit();
            }
        }
        catch(Exception ex){if(!Alive(owner)){return;}MessageBox.Show(owner,"Tempo could not finish the update. Your installed copy and preferences were kept.\n\n"+ex.Message,"Tempo update",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
}
