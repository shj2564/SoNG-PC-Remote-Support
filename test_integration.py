import os,shutil,subprocess,tempfile,threading,importlib.util,pathlib
root=pathlib.Path(__file__).resolve().parent
os.environ["SONGPC_PROXY_KEY"]="integration-test-proxy"
os.environ["SONGPC_ADMIN_KEY"]="integration-test-admin"
spec=importlib.util.spec_from_file_location("isolated_broker",root/"server/server.py")
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
srv=m.Server(("127.0.0.1",0),m.Handler)
threading.Thread(target=srv.serve_forever,daemon=True).start()
try:
 with tempfile.TemporaryDirectory(prefix="songpc-receipt-test-") as td:
  p=pathlib.Path(td)
  # Do not use production requests or open RustDesk. Real WinForms close on an isolated test request.
  for n in ("common.cs","admin.cs","client.cs","SessionWatch.cs","OnlineCheck.cs","LifecycleTrace.cs","RustDeskHiddenLease.cs"):
   s=(root/"windows"/n).read_text(encoding="utf-8-sig")
   if n=="common.cs":
    s=s.replace('internal const string Base="https://song119.kro.kr/";','internal const string Base="http://127.0.0.1:%d/";'%srv.server_port)
    s=s.replace('r.Method=data==null?','r.Headers["X-SongPC-Proxy"]="integration-test-proxy";r.Method=data==null?')
   if n=="client.cs":
    s=s.replace('Shown+=(s,e)=>Begin(null,EventArgs.Empty);','// Fixture only: no actual RustDesk launch.')
   if n=="admin.cs":
    s=s.replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"RustDesk","log","flutter_ffi")','Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture")')
   if n=="LifecycleTrace.cs":
    s=s.replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SoNGPC","diagnostics")','Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture-trace")')
   (p/n).write_text(s,encoding="utf-8-sig")
  (p/"fixture").mkdir()
  (p/"fixture"/"RustDesk_rCURRENT.log").write_text(
   "[2026-12-06 11:22:57.061742 +09:00] INFO Session 123456789/r start, use texture render: true\n"
   "[2026-12-06 11:22:58.155605 +09:00] INFO 1.057903s used to establish Relay connection with TCP punch\n"
   "[2026-12-06 11:23:00.546179 +09:00] INFO new video handler for display #0, format: VP8\n"
   "[2026-12-06 11:23:32.732095 +09:00] DEBUG Exit io_loop of id=123456789\n",encoding="utf-8")
  shutil.copy2(root/"windows"/"LifecycleIntegrationTests.cs",p/"Integration.cs")
  csc=pathlib.Path(os.environ["WINDIR"])/"Microsoft.NET/Framework64/v4.0.30319/csc.exe"
  exe=p/"Integration.exe"
  subprocess.run([str(csc),"/nologo","/target:exe","/main:Integration","/reference:System.Windows.Forms.dll","/reference:System.Drawing.dll","/reference:System.Web.Extensions.dll","/out:"+str(exe)]+[str(f) for f in p.glob("*.cs")],check=True)
  subprocess.run([str(exe)],check=True,timeout=35)
  traces="\n".join(f.read_text(encoding="utf-8-sig") for f in (p/"fixture-trace").glob("*.log"))
  assert "form_closed finished" in traces and "closed_receipt_ok" in traces and "sent finished" in traces
  assert "integration-test-admin" not in traces and "123456789" not in traces
  print("PASS sanitized trace stages",flush=True)
finally:
 srv.shutdown();srv.server_close()
