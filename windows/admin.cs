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
internal sealed class Admin : Form{
 readonly string token;string activeRequest="",activeId="",sentState="",lastObserved="",lastBrokerState="",receiptRequest="";DateTimeOffset receiptDeadline;DateTimeOffset launchedAt; Button finish;string invite="";DateTime expires;bool working=false;ListBox list;Label status,receiptLabel;Button arm,revoke,connect;System.Windows.Forms.Timer timer;List<Dictionary<string,object>> rows=new List<Dictionary<string,object>>();
 internal Admin(string t){token=t;Text="SoNG PC 관리자 · 지원 요청";Size=new Size(600,530);StartPosition=FormStartPosition.CenterScreen;Font=new Font("맑은 고딕",10);
  Controls.Add(new Label{Text="원격지원 요청",Font=new Font(Font.FontFamily,20,FontStyle.Bold),Left=20,Top=15,Width=540,Height=45});
  list=new ListBox{Left=20,Top=70,Width=540,Height=175};Controls.Add(list);
  connect=new Button{Text="선택 요청 연결",Left=20,Top=260,Width=170,Height=40};Controls.Add(connect);connect.Click+=async(s,e)=>{int i=list.SelectedIndex;if(i<0||i>=rows.Count||working||activeRequest!="")return;var row=rows[i];if(MessageBox.Show("ID "+Api.S(row,"id")+" 지원 요청을 연결하시겠습니까?","연결",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;await Run(async()=>{var r=await Task.Run(()=>Api.Call("api/admin/claim",Api.D("request",Api.S(row,"request")),token));Launch(r);});};
  arm=new Button{Text="지원 초대 링크 만들기",Left=200,Top=260,Width=190,Height=40};Controls.Add(arm);arm.Click+=async(s,e)=>{if(working||invite!="")return;await Run(async()=>{var r=await Task.Run(()=>Api.Call("api/admin/invite",Api.D(),token));invite=Api.S(r,"invite");expires=DateTime.UtcNow.AddMinutes(5);Clipboard.SetText(Api.Base+"?invite="+invite);status.Text="초대 링크 복사 완료 · 5분/1회 · 목록에서 연결 선택";arm.Enabled=false;revoke.Enabled=true;});};
  revoke=new Button{Text="자동 대기 취소",Left=400,Top=260,Width=160,Height=40,Enabled=false};Controls.Add(revoke);revoke.Click+=async(s,e)=>{if(working||invite=="")return;await Run(async()=>{await Task.Run(()=>Api.Call("api/admin/revoke",Api.D("invite",invite),token));Clear();status.Text="자동 대기 취소됨";});};
  status=new Label{Text="연결 준비 중",Left=20,Top=320,Width=540,Height=55};Controls.Add(status);
  finish=new Button{Text="지원 종료 처리",Left=20,Top=380,Width=170,Height=36,Enabled=false};Controls.Add(finish);finish.Click+=async(s,e)=>{if(activeRequest==""||working)return;if(MessageBox.Show("RustDesk에서 실제 연결을 종료하셨습니까?\r\n확인하면 이용자 원격지원 요청 창도 닫힙니다.","지원 종료",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)await Run(async()=>{await SendState("finished");});};
  receiptLabel=new Label{Text="이용자 창 종료 확인: 대기",Left=20,Top=424,Width=540,Height=36};Controls.Add(receiptLabel);
  timer=new System.Windows.Forms.Timer{Interval=1800};timer.Tick+=async(s,e)=>{if(working)return;await Run(async()=>{
    await CheckSession();
    await CheckReceipt();
    if(invite!=""&&activeRequest==""){if(DateTime.UtcNow>=expires){Clear();status.Text="자동 대기 만료";}else{status.Text="초대 요청 대기 중 · 목록에서 요청을 선택하세요.";}}
    var r=await Task.Run(()=>Api.Call("api/admin/list",null,token));var a=(System.Collections.IEnumerable)r["requests"];rows=a.Cast<Dictionary<string,object>>().ToList();string sel=list.SelectedIndex>=0&&list.SelectedIndex<list.Items.Count?Convert.ToString(list.SelectedItem):"";list.Items.Clear();foreach(var x in rows)list.Items.Add(Api.S(x,"id")+(Convert.ToBoolean(x["invited"])?"  · 초대":"  · 일반 지원"));if(list.Items.Contains(sel))list.SelectedItem=sel;
  });};timer.Start();
  FormClosing+=(s,e)=>{if(working){e.Cancel=true;return;}if(activeRequest!=""){e.Cancel=true;status.Text="먼저 실제 원격 연결을 종료한 후 지원 종료 처리를 선택하세요.";return;}if(invite!=""){try{Api.Call("api/admin/revoke",Api.D("invite",invite),token);}catch{}}};
 }
 void Clear(){invite="";arm.Enabled=true;revoke.Enabled=false;}
 async Task Run(Func<Task> f){if(working)return;working=true;try{await f();}catch(Exception ex){LifecycleTrace.Record("admin",activeRequest,"error "+LifecycleTrace.ErrorCode(ex));status.Text="오류: "+ex.Message;}finally{working=false;}}
 void Launch(Dictionary<string,object> r){
  if(Api.S(r,"state")!="claimed")return;
  activeRequest=Api.S(r,"request");activeId=Api.S(r,"id");sentState="";
  if(activeRequest=="")throw new InvalidOperationException("종료 연동 서버 버전 확인 필요");
  launchedAt=DateTimeOffset.Now;lastObserved="";lastBrokerState="";if(receiptRequest!="")LifecycleTrace.Record("admin",receiptRequest,"receipt_superseded");receiptRequest="";receiptLabel.Text="이용자 창 종료 확인: 대기";LifecycleTrace.Record("admin",activeRequest,"launch");connect.Enabled=false;finish.Enabled=true;
  try{Api.Connect(activeId);status.Text="연결 요청 실행 · 실제 승인/연결 확인 대기";}
  catch{status.Text="연결 실행 실패 · 지원 종료 처리 필요";throw;}
 }
 async Task CheckSession(){
  if(activeRequest=="")return;
  try {
   var response=await Task.Run(()=>Api.Call("api/admin/session",Api.D("request",activeRequest,"event","status"),token));
   var current=Api.S(response,"state");
   if(current!=lastBrokerState){LifecycleTrace.Record("admin",activeRequest,"broker "+current);lastBrokerState=current;}
   if(current=="cancelled"||current=="finished"||current=="failed"){ClearActive();status.Text="지원 요청 종료 · 실제 연결은 RustDesk에서 확인하세요.";return;}
  }catch(WebException ex){
   var response=ex.Response as HttpWebResponse;
   if(response!=null&&response.StatusCode==HttpStatusCode.NotFound){response.Close();ClearActive();status.Text="지원 요청 만료 · 실제 연결은 RustDesk에서 확인하세요.";return;}
   throw;
  }
  string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"RustDesk","log","flutter_ffi");
  var observed=await Task.Run(()=>SessionWatch.Observe(root,activeId,launchedAt));
  if(observed!=lastObserved){LifecycleTrace.Record("admin",activeRequest,"observed "+(observed==""?"unknown":observed));lastObserved=observed;}
  if(observed=="finished"){if(sentState!="connected")await SendState("connected");await SendState("finished");}
  else if(observed=="connected"&&sentState!="connected")await SendState("connected");
  else if(observed=="failed")await SendState("failed");
 }
 async Task SendState(string state){
  string req=activeRequest;if(req=="")return;
  var r=await Task.Run(()=>Api.Call("api/admin/session",Api.D("request",req,"event",state),token));
  if(Api.S(r,"state")!=state)throw new InvalidOperationException("지원 상태 응답 불일치");
  sentState=state;LifecycleTrace.Record("admin",req,"sent "+state);
  if(state=="connected"){status.Text="실제 원격 연결 확인";return;}
  if(state=="finished"){receiptRequest=req;receiptDeadline=DateTimeOffset.Now.AddSeconds(60);receiptLabel.Text="이용자 창 종료 확인: 응답 대기";}
  ClearActive();
  status.Text=state=="finished"?"종료 전달 완료 · 이용자 창 닫힘 확인 중":"연결 실패 · 이용자 재요청 필요";
 }
 async Task CheckReceipt(){
  if(receiptRequest==""||activeRequest!="")return;
  string req=receiptRequest;
  if(DateTimeOffset.Now>=receiptDeadline){LifecycleTrace.Record("admin",req,"closed_receipt_timeout");receiptRequest="";receiptLabel.Text="이용자 창 종료 확인: 미확인";return;}
  var r=await Task.Run(()=>Api.Call("api/admin/session",Api.D("request",req,"event","status"),token));
  if(Api.S(r,"closed").Equals("True",StringComparison.OrdinalIgnoreCase)){LifecycleTrace.Record("admin",req,"client_closed_confirmed");receiptRequest="";receiptLabel.Text="이용자 창 종료 확인: 완료";}
 }
 void ClearActive(){activeRequest="";activeId="";sentState="";finish.Enabled=false;connect.Enabled=true;}
 [STAThread]static void Main(){Api.Setup();try{string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"admin.token");string t=File.ReadAllText(p).Trim();if(!Regex.IsMatch(t,@"^[a-f0-9]{64}$"))throw new InvalidOperationException("관리자 토큰 오류");Application.Run(new Admin(t));}catch(Exception ex){MessageBox.Show(ex.Message,"SoNG PC 관리자",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
}
