using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class RustDeskHiddenLease {
 const int SW_HIDE=0;
 const uint WM_CLOSE=0x0010;
 delegate bool EnumWindowsProc(IntPtr hWnd,IntPtr lParam);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb,IntPtr lParam);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hWnd,int nCmdShow);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd,out uint pid);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd,uint msg,IntPtr w,IntPtr l);

 sealed class WindowRef { internal IntPtr Handle; internal int Pid; internal long StartTicks; internal string Path=""; }
 readonly string exe,appName,configPath;
 readonly HashSet<long> visibleBefore=new HashSet<long>();
 readonly List<WindowRef> hiddenOwned=new List<WindowRef>();
 Process launched;
 long launchedStartTicks;
 string launchedPath="";
 bool configChanged;
 string originalStopLine="";
 static readonly Regex StopLine=new Regex(@"^(\s*stop-service\s*=\s*)(['""])([^'""]*)\2(\s*(?:#.*)?)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

 internal RustDeskHiddenLease(string exePath,string configuredAppName):this(exePath,configuredAppName,null){}
 internal RustDeskHiddenLease(string exePath,string configuredAppName,string configOverride){
  exe=Path.GetFullPath(exePath);appName=configuredAppName;
  configPath=string.IsNullOrWhiteSpace(configOverride)?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"RustDesk","config","RustDesk2.toml"):Path.GetFullPath(configOverride);
 }
 static string[] Split(string s){return s.Replace("\r\n","\n").Replace("\r","\n").Split('\n');}
 static string Join(IEnumerable<string> a,bool crlf){return string.Join(crlf?"\r\n":"\n",a);}
 static void AtomicWrite(string path,string text){
  string tmp=path+".songpc-"+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllText(tmp,text,new UTF8Encoding(false));
  try{File.Replace(tmp,path,null,true);}catch{File.Copy(tmp,path,true);File.Delete(tmp);}
 }
 void EnableReceiver(){
  if(!File.Exists(configPath))return;
  string text=File.ReadAllText(configPath,Encoding.UTF8);bool crlf=text.Contains("\r\n");
  var a=Split(text);bool options=false;
  for(int i=0;i<a.Length;i++){
   string t=a[i].Trim();
   if(t.StartsWith("[")&&t.EndsWith("]")){options=t.Equals("[options]",StringComparison.OrdinalIgnoreCase);continue;}
   if(!options)continue;
   var m=StopLine.Match(a[i]);if(!m.Success)continue;
   if(!m.Groups[3].Value.Equals("Y",StringComparison.OrdinalIgnoreCase))return;
   originalStopLine=a[i];
   a[i]=m.Groups[1].Value+m.Groups[2].Value+m.Groups[2].Value+m.Groups[4].Value;
   AtomicWrite(configPath,Join(a,crlf));configChanged=true;return;
  }
 }
 void RestoreReceiverSetting(){
  if(!configChanged||!File.Exists(configPath))return;
  string text=File.ReadAllText(configPath,Encoding.UTF8);bool crlf=text.Contains("\r\n");
  var a=new List<string>(Split(text));bool options=false;int section=-1,insertAt=-1;
  for(int i=0;i<a.Count;i++){
   string t=a[i].Trim();
   if(t.StartsWith("[")&&t.EndsWith("]")){
    if(options&&insertAt<0)insertAt=i;
    options=t.Equals("[options]",StringComparison.OrdinalIgnoreCase);if(options)section=i;continue;
   }
   if(!options)continue;
   var m=StopLine.Match(a[i]);if(m.Success){a[i]=originalStopLine;AtomicWrite(configPath,Join(a,crlf));configChanged=false;return;}
  }
  if(section>=0){if(insertAt<0)insertAt=a.Count;a.Insert(insertAt,originalStopLine);AtomicWrite(configPath,Join(a,crlf));configChanged=false;}
 }
 static string ProcPath(int pid){
  try{using(var p=Process.GetProcessById(pid)){return Path.GetFullPath(p.MainModule.FileName);}}catch{return "";}
 }
 static long ProcStart(int pid){
  try{using(var p=Process.GetProcessById(pid)){return p.StartTime.ToUniversalTime().Ticks;}}catch{return 0;}
 }
 Dictionary<long,int> VisibleMatching(){
  var d=new Dictionary<long,int>();
  EnumWindows((h,l)=>{
   if(!IsWindowVisible(h))return true;
   uint pid;GetWindowThreadProcessId(h,out pid);if(pid==0)return true;
   string p=ProcPath((int)pid);
   if(p!=""&&p.Equals(exe,StringComparison.OrdinalIgnoreCase))d[h.ToInt64()]=(int)pid;
   return true;
  },IntPtr.Zero);
  return d;
 }
 void Snapshot(){visibleBefore.Clear();hiddenOwned.Clear();foreach(var x in VisibleMatching())visibleBefore.Add(x.Key);}
 void HideNewWindows(){
  foreach(var x in VisibleMatching()){
   if(visibleBefore.Contains(x.Key)||hiddenOwned.Exists(o=>o.Handle.ToInt64()==x.Key))continue;
   long st=ProcStart(x.Value);string p=ProcPath(x.Value);if(st==0||p=="")continue;
   ShowWindowAsync(new IntPtr(x.Key),SW_HIDE);
   hiddenOwned.Add(new WindowRef{Handle=new IntPtr(x.Key),Pid=x.Value,StartTicks=st,Path=p});
  }
 }
 bool Valid(WindowRef o){
  if(!IsWindow(o.Handle))return false;
  uint pid;GetWindowThreadProcessId(o.Handle,out pid);if(pid!=(uint)o.Pid)return false;
  return ProcStart(o.Pid)==o.StartTicks&&ProcPath(o.Pid).Equals(o.Path,StringComparison.OrdinalIgnoreCase);
 }
 bool LaunchedValid(){
  if(launched==null)return false;
  try{return !launched.HasExited&&launched.StartTime.ToUniversalTime().Ticks==launchedStartTicks&&Path.GetFullPath(launched.MainModule.FileName).Equals(launchedPath,StringComparison.OrdinalIgnoreCase);}catch{return false;}
 }
 internal void Start(){
  Snapshot();EnableReceiver();
  try{
   var si=new ProcessStartInfo(exe,""){UseShellExecute=false,CreateNoWindow=false,WindowStyle=ProcessWindowStyle.Hidden};
   si.EnvironmentVariables["RUSTDESK_APPNAME"]=appName;
   launched=Process.Start(si);if(launched==null)throw new InvalidOperationException("RustDesk hidden start failed");
   launchedStartTicks=launched.StartTime.ToUniversalTime().Ticks;launchedPath=Path.GetFullPath(exe);
   var until=Environment.TickCount+4500;
   do{
    HideNewWindows();
    if(Environment.TickCount>=until)break;
    Thread.Sleep(20);
   }while(true);
   HideNewWindows();
   // A portable single-instance launch may hand off to an existing tray process and exit.
   // That is acceptable; readiness is verified by the caller against the rendezvous server.
  }catch{StopAndRestore(1500);throw;}
 }
 internal string StopAndRestore(int timeoutMs){
  bool closedWindow=false,killedOwned=false;
  try{
   foreach(var o in hiddenOwned)if(Valid(o)){PostMessage(o.Handle,WM_CLOSE,IntPtr.Zero,IntPtr.Zero);closedWindow=true;}
   int until=Environment.TickCount+Math.Max(0,timeoutMs);
   while(Environment.TickCount<until){
    bool any=false;foreach(var o in hiddenOwned)if(Valid(o)){any=true;break;}
    if(!any)break;Thread.Sleep(50);
   }
   if(LaunchedValid()){
    try{launched.CloseMainWindow();}catch{}
    try{if(!launched.WaitForExit(700)){launched.Kill();killedOwned=true;launched.WaitForExit(Math.Max(0,timeoutMs-700));}}catch{}
   }
  }finally{
   try{RestoreReceiverSetting();}catch{}
   if(launched!=null){launched.Dispose();launched=null;}
  }
  if(configChanged)return "restore_failed";
  if(killedOwned)return "owned_killed";
  if(closedWindow)return "window_closed";
  return "clean";
 }
 internal bool ChangedStopServiceForTest { get { return configChanged; } }
 internal int HiddenWindowCountForTest { get { return hiddenOwned.Count; } }
}
