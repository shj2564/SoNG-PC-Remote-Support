import os, sys, json, threading, urllib.request, urllib.error, importlib.util
from pathlib import Path
os.environ["SONGPC_PROXY_KEY"]="test-proxy"
os.environ["SONGPC_ADMIN_KEY"]="test-admin"
p=Path(__file__).resolve().parent/"server"/"server.py"
spec=importlib.util.spec_from_file_location("songpc_test",p)
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
srv=m.Server(("127.0.0.1",0),m.Handler)
threading.Thread(target=srv.serve_forever,daemon=True).start()
base="http://127.0.0.1:%d"%srv.server_port
def call(path,data=None,admin=False,proxy=True):
    h={}
    if proxy:h["X-SongPC-Proxy"]="test-proxy"
    if admin:h["Authorization"]="Bearer test-admin"
    if data is not None:h["Content-Type"]="application/json"
    r=urllib.request.Request(base+path,data=None if data is None else json.dumps(data).encode(),headers=h)
    try:
        with urllib.request.urlopen(r,timeout=3) as f:return f.status,json.load(f)
    except urllib.error.HTTPError as e:return e.code,json.load(e)
n=0
def check(name,actual,expected):
    global n
    assert actual==expected,(name,actual,expected)
    n+=1;print("PASS",name)
try:
    check("proxy required",call("/api/admin/list",admin=True,proxy=False)[0],403)
    check("admin required",call("/api/admin/list")[0],401)
    code,r=call("/api/request",{"id":"123456789"})
    check("request",code,201); q={"request":r["request"],"secret":r["secret"]}
    def event(e,admin=True):return call("/api/admin/session",{"request":q["request"],"event":e},admin=admin)
    check("pending",call("/api/status",q)[1]["state"],"pending")
    check("premature finish",event("finished")[0],409)
    check("claim",call("/api/admin/claim",{"request":q["request"]},True)[1]["state"],"claimed")
    check("claim not connected",call("/api/status",q)[1]["state"],"claimed")
    check("finish auth",event("finished",False)[0],401)
    check("connected",event("connected")[1]["state"],"connected")
    check("reject failed after connected",event("failed")[0],409)
    check("finished",event("finished")[1]["state"],"finished")
    check("finished visible",call("/api/status",q)[1]["state"],"finished")
    check("idempotent finish",event("finished")[1]["state"],"finished")
    check("no reopen",event("connected")[0],409)
    code,r=call("/api/request",{"id":"987654321"})
    check("second request",code,201)
    q={"request":r["request"],"secret":r["secret"]}
    call("/api/admin/claim",{"request":q["request"]},True)
    check("failure distinct",event("failed")[1]["state"],"failed")
    code,r=call("/api/request",{"id":"123456780"})
    check("third request",code,201)
    q={"request":r["request"],"secret":r["secret"]}
    call("/api/admin/claim",{"request":q["request"]},True)
    check("user cancel claimed",call("/api/cancel",q)[1]["state"],"cancelled")
    check("admin sees cancel",event("status")[1]["state"],"cancelled")
    print("BROKER_TESTS="+str(n))
finally:srv.shutdown();srv.server_close()
