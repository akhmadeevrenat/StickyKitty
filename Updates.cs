using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;

namespace StickyKitty {
partial class App {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Project="akhmadeevrenat/StickyKitty";
    const string Api="https://api.github.com/repos/"+Project+"/releases/latest";
    public static string Exe {get{return Assembly.GetExecutingAssembly().Location;}}
    public static Version CurrentVersion {get{return Assembly.GetExecutingAssembly().GetName().Version;}}
    public static string VersionName {get{return CurrentVersion.ToString(3);}}
    public bool Testing;
    public bool StartWithWindows {
        get {
            if(Testing)return false;
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
                return key!=null && key.GetValue("StickyKitty")!=null;
        }
        set {
            if(Testing)return;
            using(var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(value)key.SetValue("StickyKitty","\""+Exe+"\"",RegistryValueKind.String);
                else key.DeleteValue("StickyKitty",false);
            }
        }
    }
    public void SaveOptions(bool startup,bool updates,string display) {
        if(startup || StartWithWindows)StartWithWindows=startup;
        Monitor=display;AutoUpdates=updates;
    }
    public class Asset {
        public string name {get;set;}
        public string digest {get;set;}
        public string browser_download_url {get;set;}
        public int size {get;set;}
    }
    public class ReleaseInfo {
        public string tag_name {get;set;}
        public string body {get;set;}
        public Asset[] assets {get;set;}
        public Version Number() {
            Version result;
            if(string.IsNullOrEmpty(tag_name) || !Version.TryParse(tag_name.TrimStart('v'),out result) ||
               result.Build<0 || tag_name!="v"+result.ToString(3))throw new InvalidDataException("Неизвестный формат версии.");
            return new Version(result.Major,result.Minor,result.Build,0);
        }
        public Asset Package() {
            Number();
            var asset=(assets??new Asset[0]).FirstOrDefault(a=>a.name=="StickyKitty.exe");
            if(asset==null || asset.browser_download_url!="https://github.com/"+Project+"/releases/download/"+tag_name+"/StickyKitty.exe"
                || asset.size<=0 || asset.size>52428800 || asset.digest==null || !asset.digest.StartsWith("sha256:") || asset.digest.Length!=71)
                throw new InvalidDataException("У выпуска нет подходящего EXE с контрольной суммой SHA-256.");
            return asset;
        }
        public string Changes() {
            var text=(body??"").Replace("\r","").Split(new[]{"\n---","\n## Скачать","\nSHA-256"},StringSplitOptions.None)[0].Trim();
            return text.Length==0?"У выпуска нет описания.":text.Substring(0,Math.Min(1800,text.Length));
        }
    }
    static bool Valid(byte[] bytes,Asset asset) {
        using(var hash=SHA256.Create())return bytes.Length==asset.size &&
            string.Equals("sha256:"+BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-",""),asset.digest,StringComparison.OrdinalIgnoreCase);
    }
    static WebClient Client() {
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var client=new WebClient {Encoding=Encoding.UTF8};
        client.Headers[HttpRequestHeader.UserAgent]="StickyKitty/"+VersionName;
        return client;
    }
    public static async Task<ReleaseInfo> Latest() {
        using(var client=Client()) {
            string json;
            try {
                json=await client.DownloadStringTaskAsync(new Uri("https://github.com/"+Project+"/releases/latest/download/StickyKitty.json")).ConfigureAwait(false);
            } catch(WebException) {json=null;}
            if(json==null) {
                json=await client.DownloadStringTaskAsync(new Uri(Api)).ConfigureAwait(false);
            }
            return new JavaScriptSerializer().Deserialize<ReleaseInfo>(json);
        }
    }
    public static async Task<byte[]> PackageBytes(Asset asset) {
        using(var client=Client()) {
            var bytes=await client.DownloadDataTaskAsync(new Uri(asset.browser_download_url)).ConfigureAwait(false);
            if(!Valid(bytes,asset))throw new InvalidDataException("Контрольная сумма не совпала. Обновление отменено.");
            return bytes;
        }
    }
    public static string News {
        get {
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Changes.txt"))
            using(var reader=new StreamReader(input))return reader.ReadToEnd().Trim();
        }
    }
    bool checking;
    public async void CheckUpdates(bool manual) {
        if(checking) {if(manual)Pop.Alert("Проверка уже идёт.");return;}
        checking=true;
        bool accepted=false;
        try {
            var release=await Latest();
            if(release.Number()<=CurrentVersion) {
                if(manual)Pop.Alert("Установлена последняя версия Sticky Kitty "+VersionName+".","Обновления");
                return;
            }
            var asset=release.Package();
            if(Pop.Ask("Доступна "+release.tag_name,release.Changes()+"\n\nСкачать обновление с GitHub и перезапустить Sticky Kitty?","Обновить")==null)return;
            accepted=true;
            if(manual && tray!=null)tray.ShowBalloonTip(2500,"Sticky Kitty","Скачиваю "+release.tag_name+"…",System.Windows.Forms.ToolTipIcon.Info);
            var bytes=await PackageBytes(asset);
            if(notes.Any(n=>n.Busy) || asking || !notes.All(n=>n.Save())) {
                Pop.Alert("Завершите работу с заметкой и повторите проверку.");return;
            }
            Install(bytes,asset,release.Number());
            Shutdown();
        } catch(Exception ex) {
            if(manual || accepted)Pop.Alert("Не удалось обновить Sticky Kitty.\n"+ex.Message+"\n\nРелизы доступны на github.com/"+Project+"/releases","Обновления");
        } finally {checking=false;}
    }
    static void Install(byte[] bytes,Asset asset,Version version) {
        string draft=Exe+"."+Guid.NewGuid().ToString("N")+".tmp";
        string id=Guid.NewGuid().ToString("N");
        string backup=Exe+"."+id+".bak";
        try {
            File.WriteAllBytes(draft,bytes);
            if(!Valid(File.ReadAllBytes(draft),asset) || AssemblyName.GetAssemblyName(draft).Version!=version)
                throw new InvalidDataException("Не удалось подтвердить версию файла.");
            File.Move(Exe,backup);
            try {
                File.Move(draft,Exe);
                using(var child=Process.Start(new ProcessStartInfo(Exe,"--updated "+id) {UseShellExecute=false})) {
                    if(child==null)throw new IOException("Не удалось запустить новую версию.");
                }
            } catch {
                if(File.Exists(Exe))File.Move(Exe,draft);
                File.Move(backup,Exe);throw;
            }
        } finally {if(File.Exists(draft))File.Delete(draft);}
    }
    static void CleanupUpdate(string id) {
        Guid guid;
        if(!Guid.TryParseExact(id,"N",out guid))return;
        string backup=Exe+"."+guid.ToString("N")+".bak";
        try {if(File.Exists(backup) && AssemblyName.GetAssemblyName(backup).Name==Assembly.GetExecutingAssembly().GetName().Name)File.Delete(backup);}
        catch(Exception) { /* An older process may still have the backup open. */ }
    }
    public static int Probe() {
        try {
            var release=Latest().GetAwaiter().GetResult();
            var asset=release.Package();
            var data=PackageBytes(asset).GetAwaiter().GetResult();
            data[0]^=1;
            File.WriteAllText("probe.log",release.tag_name+" "+asset.name+" "+asset.size);
            return Valid(data,asset)?2:0;
        } catch(Exception ex) {File.WriteAllText("probe.log",ex.Message);return 1;}
    }
}
}



