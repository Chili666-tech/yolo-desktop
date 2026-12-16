using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Text.RegularExpressions;
using System.Drawing;
class Desktop {
 const string Repo="https://github.com/cyancity/yolo-desktop",Name="YOLO Desktop";
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YoloDesktop");
 static string At(string path){return Path.Combine(root,path);}
 static string bin=Application.StartupPath;
 static string[] files={"topbar.exe","StageManagerForWindows.exe","DeskFold.exe"};
 static bool Has(string feature){return File.Exists(Path.Combine(bin,feature+".on"));}
 static string Hash(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 static string Verify(string manifest,string file){
  string[] p=manifest.Trim().Split(' ');
  if(p.Length!=3||!Regex.IsMatch(p[0],@"^\d+\.\d+\.\d+$")||!Regex.IsMatch(p[1],"^[0-9A-F]{64}$"))throw new InvalidDataException();
  using(var key=new RSACryptoServiceProvider())
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("PublicKey"))){
   key.PersistKeyInCsp=false;key.FromXmlString(r.ReadToEnd());
   if(!key.VerifyData(Encoding.ASCII.GetBytes(p[0]+" "+p[1]),"SHA256",Convert.FromBase64String(p[2])))throw new InvalidDataException("更新签名无效");
  }
  if(file!=null&&Hash(file)!=p[1])throw new InvalidDataException("更新校验失败");
  return p[0];
 }
 static Process Start(string exe,string args){
  var p=new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false};
  p.EnvironmentVariables["STAGEMANAGER_DATA_DIR"]=At("Stage");
  return Process.Start(p);
 }
 static string Read(string f){return File.ReadAllText(Path.Combine(bin,f)).Trim();}
 static void Fetch(bool manual){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  using(var wc=new WebClient()){
   wc.Headers["User-Agent"]="YOLODesktop/"+Read("version.txt");
   string manifest=wc.DownloadString(Repo+"/releases/latest/download/update.txt");
   string v=Verify(manifest,null);
   if(new Version(v)<=new Version(Read("version.txt"))){if(manual)MessageBox.Show("已是最新公开版 "+v,Name);return;}
   string marker=At("notified.txt");
   if(!manual&&File.Exists(marker)&&File.ReadAllText(marker)==v)return;
   if(!manual)File.WriteAllText(marker,v);
   if(MessageBox.Show("YOLO Desktop "+v+" 已发布。下载并验证安装包？安装时将重启所选桌面组件。",Name,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   string path=At("YOLO-Desktop-"+Guid.NewGuid().ToString("N")+".exe");
   wc.DownloadFile(Repo+"/releases/download/v"+v+"/YOLO-Desktop.exe",path);
   Verify(manifest,path);
   Start(path,"");
  }
 }
 delegate bool EnumProc(IntPtr hwnd,IntPtr param);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,IntPtr arg);
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder buf,int len);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 static bool Own(Process p){
  try{return string.Equals(Path.GetDirectoryName(p.MainModule.FileName),bin,StringComparison.OrdinalIgnoreCase);}catch{return false;}
 }
 static Process[] Running(int i){
  int sid=Process.GetCurrentProcess().SessionId;
  return Process.GetProcessesByName(Path.GetFileNameWithoutExtension(files[i])).Where(p=>p.SessionId==sid).ToArray();
 }
 static void Stop(){
  EventWaitHandle signal;
  if(EventWaitHandle.TryOpenExisting(@"Local\YoloDesktopStop",out signal)){
   using(signal)signal.Set();
  }
  foreach(int i in new[]{2,1,0})foreach(var p in Running(i)){
   if(!Own(p))continue;
   if(i==1)Start(p.MainModule.FileName,"--quit");
   else EnumWindows(delegate(IntPtr h,IntPtr arg){
    int id;GetWindowThreadProcessId(h,out id);if(id!=p.Id)return true;
    var cls=new StringBuilder(128);GetClassName(h,cls,128);
    if(i==0?cls.ToString()=="topbar":cls.ToString().StartsWith("WindowsForms10.Window"))
     PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);
    return true;
   },IntPtr.Zero);
   if(!p.WaitForExit(8000))throw new Exception("请从托盘退出 "+files[i]+" 后重试。");
  }
  foreach(var ctl in Process.GetProcessesByName("DesktopControl"))
   if(ctl.Id!=Process.GetCurrentProcess().Id&&Own(ctl)&&!ctl.WaitForExit(5000))throw new Exception("请关闭更新提示后重试。");
  var hidden=At(@"Drawer\hidden.txt");
  if(File.Exists(hidden)&&new FileInfo(hidden).Length>0&&Running(2).Length==0&&File.Exists(Path.Combine(bin,files[2])))
   Start(Path.Combine(bin,files[2]),"--restore").WaitForExit(4000);
  if(File.Exists(At(@"Bar\topbar-taskbar-state.txt"))&&Running(0).Length==0&&File.Exists(Path.Combine(bin,files[0])))
   Start(Path.Combine(bin,files[0]),"--restore").WaitForExit(4000);
 }
 static void Launch(){
  foreach(int i in new[]{1,2,0})if(Has("part"+i)){
   if(Running(i).Any(p=>!Own(p)))throw new Exception("请先退出已有的 "+files[i]+"，避免两个版本同时运行。");
  }
  foreach(int i in new[]{1,2,0})if(Has("part"+i)&&Running(i).Length==0){
   var p=Start(Path.Combine(bin,files[i]),i==2?"--login":i==1?"--mygo-opened-at-login":"");
   if(p.WaitForExit(550))throw new Exception("未能启动 "+files[i]+"，请检查其他桌面组件。");
   if(i==0)Start(Application.ExecutablePath,"--guard "+p.Id);
  }
 }
 static int Main(string[] args){
  string mode=args.FirstOrDefault()??"--start";
  try{
   if(mode=="--verify"){Console.WriteLine(Verify(File.ReadAllText(args[1]),args[2]));return 0;}
   if(mode=="--guard"){
    using(var bar=Process.GetProcessById(int.Parse(args[1]))){
     if(!Own(bar)||bar.ProcessName!="topbar")return 1;
     bar.WaitForExit();
    }
    if(File.Exists(At(@"Bar\topbar-taskbar-state.txt"))&&Running(0).Length==0)
     Start(Path.Combine(bin,files[0]),"--restore").WaitForExit(5000);
    return 0;
   }
   if(mode=="--check"){Fetch(true);return 0;}
   if(mode=="--stop"){Stop();return 0;}
   if(mode=="--probe"){
    for(int i=0;i<3;i++)if(args.Contains(i.ToString())&&Running(i).Any(p=>!Own(p)))return 10+i;
    return 0;
   }
   if(mode=="--watch"){
    bool first;
    using(var m=new Mutex(true,@"Local\YoloDesktopUpdates",out first)){
     if(!first)return 0;
     using(var quit=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\YoloDesktopStop")){
     var version=Read("version.txt");
     while(Has("updates")&&Read("version.txt")==version){
      ThreadPool.QueueUserWorkItem(delegate{try{Fetch(false);}catch(Exception){}});
      if(quit.WaitOne(TimeSpan.FromMinutes(30)))break;
     }
     }
    }
    return 0;
   }
   Launch();
   if(Has("updates"))Start(Application.ExecutablePath,"--watch");
   return 0;
  }catch(Exception ex){
   if(mode=="--verify"||mode=="--watch"||mode=="--guard")return 1;
   if(mode=="--start")try{Stop();}catch(Exception){}
   MessageBox.Show(ex.Message,Name,MessageBoxButtons.OK,MessageBoxIcon.Warning);
   return 1;
  }
 }
}
