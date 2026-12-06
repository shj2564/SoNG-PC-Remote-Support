using System;
using System.IO;
using System.Globalization;
internal static class SessionWatchTests{
 static int count;
 static void Eq(string name,string actual,string expected){if(actual!=expected)throw new Exception(name+": "+actual+" expected "+expected);Console.WriteLine("PASS "+name);count++;}
 static string L(string time,string msg){return "[2026-12-06 "+time+" +09:00] INFO "+msg;}
 static void Main(){
  string id="123456789"; var since=DateTimeOffset.Parse("2026-12-06T09:57:18+09:00",CultureInfo.InvariantCulture);
  string start=L("09:57:19.677174","Session "+id+" start, use texture render: true");
  string video=L("09:57:25.808658","new video handler for display #0");
  string end=L("09:58:28.341632","Exit io_loop of id="+id);
  string fail=L("09:57:20.100000","Connection closed: ID does not exist(0)");
  Eq("claim alone",SessionWatch.Parse(new[]{start},id,since).State,"");
  Eq("video confirmed",SessionWatch.Parse(new[]{start,video},id,since).State,"connected");
  Eq("normal exit",SessionWatch.Parse(new[]{start,video,end},id,since).State,"finished");
  Eq("failed lookup",SessionWatch.Parse(new[]{start,fail},id,since).State,"failed");
  Eq("exit before video",SessionWatch.Parse(new[]{start,end},id,since).State,"");
  Eq("stale log",SessionWatch.Parse(new[]{L("09:56:00.000000","Session "+id+" start"),video,end},id,since).State,"");
  Eq("different id",SessionWatch.Parse(new[]{start,video,L("09:58:28.341632","Exit io_loop of id=987654321")},id,since).State,"");
  Eq("multiple sessions",SessionWatch.Parse(new[]{start,video,L("09:57:30.000000","Session 987654321 start"),end},id,since).State,"");
  Eq("same id repeated",SessionWatch.Parse(new[]{start,video,start,end},id,since).State,"");
  string relay=L("09:57:19.677174","Session "+id+"/r start, use texture render: true");
  Eq("forced relay normal exit",SessionWatch.Parse(new[]{relay,video,end},id,since).State,"finished");
  Eq("forced relay offline",SessionWatch.Parse(new[]{relay,L("09:57:20.100000","Connection closed: Remote desktop is offline(0)")},id,since).State,"failed");
  Eq("relay unrelated id",SessionWatch.Parse(new[]{relay,video,L("09:57:30.000000","Session 987654321/r start"),end},id,since).State,"");
  var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"RustDesk","log","flutter_ffi");
  Console.WriteLine("HISTORICAL_OBSERVATION="+SessionWatch.Observe(root,"1449180849",since));
  var latest=DateTimeOffset.Parse("2026-12-06T10:24:49+09:00",CultureInfo.InvariantCulture);
  Console.WriteLine("RELAY_HISTORICAL_OBSERVATION="+SessionWatch.Observe(root,"1449180849",latest));
  Console.WriteLine("PARSER_TESTS="+count);
 }
}