using System;
internal static class OnlineCheckTests {
 static int n;
 static void Eq(string name,object got,object expected){if(!object.Equals(got,expected))throw new Exception(name+" got="+got+" expected="+expected);Console.WriteLine("PASS "+name);n++;}
 static void Main(){
  Eq("online",OnlineCheck.Parse(new byte[]{0xc2,1,3,0x0a,1,0x80}),OnlineCheck.State.Online);
  Eq("offline",OnlineCheck.Parse(new byte[]{0xc2,1,3,0x0a,1,0}),OnlineCheck.State.Offline);
  Eq("truncated",OnlineCheck.Parse(new byte[]{0xc2,1,3}),OnlineCheck.State.Unknown);
  Eq("other field",OnlineCheck.Parse(new byte[]{0xc2,1,3,0x12,1,0x80}),OnlineCheck.State.Unknown);
  Eq("extra state bits",OnlineCheck.Parse(new byte[]{0xc2,1,3,0x0a,1,0x81}),OnlineCheck.State.Unknown);
  Eq("request framing",BitConverter.ToString(OnlineCheck.Request("123456789")), "64-BA-01-16-0A-09-31-32-33-34-35-36-37-38-39-12-09-31-32-33-34-35-36-37-38-39");
  bool rejected=false;try{OnlineCheck.Request("invalid");}catch(ArgumentException){rejected=true;}Eq("invalid ID rejected",rejected,true);
  Console.WriteLine("READINESS_TESTS="+n);
  Console.WriteLine("LIVE_VM="+OnlineCheck.Query("1449180849"));
  Console.WriteLine("LIVE_ADMIN="+OnlineCheck.Query("10284406"));
 }
}