using System;
using System.Diagnostics;
using System.Reflection;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

[assembly:AssemblyTitle("山野漫游 · 原境版 安装程序")]
[assembly:AssemblyProduct("Aralun Explorer")]
[assembly:AssemblyCompany("Daoge622")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.0.0.0")]

namespace Aralun {
public sealed class Piece {public string file,sha256;public int bytes; [ScriptIgnore]public long start;}
public sealed class Manifest {public string version,file,sha256;public long archiveBytes,expandedBytes;public int files;public Piece[] parts;}
static class Install {
    internal const string Title="山野漫游 · 原境版", Version="1.0.0", Entry="山野漫游.exe", Tag="v1.0.0";
    const string Prefix="山野漫游·原境版/",BaseURL="https://github.com/Daoge622/aralun-explorer/releases/download/"+Tag+"/";
    const string Reg=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Daoge622.AralunExplorer";
    internal static readonly string Me=Assembly.GetExecutingAssembly().Location;
    static readonly string SourceDir=Path.GetDirectoryName(Me);
    internal static readonly Manifest Spec=ReadManifest();
    static Manifest ReadManifest(){
        using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("manifest"))){
            var m=new JavaScriptSerializer().Deserialize<Manifest>(sr.ReadToEnd());
            long offset=0;
            foreach(Piece q in m.parts){q.start=offset;offset+=q.bytes;}
            if(offset!=m.archiveBytes||m.version!=Version)throw new InvalidDataException("安装信息不匹配");
            return m;
        }
    }
    static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static string Root=Path.Combine(Local,"Programs","AralunExplorer");
    static string Cache=Path.Combine(Local,"AralunSetup",Tag);
    static string Desk=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    static string Menu=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    static bool testing=false;
    static string AppDir {get{return Path.Combine(Root,Tag);}}
    internal static string ProgramPath {get{return Path.Combine(AppDir,Entry);}}
    static string Uninstaller {get{return Path.Combine(Root,"Uninstall.exe");}}
    internal static bool Installed {get{return File.Exists(ProgramPath)&&File.Exists(Path.Combine(AppDir,".installed"));}}
    internal static bool Removing=false;
    internal static volatile bool Cancel;
    internal static Action<string,string,int> Report=delegate{};
    static void Check(){if(Cancel)throw new OperationCanceledException();}
    static long downloaded;
    static string Hex(byte[] hash){return BitConverter.ToString(hash).Replace("-","").ToLowerInvariant();}
    static string Digest(Stream s){using(var h=SHA256.Create())return Hex(h.ComputeHash(s));}
    static string HashFile(string path){using(var f=File.OpenRead(path))return Digest(f);}
    static void Advance(long bytes,string status){
        long total=Interlocked.Add(ref downloaded,bytes);
        Report(status,String.Format("{0:N0} / {1:N0} MB",total/1000000.0,Spec.archiveBytes/1000000.0),(int)(total*700/Spec.archiveBytes));
    }
    static void Plain(string dir){
        if(Directory.Exists(dir)&&(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("此位置是链接目录，已停止写入。请检查 "+dir);
    }
    static void Ensure(string path){Directory.CreateDirectory(path);Plain(path);}
    static string Child(string folder,string rel){
        if(String.IsNullOrEmpty(rel)||rel.Contains(":")||Path.IsPathRooted(rel)||rel.Split('\\','/').Any(x=>x==""||x=="."||x==".."))
            throw new InvalidDataException("文件路径不合法");
        string target=Path.GetFullPath(Path.Combine(folder,rel));
        if(!target.StartsWith(Path.GetFullPath(folder)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("文件超出安装目录");
        return target;
    }
    static void SafeFile(string folder,string file){
        string d=Path.GetDirectoryName(file);
        while(d!=null&&d.Length>=folder.Length){Plain(d);d=Path.GetDirectoryName(d);}
        if(File.Exists(file)&&(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("文件是链接，已保留 "+file);
    }
    static HttpWebResponse OpenURL(Piece p){
        var req=(HttpWebRequest)WebRequest.Create(BaseURL+p.file);
        req.UserAgent="Aralun-Setup/1.0";
        req.Timeout=50000;req.ReadWriteTimeout=50000;req.AutomaticDecompression=DecompressionMethods.None;
        var res=(HttpWebResponse)req.GetResponse();
        if(res.StatusCode!=HttpStatusCode.OK||res.ResponseUri.Scheme!="https"||(res.ContentLength>=0&&res.ContentLength!=p.bytes)){
            res.Dispose();throw new InvalidDataException("GitHub 文件长度不正确");
        }
        return res;
    }
    static string Transfer(Stream input,Stream dest,int len,bool showProgress,out int copied){
        byte[] b=new byte[262144];copied=0;int announced=0;
        using(var h=SHA256.Create()){
            while(copied<len){
                Check();
                int n=input.Read(b,0,Math.Min(len-copied,b.Length));
                if(n==0)throw new EndOfStreamException("文件未下载完整");
                if(dest!=null)dest.Write(b,0,n);
                h.TransformBlock(b,0,n,null,0);copied+=n;
                if(showProgress&&copied-announced>=1048576){Advance(copied-announced,"正在下载世界数据");announced=copied;}
            }
            if(showProgress&&copied>announced)Advance(copied-announced,"正在下载世界数据");
            h.TransformFinalBlock(b,0,0);return Hex(h.Hash);
        }
    }
    static void Fetch(Piece p,string file,bool resume){
        Check();
        using(var target=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.ReadWrite,131072)){
            int n;
            if(resume){
                target.Position=p.start;
                if(Transfer(target,null,p.bytes,false,out n)==p.sha256){Advance(p.bytes,"正在复用已校验的数据");return;}
            }
            string local=Path.Combine(SourceDir,p.file);
            for(int attempt=0;attempt<5;attempt++){
                Check();
                int taken=0;
                try{
                    target.Position=p.start;
                    string sum;
                    if(attempt==0&&File.Exists(local)){
                        using(var src=File.OpenRead(local))sum=Transfer(src,target,p.bytes,true,out taken);
                    } else {
                        using(var response=OpenURL(p))
                        using(var socket=response.GetResponseStream())
                            sum=Transfer(socket,target,p.bytes,true,out taken);
                    }
                    target.Flush();
                    if(sum!=p.sha256)throw new InvalidDataException("下载内容校验失败");
                    return;
                } catch(OperationCanceledException){throw;}
                catch(Exception ex){
                    Interlocked.Add(ref downloaded,-taken);
                    if(attempt==4)throw new IOException("未能获取 "+p.file+"。请检查 GitHub 连接，再点击重试。\n"+ex.Message,ex);
                    Report("连接中断，正在重试",p.file,-1);
                    for(int j=0;j<12*(attempt+1);j++){Check();Thread.Sleep(150);}
                }
            }
        }
    }
    static void FetchAll(string file){
        downloaded=0;
        SafeFile(Cache,file);
        bool existing=File.Exists(file)&&new FileInfo(file).Length==Spec.archiveBytes;
        using(var fs=new FileStream(file,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            fs.SetLength(Spec.archiveBytes);
        }
        var opts=new ParallelOptions {MaxDegreeOfParallelism=3};
        Parallel.ForEach(Spec.parts,opts,(p,state)=>{if(!state.ShouldExitCurrentIteration)Fetch(p,file,existing);});
    }
    static void Extract(Stream zip,string stage){
        var records=new List<string>();
        long total=0;int count=0;
        using(var archive=new ZipArchive(zip,ZipArchiveMode.Read,true)){
            if(archive.Entries.Count!=Spec.files)throw new InvalidDataException("安装包文件数异常");
            foreach(var v in archive.Entries){
                Check();
                if(!v.FullName.StartsWith(Prefix,StringComparison.Ordinal))throw new InvalidDataException("包结构不正确");
                string rel=v.FullName.Substring(Prefix.Length).Replace('/','\\');
                string dest=Child(stage,rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if(v.Length>int.MaxValue||total+v.Length>Spec.expandedBytes)throw new InvalidDataException("展开体积异常");
                string hash;int len;
                using(var src=v.Open())
                using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536)){
                    hash=Transfer(src,f,(int)v.Length,false,out len);
                }
                total+=len;count++;records.Add(hash+"\t"+rel);
                if(count%40==0||len>1048576)Report("正在展开场景和渲染引擎",String.Format("{0:N0} / {1:N0} 文件",count,Spec.files),740+(int)(230*total/Spec.expandedBytes));
            }
        }
        if(total!=Spec.expandedBytes||!File.Exists(Path.Combine(stage,Entry))||!File.Exists(Path.Combine(stage,@"content\World.blend")))
            throw new InvalidDataException("场景数据缺失");
        File.WriteAllLines(Path.Combine(stage,".installed"),records,Encoding.UTF8);
    }
    static void Shortcut(string folder,bool remove){
        string file=Path.Combine(folder,Title+".lnk");
        if(remove&&!File.Exists(file))return;
        Type shell=Type.GetTypeFromProgID("WScript.Shell");
        dynamic host=Activator.CreateInstance(shell);
        dynamic link=host.CreateShortcut(file);
        try{
            if(remove){
                if(String.Equals((string)link.TargetPath,ProgramPath,StringComparison.OrdinalIgnoreCase))File.Delete(file);
            }else{
                link.TargetPath=ProgramPath;link.WorkingDirectory=AppDir;link.IconLocation=ProgramPath+",0";
                link.Description="阿拉仑 · 从高山垭口到沙海";link.Save();
            }
        }finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(host);}
    }
    static void Register(){
        if(!String.Equals(Uninstaller,Me,StringComparison.OrdinalIgnoreCase)){
            SafeFile(Root,Uninstaller);File.Copy(Me,Uninstaller,true);
        }
        if(!testing)using(var key=Registry.CurrentUser.CreateSubKey(Reg)){
            key.SetValue("DisplayName",Title);
            key.SetValue("DisplayVersion",Version);
            key.SetValue("Publisher","Daoge622");
            key.SetValue("InstallLocation",AppDir);
            key.SetValue("DisplayIcon",ProgramPath+",0");
            key.SetValue("UninstallString","\""+Uninstaller+"\" --remove");
            key.SetValue("NoModify",1);key.SetValue("NoRepair",1);
            key.SetValue("EstimatedSize",(int)(Spec.expandedBytes/1024));
        }
        Shortcut(Menu,false);Shortcut(Desk,false);
    }
    internal static void Setup(){
        if(!Environment.Is64BitOperatingSystem)throw new NotSupportedException("请在 64 位 Windows 上安装。");
        Ensure(Root);
        Plain(AppDir);
        if(Installed){Register();return;}
        if(Directory.Exists(AppDir))throw new IOException("已有同名文件夹。请先将里面的个人文件移走并重命名该文件夹。\n"+AppDir);
        Ensure(Cache);string file=Path.Combine(Cache,"payload.partial");
        long requirement=Spec.expandedBytes+384L*1024*1024+(File.Exists(file)?Math.Max(0,Spec.archiveBytes-new FileInfo(file).Length):Spec.archiveBytes);
        if(new DriveInfo(Path.GetPathRoot(Root)).AvailableFreeSpace<requirement)throw new IOException("请为安装盘预留至少 8 GB 空间。");
        Report("正在核对下载进度","准备中",0);
        FetchAll(file);Check();
        Report("校验完整安装包","SHA-256",711);
        string stage=Path.Combine(Root,"stage-"+Guid.NewGuid().ToString("N").Substring(0,14));
        Ensure(stage);
        try{
            using(var fs=File.OpenRead(file)){
                if(Digest(fs)!=Spec.sha256)throw new InvalidDataException("归档校验未通过，请重试。");
                fs.Position=0;Extract(fs,stage);
            }
            Check();Report("创建快捷方式","即将完成",985);
            Directory.Move(stage,AppDir);
            Register();
        }finally{
            if(Directory.Exists(stage)&&Path.GetDirectoryName(Path.GetFullPath(stage))==Path.GetFullPath(Root)&&Path.GetFileName(stage).StartsWith("stage-")){
                Plain(stage);Directory.Delete(stage,true);
            }
        }
        try{File.Delete(file);Directory.Delete(Cache,false);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static void Launch(){
        Process.Start(new ProcessStartInfo(ProgramPath){WorkingDirectory=AppDir,UseShellExecute=true});
    }
    static bool Running(){
        foreach(string name in new[]{"山野漫游","blender"}){
            foreach(var p in Process.GetProcessesByName(name))using(p){
                try{if(p.MainModule.FileName.StartsWith(AppDir+"\\",StringComparison.OrdinalIgnoreCase))return true;}catch{}
            }
        }
        return false;
    }
    internal static void Remove(){
        if(Running())throw new IOException("请先关闭漫游窗口，并等待本软件的 Blender 出图结束。");
        Plain(Root);Plain(AppDir);
        string ledger=Path.Combine(AppDir,".installed");SafeFile(AppDir,ledger);
        if(File.Exists(ledger)){
            var list=File.ReadAllLines(ledger);
            int done=0;
            var dirs=new HashSet<string>();
            foreach(string line in list){
                string[] fields=line.Split('\t');
                if(fields.Length!=2||fields[0].Length!=64)throw new InvalidDataException("安装清单损坏");
                string file=Child(AppDir,fields[1]);SafeFile(AppDir,file);
                if(File.Exists(file)&&HashFile(file)==fields[0])File.Delete(file);
                string parent=Path.GetDirectoryName(file);
                while(parent.Length>AppDir.Length){dirs.Add(parent);parent=Path.GetDirectoryName(parent);}
                if(++done%40==0)Report("正在移除程序文件","保留相册与修改过的文件",done*980/list.Length);
            }
            File.Delete(ledger);
            foreach(string dir in dirs.OrderByDescending(x=>x.Length)){
                if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir,false);
            }
        }
        Shortcut(Desk,true);Shortcut(Menu,true);
        if(!testing)Registry.CurrentUser.DeleteSubKey(Reg,false);
        if(File.Exists(Uninstaller)&&HashFile(Uninstaller)==HashFile(Me))File.Delete(Uninstaller);
        if(Directory.Exists(AppDir)&&Directory.EnumerateFileSystemEntries(AppDir).Any()){
            string dest=Path.Combine(Root,"保留文件-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.Move(AppDir,dest);
            if(!testing)Process.Start(new ProcessStartInfo(dest){UseShellExecute=true});
        }
        foreach(string s in new[]{AppDir,Root})if(Directory.Exists(s)&&!Directory.EnumerateFileSystemEntries(s).Any())Directory.Delete(s,false);
    }
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread]static int Main(string[] args){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        ServicePointManager.DefaultConnectionLimit=8;
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(String.Equals(Me,Uninstaller,StringComparison.OrdinalIgnoreCase)){
                string copy=Path.Combine(Path.GetTempPath(),"Aralun-"+Guid.NewGuid().ToString("N")+".exe");
                File.Copy(Me,copy,false);
                Process.Start(new ProcessStartInfo(copy,"--remove-worker "+Process.GetCurrentProcess().Id){UseShellExecute=false});
                return 0;
            }
            if(args.Length==2&&args[0]=="--remove-worker"){
                Removing=true;int id;
                if(int.TryParse(args[1],out id))try{using(var p=Process.GetProcessById(id))p.WaitForExit(4000);}catch(ArgumentException){}
                if(MessageBox.Show("卸载山野漫游？相册和修改过的文件会保留。",Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return 0;
            }
            bool created;
            using(var m=new Mutex(true,@"Local\AralunExplorerSetup_1",out created)){
                if(!created){MessageBox.Show("已有安装或卸载任务正在进行。",Title);return 1;}
                Application.Run(new Window());
            }
            return 0;
        }catch(Exception e){MessageBox.Show(e.Message,Title);return 2;}

    }


}
}
