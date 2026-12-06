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
internal sealed class Support : Form {
 Label status; Button start,stop; CancellationTokenSource cancel=new CancellationTokenSource();string request="",secret="",invite="",exe="";
 bool busy=false,remoteFinished=false,formClosed=false; string lastState=""; System.Windows.Forms.Timer timer; RustDeskHiddenLease rustDeskHidden;
 internal Support(){
  Text="SoNG PC 원격지원";Size=new Size(510,360);StartPosition=FormStartPosition.CenterScreen;Font=new Font("맑은 고딕",10);MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;
  var match=Regex.Match(Path.GetFileName(Application.ExecutablePath),@"^SoNGPC-([a-f0-9]{32})(?: \(\d+\))?\.exe$",RegexOptions.IgnoreCase);if(match.Success)invite=match.Groups[1].Value.ToLowerInvariant();
  var h=new Label{Text="원격지원",Font=new Font(Font.FontFamily,23,FontStyle.Bold),TextAlign=ContentAlignment.MiddleCenter,Top=20,Left=20,Width=450,Height=55};Controls.Add(h);
  var note=new Label{Text="지원 담당자에게 RustDesk ID만 자동 전달합니다.\r\n실제 화면 공유는 RustDesk에서 승인하고 종료하세요.\r\n필요 시 RustDesk 수신 상태를 지원 중에만 임시 활성화하고 종료 시 원래 설정으로 복원합니다.",Top=80,Left=25,Width=450,Height=80,TextAlign=ContentAlignment.MiddleCenter};Controls.Add(note);
  start=new Button{Text="1   원격지원 시작",Top=165,Left=90,Width=320,Height=58,Font=new Font(Font.FontFamily,15,FontStyle.Bold)};start.Click+=Begin;Controls.Add(start);start.Visible=true;
  stop=new Button{Text="지원 요청 취소 / 종료",Top=265,Left=155,Width=190,Height=32};stop.Click+=(s,e)=>Close();Controls.Add(stop);
  status=new Label{Text="대기 중",Top=229,Left=20,Width=450,Height=32,TextAlign=ContentAlignment.MiddleCenter};Controls.Add(status);
  FormClosed+=(s,e)=>{formClosed=true;CleanupHidden();LifecycleTrace.Record("client",request,"form_closed "+lastState);};
  FormClosing+=(s,e)=>{
   if(busy){e.Cancel=true;cancel.Cancel();status.Text="취소 처리 중...";return;}
   if(!remoteFinished && (lastState=="claimed"||lastState=="connected")){
    if(MessageBox.Show("실제 화면 공유가 진행 중이라면 RustDesk 연결 창에서 먼저 연결을 끊어 주세요.\r\n원격지원 요청 창을 닫으시겠습니까?","지원 종료",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes){e.Cancel=true;return;}
   }
   timer.Stop();
   CleanupHidden();
   if(request!=""&&!remoteFinished){try{Api.Call("api/cancel",Api.D("request",request,"secret",secret));}catch{}}
  };
  timer=new System.Windows.Forms.Timer{Interval=2500};
  timer.Tick+=async(s,e)=>{
   timer.Stop();
   try{
    if(request!=""){
     var r=await Task.Run(()=>Api.Call("api/status",Api.D("request",request,"secret",secret)));
     if(IsDisposed||Disposing)return;
     var nextState=Api.S(r,"state");
     if(nextState!=lastState)LifecycleTrace.Record("client",request,"state "+nextState);
     lastState=nextState;
     if(lastState=="claimed")status.Text="담당자 연결 요청 대기 · RustDesk에서 승인하세요.";
     else if(lastState=="connected")status.Text="원격지원 진행 중 · RustDesk에서 종료할 수 있습니다.";
     else if(lastState=="pending")status.Text="관리자 연결 대기 중";
     else if(lastState=="finished"||lastState=="cancelled"){remoteFinished=true;status.Text="원격지원 종료";CleanupHidden();Close();return;}
     else if(lastState=="failed"){status.Text="연결 실패 · 종료 후 다시 요청하세요.";return;}
     else status.Text="지원 요청 상태 확인 필요";
    }
   }catch(Exception ex){LifecycleTrace.Record("client",request,"poll_error "+LifecycleTrace.ErrorCode(ex));if(!IsDisposed&&!Disposing)status.Text="서버 상태 확인 중 · 연결 종료 여부 미확인";}
   finally{if(!IsDisposed&&!Disposing&&!remoteFinished&&lastState!="failed")timer.Start();}
  };
  Shown+=(s,e)=>Begin(null,EventArgs.Empty);
 }
 async void Begin(object sender,EventArgs e){
  if(busy||request!="")return;
  if(MessageBox.Show("원격지원을 요청하시겠습니까?\r\n지원 담당자에게 RustDesk ID와 연결 요청을 보냅니다.\r\n필요 시 RustDesk 수신 설정을 지원 중에만 임시 변경하고 종료 시 복원합니다.\r\n실제 화면 공유는 별도 연결 승인을 해야 시작됩니다.","SoNG PC 원격지원",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK){Close();return;}
  string installed=Api.Installed();string existing=Api.RunningRustDesk();
    busy=true;start.Enabled=false;status.Text="공식 RustDesk 준비 중...";
  try{
   exe=await Task.Run(()=>{
    if(existing!=null)return existing;
    if(installed!=null)return installed;
    string dir=Path.Combine(Path.GetTempPath(),"SoNGPC-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
    string p=Path.Combine(dir,Api.ConfiguredAppName);
    var dl=(HttpWebRequest)WebRequest.Create(Api.Base+"download.exe");dl.Timeout=30000;dl.ReadWriteTimeout=30000;dl.AllowAutoRedirect=false;
    using(var response=dl.GetResponse())using(var input=response.GetResponseStream())using(var output=File.Create(p)){
     byte[] buf=new byte[65536];int n;long total=0;
     while((n=input.Read(buf,0,buf.Length))>0){cancel.Token.ThrowIfCancellationRequested();total+=n;if(total>26233712)throw new InvalidOperationException("파일 크기 초과");output.Write(buf,0,n);}
     if(total!=26233712)throw new InvalidOperationException("파일 크기 불일치");
    }
    if(Api.Hash(p)!="523ba0efbf62a21739961b62c7daaffb44d3da86139c546b364fd4e1333ed249"){File.Delete(p);throw new InvalidOperationException("공식 파일 해시 불일치");}
    cancel.Token.ThrowIfCancellationRequested();return p;
   });
   cancel.Token.ThrowIfCancellationRequested();
   // Reuse an already-online receiver. If none is online, start the ordinary RustDesk
   // process hidden so its normal portable/server initialization runs without showing its main UI.
   status.Text="원격지원 수신 준비 중...";
   string id=await Task.Run(()=>Api.Id(exe));
   bool online=id!=""&&await Task.Run(()=>OnlineCheck.Query(id))==OnlineCheck.State.Online;
   if(!online){
    rustDeskHidden=new RustDeskHiddenLease(exe,Api.ConfiguredAppName);
    await Task.Run(()=>rustDeskHidden.Start());
    LifecycleTrace.Record("client",request,"rustdesk_hidden_started");
    for(int attempt=0;attempt<24;attempt++){
     cancel.Token.ThrowIfCancellationRequested();
     id=await Task.Run(()=>Api.Id(exe));
     if(id!=""&&await Task.Run(()=>OnlineCheck.Query(id))==OnlineCheck.State.Online){online=true;break;}
     await Task.Delay(500,cancel.Token);
    }
   }else LifecycleTrace.Record("client",request,"rustdesk_receiver_reused");
   if(!online)throw new InvalidOperationException("원격지원 수신 준비에 실패했습니다. 잠시 후 다시 실행해 주세요.");
   cancel.Token.ThrowIfCancellationRequested();
   var res=await Task.Run(()=>Api.Call("api/request",Api.D("id",id,"invite",invite)));
   request=Api.S(res,"request");secret=Api.S(res,"secret");LifecycleTrace.Record("client",request,"request_created");
   if(request==""||secret=="")throw new InvalidOperationException("지원 서버 응답 오류");
   if(cancel.IsCancellationRequested){await Task.Run(()=>Api.Call("api/cancel",Api.D("request",request,"secret",secret)));status.Text="요청 취소됨";return;}
   lastState="pending";start.Visible=false;status.Text="지원 요청 완료 · 담당자 연결 대기";timer.Start();
  }catch(OperationCanceledException){CleanupHidden();status.Text="취소됨";}catch(Exception ex){CleanupHidden();LifecycleTrace.Record("client",request,"request_error "+LifecycleTrace.ErrorCode(ex));status.Text="요청 실패 · 기존 지원 방법을 이용하세요.";MessageBox.Show(ex.Message,"SoNG PC",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  finally{busy=false;if(request==""&&!cancel.IsCancellationRequested)start.Enabled=true;if(cancel.IsCancellationRequested)Close();}
 }
  void CleanupHidden(){
   if(rustDeskHidden==null)return;
   try{var r=rustDeskHidden.StopAndRestore(3500);LifecycleTrace.Record("client",request,"rustdesk_hidden_"+r);}
   catch(Exception ex){LifecycleTrace.Record("client",request,"hidden_cleanup_"+LifecycleTrace.ErrorCode(ex));}
   finally{rustDeskHidden=null;}
  }
  internal bool ReportClosed(){
   if(!formClosed||!remoteFinished||request==""||(lastState!="finished"&&lastState!="cancelled"))return false;
   try{
    var r=Api.Call("api/closed",Api.D("request",request,"secret",secret));
    bool ok=Api.S(r,"closed").Equals("True",StringComparison.OrdinalIgnoreCase);
    LifecycleTrace.Record("client",request,ok?"closed_receipt_ok":"closed_receipt_missing");return ok;
   }catch(Exception ex){LifecycleTrace.Record("client",request,"closed_receipt_error "+LifecycleTrace.ErrorCode(ex));return false;}
  }
  [STAThread]static void Main(){Api.Setup();using(var form=new Support()){Application.Run(form);form.ReportClosed();}}
}
