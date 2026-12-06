using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Globalization;
using System.Net;
internal static class Integration{
 static object Get(object o,string name){return o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static void Set(object o,string name,object v){o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);}
 static int n;
 static void Check(bool v,string msg){if(!v)throw new Exception(msg);Console.WriteLine("PASS "+msg);n++;}
 static bool HttpCode(Func<object> f,int code){try{f();return false;}catch(WebException ex){var r=ex.Response as HttpWebResponse;if(r==null)return false;int c=(int)r.StatusCode;r.Close();return c==code;}}
 [STAThread]static void Main(){
  Api.Setup(); const string token="integration-test-admin";
  var r=Api.Call("api/request",Api.D("id","123456789","invite",""));
  var req=Api.S(r,"request");var sec=Api.S(r,"secret");
  var q=Api.D("request",req,"secret",sec);
  Check(HttpCode(()=>Api.Call("api/closed",q),409),"premature receipt rejected");
  Check(HttpCode(()=>Api.Call("api/closed",Api.D("request",req,"secret","wrong")),404),"wrong secret rejected");
  var claim=Api.Call("api/admin/claim",Api.D("request",req),token);
  Check(Api.S(claim,"state")=="claimed","isolated claim");
  var admin=new Admin(token); ((Timer)Get(admin,"timer")).Stop();
  Set(admin,"activeRequest",req);Set(admin,"activeId","123456789");Set(admin,"launchedAt",DateTimeOffset.Parse("2026-12-06T11:22:50+09:00",CultureInfo.InvariantCulture));
  var user=new Support(); Set(user,"request",req);Set(user,"secret",sec);Set(user,"lastState","pending");
  Check(!user.ReportClosed(),"receipt unavailable before form closure");
  bool closed=false;bool sent=false;int exit=1;
  user.FormClosed+=(s,e)=>{closed=true;Console.WriteLine("PASS actual Support.FormClosed event");n++;};
  var watchdog=new Timer{Interval=15000};watchdog.Tick+=(s,e)=>{watchdog.Stop();Console.WriteLine("FAIL timeout");Application.ExitThread();};
  user.Shown+=async(s,e)=>{
   try{
    ((Timer)Get(user,"timer")).Start();
    var t=(Task)typeof(Admin).GetMethod("CheckSession",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(admin,null);
    await t;
    var state=Api.Call("api/status",q);
    Check(Api.S(state,"state")=="finished","actual Admin.CheckSession to broker");
    Check(Api.S(state,"closed")=="False","finished not falsely acknowledged");
    sent=true;
   }catch(Exception ex){Console.WriteLine("FAIL "+ex.GetType().Name+" "+ex.Message);Application.ExitThread();}
  };
  watchdog.Start();Application.Run(user);watchdog.Stop();
  if(closed&&sent){
   Check(user.ReportClosed(),"actual closed receipt after message loop");
   Check(Api.S(Api.Call("api/admin/session",Api.D("request",req,"event","status"),token),"closed")=="True","admin receipt verified");
   Check(user.ReportClosed(),"idempotent receipt");
   exit=0;Console.WriteLine("PASS complete UI termination chain");Console.WriteLine("INTEGRATION_CHECKS="+n);
  }
  admin.Dispose();watchdog.Dispose();Environment.ExitCode=exit;
 }
}