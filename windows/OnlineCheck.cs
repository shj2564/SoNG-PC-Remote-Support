using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

internal static class OnlineCheck {
 internal enum State { Unknown, Offline, Online }
 internal const string Host="song119.kro.kr";
 internal const int Port=21115;
 internal static byte[] Request(string id) {
  if(id==null||!Regex.IsMatch(id,@"\A[0-9]{6,16}\z"))throw new ArgumentException("Invalid local ID");
  byte[] v=Encoding.ASCII.GetBytes(id);
  using(var s=new MemoryStream()){
   // RustDesk hbb_common BytesCodec, OnlineRequest=23, id=1, peers=2.
   int inner=4+2*v.Length, size=3+inner;
   s.WriteByte((byte)(size<<2));s.WriteByte(0xba);s.WriteByte(0x01);s.WriteByte((byte)inner);
   s.WriteByte(0x0a);s.WriteByte((byte)v.Length);s.Write(v,0,v.Length);
   s.WriteByte(0x12);s.WriteByte((byte)v.Length);s.Write(v,0,v.Length);
   return s.ToArray();
  }
 }
 internal static State Parse(byte[] data) {
  // Single-peer OnlineResponse=24, states=1. Unknown format is never treated as ready.
  if(data==null||data.Length!=6||data[0]!=0xc2||data[1]!=0x01||data[2]!=0x03||data[3]!=0x0a||data[4]!=0x01)return State.Unknown;
  if(data[5]==0x80)return State.Online;
  if(data[5]==0)return State.Offline;
  return State.Unknown;
 }
 static byte[] ReadExact(Stream s,int count) {
  var b=new byte[count];int offset=0;
  while(offset<count){int n=s.Read(b,offset,count-offset);if(n<=0)throw new EndOfStreamException();offset+=n;}
  return b;
 }
 internal static State Query(string id) {
  try{
   byte[] request=Request(id);
   using(var client=new TcpClient()){
    var ar=client.BeginConnect(Host,Port,null,null);
    using(var wait=ar.AsyncWaitHandle){if(!wait.WaitOne(2500))return State.Unknown;client.EndConnect(ar);}
    client.ReceiveTimeout=2500;client.SendTimeout=2500;
    using(var s=client.GetStream()){
     s.ReadTimeout=2500;s.WriteTimeout=2500;s.Write(request,0,request.Length);
     int first=s.ReadByte();if(first<0)return State.Unknown;
     int n=(first&3)+1;uint header=(uint)first;
     var rest=ReadExact(s,n-1);for(int i=0;i<rest.Length;i++)header|=(uint)rest[i]<<(8*(i+1));
     uint size=header>>2;if(size==0||size>4096)return State.Unknown;
     return Parse(ReadExact(s,(int)size));
    }
   }
  }catch{return State.Unknown;}
 }
}
