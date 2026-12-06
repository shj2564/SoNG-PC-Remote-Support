param([string]$Root=$PSScriptRoot)
$ErrorActionPreference='Stop'
$tmp=Join-Path $env:TEMP ('songpc-hidden-test-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmp|Out-Null
try {
 $fake=@'
using System;
using System.Windows.Forms;
using System.Drawing;
internal static class FakeRustDeskGui{
 [STAThread]static void Main(){
  Application.EnableVisualStyles();
  var f=new Form{Text="RustDesk Test Main",Width=430,Height=210,StartPosition=FormStartPosition.CenterScreen};
  f.Controls.Add(new Label{Text="fake rustdesk main window",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});
  Application.Run(f);
 }
}
'@
 $test=@'
using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
internal static class Test{
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 static int n;
 static void Check(bool v,string m){if(!v)throw new Exception(m);Console.WriteLine("PASS "+m);n++;}
 static string PathOf(Process p){try{return Path.GetFullPath(p.MainModule.FileName);}catch{return "";}}
 static void Main(string[] a){
  string exe=Path.GetFullPath(a[0]),dir=a[1];Directory.CreateDirectory(dir);
  string cfg=Path.Combine(dir,"RustDesk2.toml");
  File.WriteAllText(cfg,"[options]\r\nstop-service = 'Y'\r\nfoo = 'one'\r\n",new UTF8Encoding(false));
  var pre=Process.Start(exe);Thread.Sleep(900);pre.Refresh();
  Check(pre.MainWindowHandle!=IntPtr.Zero&&IsWindowVisible(pre.MainWindowHandle),"preexisting main window visible");
  var lease=new RustDeskHiddenLease(exe,"rustdesk-host=test,relay=test,.exe",cfg);
  lease.Start();
  Check(lease.ChangedStopServiceForTest,"stop-service temporarily enabled");
  Check(File.ReadAllText(cfg).Contains("stop-service = ''"),"temporary config written");
  pre.Refresh();Check(!pre.HasExited&&IsWindowVisible(pre.MainWindowHandle),"preexisting window preserved");
  int visibleNew=0;
  foreach(var p in Process.GetProcessesByName("rustdesk")){
   try{p.Refresh();if(p.Id!=pre.Id&&PathOf(p).Equals(exe,StringComparison.OrdinalIgnoreCase)&&p.MainWindowHandle!=IntPtr.Zero&&IsWindowVisible(p.MainWindowHandle))visibleNew++;}catch{}finally{p.Dispose();}
  }
  Check(visibleNew==0,"new matching RustDesk main UI not visible");
  string during=File.ReadAllText(cfg);File.WriteAllText(cfg,during.Replace("foo = 'one'","foo = 'two'"),new UTF8Encoding(false));
  string r=lease.StopAndRestore(2500);Console.WriteLine("CLEANUP "+r);
  string after=File.ReadAllText(cfg);
  Check(after.Contains("stop-service = 'Y'"),"original stop-service restored");
  Check(after.Contains("foo = 'two'"),"unrelated config change preserved");
  Check(!pre.HasExited,"preexisting process preserved");
  pre.CloseMainWindow();pre.WaitForExit(3000);if(!pre.HasExited)pre.Kill();pre.Dispose();
  Console.WriteLine("HIDDEN_LEASE_TESTS="+n);
 }
}
'@
 [IO.File]::WriteAllText((Join-Path $tmp 'FakeRustDeskGui.cs'),$fake,(New-Object Text.UTF8Encoding($false)))
 [IO.File]::WriteAllText((Join-Path $tmp 'Test.cs'),$test,(New-Object Text.UTF8Encoding($false)))
 $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 & $csc /nologo /target:winexe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$tmp\rustdesk.exe" (Join-Path $tmp 'FakeRustDeskGui.cs')
 if($LASTEXITCODE -ne 0){throw 'fake RustDesk build failed'}
 & $csc /nologo /target:exe "/out:$tmp\Test.exe" (Join-Path $tmp 'Test.cs') (Join-Path $Root 'windows\RustDeskHiddenLease.cs')
 if($LASTEXITCODE -ne 0){throw 'hidden lease test build failed'}
 & (Join-Path $tmp 'Test.exe') (Join-Path $tmp 'rustdesk.exe') (Join-Path $tmp 'cfg')
 if($LASTEXITCODE -ne 0){throw 'hidden lease test failed'}
} finally {
 Get-Process rustdesk -ErrorAction SilentlyContinue | ForEach-Object {
  try{if($_.MainModule.FileName -like "$tmp*"){Stop-Process -Id $_.Id -Force}}catch{}
 }
 Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
