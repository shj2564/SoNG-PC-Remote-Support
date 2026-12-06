using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

internal static class SessionWatch {
 internal sealed class Result {
  internal string Key="", State="";
 }
 static readonly Regex Stamp=new Regex(@"^\[([^\]]+)\]",RegexOptions.CultureInvariant);
 static readonly Regex Start=new Regex(@"\bSession ([0-9]{6,16})(?:/r)? start\b",RegexOptions.CultureInvariant);
 static readonly Regex Exit=new Regex(@"\bExit io_loop of id=([0-9]{6,16})\b",RegexOptions.CultureInvariant);
 internal static Result Parse(IEnumerable<string> lines,string id,DateTimeOffset since) {
  var result=new Result();
  bool video=false, ended=false, failed=false;
  foreach(string line in lines) {
   var sm=Stamp.Match(line);DateTimeOffset ts;
   if(!sm.Success||!DateTimeOffset.TryParse(sm.Groups[1].Value,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out ts))continue;
   var start=Start.Match(line);
   if(start.Success) {
    if(result.Key!=""||start.Groups[1].Value!=id||ts<since)return new Result();
    result.Key=ts.UtcTicks.ToString(CultureInfo.InvariantCulture);continue;
   }
   if(result.Key=="")continue;
   if(line.IndexOf("new video handler for display",StringComparison.Ordinal)>=0&&!ended&&!failed)video=true;
   var ex=Exit.Match(line);
   if(ex.Success) {
    if(ex.Groups[1].Value!=id||ended)return new Result();
    ended=true;
   }
   if(!video&&(line.IndexOf("Connection closed: ID does not exist",StringComparison.Ordinal)>=0||line.IndexOf("Connection closed: Remote desktop is offline",StringComparison.Ordinal)>=0))failed=true;
  }
  if(result.Key!="")result.State=video?(ended?"finished":"connected"):(failed?"failed":"");
  return result;
 }
 internal static string Observe(string root,string id,DateTimeOffset since){
  try {
   if(!Directory.Exists(root))return "";
   var files=new DirectoryInfo(root).GetFiles("RustDesk_r*.log")
    .Where(f=>f.LastWriteTimeUtc>=since.UtcDateTime.AddSeconds(-2)).OrderByDescending(f=>f.LastWriteTimeUtc).Take(16);
   var hits=new Dictionary<string,string>();
   foreach(var file in files) {
    string[] lines;
    using(var fs=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     // If the log is too large to identify its complete session history, require manual finish.
     if(fs.Length>2*1024*1024)return "";
     using(var reader=new StreamReader(fs,Encoding.UTF8,true))lines=reader.ReadToEnd().Split('\n');
    }
    var r=Parse(lines,id,since);
    if(r.Key==""){
     // A fresh unrelated session start could make the observation ambiguous.
     foreach(string line in lines){
      var m=Start.Match(line);var t=Stamp.Match(line);DateTimeOffset dt;
      if(m.Success&&t.Success&&DateTimeOffset.TryParse(t.Groups[1].Value,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out dt)&&dt>=since)return "";
     }
     continue;
    }
    string old;
    if(hits.TryGetValue(r.Key,out old)){
     if(old==""||old=="connected"&&r.State=="finished")hits[r.Key]=r.State;
     else if(r.State!=""&&r.State!="connected"&&old!=r.State)return "";
    }else hits.Add(r.Key,r.State);
   }
   return hits.Count==1?hits.Values.First():"";
  }catch{return "";}
 }
}
