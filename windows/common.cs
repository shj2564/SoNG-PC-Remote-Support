using System;
using System.IO;
using System.Net;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
internal static class Api {
 internal const string ConfiguredAppName="rustdesk-host=song119.kro.kr,key=L7O7N09JgYNsW6DNHRy4IqMK4z0yqaNyn1oeYllXtic=,relay=song119.kro.kr,.exe";
 internal const string Base="https://song119.kro.kr/";
 internal static JavaScriptSerializer Json=new JavaScriptSerializer();
 internal static Dictionary<string,object> Call(string path,Dictionary<string,object> data,string token=null){
  var r=(HttpWebRequest)WebRequest.Create(Base+path);r.Method=data==null?"GET":"POST";r.Timeout=10000;r.ReadWriteTimeout=10000;r.AllowAutoRedirect=false;
  if(token!=null)r.Headers[HttpRequestHeader.Authorization]="Bearer "+token;
  if(data!=null){var b=Encoding.UTF8.GetBytes(Json.Serialize(data));r.ContentType="application/json";r.ContentLength=b.Length;using(var s=r.GetRequestStream())s.Write(b,0,b.Length);}
  using(var p=r.GetResponse())using(var s=new StreamReader(p.GetResponseStream(),Encoding.UTF8))return Json.Deserialize<Dictionary<string,object>>(s.ReadToEnd());
 }
 internal static Dictionary<string,object> D(params string[] a){var d=new Dictionary<string,object>();for(int i=0;i<a.Length;i+=2)d.Add(a[i],a[i+1]);return d;}
 internal static string S(Dictionary<string,object> d,string k){object o;return d.TryGetValue(k,out o)?Convert.ToString(o):"";}
 internal static string CleanId(string o){
  if(string.IsNullOrWhiteSpace(o))return "";
  foreach(Match m in Regex.Matches(o,@"(?<![0-9])([0-9][0-9 \t\r\n-]{4,24}[0-9])(?![0-9])")){
   string id=Regex.Replace(m.Groups[1].Value,@"[\s-]+","");
   if(Regex.IsMatch(id,@"^[0-9]{6,16}$"))return id;
  }
  return "";
 }
 internal static string RunId(string exe,string mode){
  try{
   ProcessStartInfo si;
   if(mode=="ps"){
    string ps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe");
    if(!File.Exists(ps))ps="powershell.exe";
    string ep=exe.Replace("'","''");
    string a="-NoProfile -NonInteractive -Command \"& '"+ep+"' --get-id | Out-String\"";
    si=new ProcessStartInfo(ps,a){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};si.EnvironmentVariables["RUSTDESK_APPNAME"]=ConfiguredAppName;
   }else{
    string com=Environment.GetEnvironmentVariable("ComSpec")??"cmd.exe";
    string a="/d /s /c \"\""+exe.Replace("\"","\"\"")+"\" --get-id | more\"";
    si=new ProcessStartInfo(com,a){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};si.EnvironmentVariables["RUSTDESK_APPNAME"]=ConfiguredAppName;
   }
   using(var q=Process.Start(si)){
    if(!q.WaitForExit(1800)){try{q.Kill();}catch{}return "";}
    return CleanId(q.StandardOutput.ReadToEnd()+" "+q.StandardError.ReadToEnd());
   }
  }catch{return "";}
 }
 internal static string Id(string p){
  var paths=new List<string>();
  Action<string> add=x=>{if(!string.IsNullOrWhiteSpace(x)&&File.Exists(x)&&!paths.Any(v=>string.Equals(v,x,StringComparison.OrdinalIgnoreCase))&&paths.Count<3)paths.Add(x);};
  try{foreach(var q in Process.GetProcessesByName("rustdesk"))if(q.MainWindowHandle!=IntPtr.Zero)try{add(q.MainModule.FileName);}catch{}}catch{}
  try{foreach(var q in Process.GetProcessesByName("rustdesk"))try{add(q.MainModule.FileName);}catch{}}catch{}
  add(p);
  if(paths.Count<3)add(Installed());
  if(paths.Count<3)add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RustDesk","rustdesk.exe"));
  foreach(string x in paths){
   string id=RunId(x,"ps");if(id!="")return id;
   id=RunId(x,"cmd");if(id!="")return id;
  }
  return "";
 }
 internal static string RunningRustDesk(){try{foreach(var q in Process.GetProcessesByName("rustdesk"))try{string p=q.MainModule.FileName;if(!string.IsNullOrWhiteSpace(p)&&File.Exists(p))return p;}catch{}}catch{}return null;}
 internal static string Installed(){foreach(string p in new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"RustDesk","RustDesk.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"RustDesk","RustDesk.exe")})if(File.Exists(p))return p;return null;}
 internal static void Connect(string id){if(!Regex.IsMatch(id,@"^[0-9]{6,16}$"))throw new InvalidOperationException("Invalid ID");string p=Installed();if(p==null)throw new InvalidOperationException("RustDesk 설치가 필요합니다.");StartRustDesk(p,"--connect "+id+"/r --request-approval");}
 internal static Process StartRustDesk(string exe,string args){var si=new ProcessStartInfo(exe,args){UseShellExecute=false};si.EnvironmentVariables["RUSTDESK_APPNAME"]=ConfiguredAppName;return Process.Start(si);}
 internal static string Hash(string p){using(var f=File.OpenRead(p))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 internal static void Setup(){ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);}
}
