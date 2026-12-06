using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal static class LifecycleTrace{
 static readonly object Gate=new object();
 static string Tag(string req){
  if(string.IsNullOrEmpty(req)||!Regex.IsMatch(req,@"\A[a-f0-9]{32}\z"))return "none";
  using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.ASCII.GetBytes(req)),0,6).Replace("-","").ToLowerInvariant();
 }
 internal static string ErrorCode(Exception ex){
  var w=ex as WebException;
  if(w!=null){var r=w.Response as HttpWebResponse;return r!=null?"HTTP_"+(int)r.StatusCode:"Web_"+w.Status;}
  return ex.GetType().Name;
 }
 internal static void Record(string role,string req,string evt){
  if(role!="client"&&role!="admin")return;
  if(string.IsNullOrEmpty(evt)||!Regex.IsMatch(evt,@"\A[a-zA-Z0-9_ ]{1,100}\z"))evt="invalid_event";
  try{lock(Gate){
   string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SoNGPC","diagnostics");
   Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,role+".log");
   if(File.Exists(path)&&new FileInfo(path).Length>=262144){string old=path+".1";if(File.Exists(old))File.Delete(old);File.Move(path,old);}
   File.AppendAllText(path,DateTimeOffset.UtcNow.ToString("o")+" "+Tag(req)+" "+evt+Environment.NewLine,Encoding.UTF8);
  }}catch{/* Diagnostics must not interrupt a support session. */}
 }
}
