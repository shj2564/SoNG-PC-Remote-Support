#!/usr/bin/env python3
import os, time, json, re, secrets, hmac, threading, urllib.parse, pathlib, hashlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
TTL=300
CLAIM_TTL=600
SESSION_TTL=4*3600
TERMINAL_TTL=600
MAX_PENDING=32
TOK=re.compile(r'^[a-f0-9]{32,64}$')
ID=re.compile(r'^[0-9]{6,16}$')
lock=threading.Lock()
requests={}
invites={}
rates={}
proxy_key=os.environ['SONGPC_PROXY_KEY']
admin_key=os.environ['SONGPC_ADMIN_KEY']
launcher=pathlib.Path(os.environ.get('SONGPC_LAUNCHER','/opt/song/remote-support-v020/SoNGPC.exe'))
def equal(a,b):
    return isinstance(a,str) and hmac.compare_digest(a.encode('utf-8'),b.encode('utf-8'))
def audit(k,event):
    # Do not record IDs, IPs, invite keys, user secrets or administrator tokens.
    tag=hashlib.sha256(k.encode('ascii')).hexdigest()[:12]
    print('SONGPC '+tag+' '+event,flush=True)
def prune(now):
    for d in (requests,invites):
        for k,v in list(d.items()):
            if now>v['expires']: del d[k]
    for k,v in list(rates.items()):
        if now-v[0]>60: del rates[k]
def allowed(ip,now):
    if ip not in rates and len(rates)>=1024: return False
    start,n=rates.get(ip,(now,0))
    if now-start>=60: start,n=now,0
    if n>=5: return False
    rates[ip]=(start,n+1)
    return True
class Handler(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.0'
    def setup(self):
        super().setup()
        self.connection.settimeout(8)
    def log_message(self,*args): pass
    def send_json(self,status,data):
        b=json.dumps(data,separators=(',',':')).encode()
        self.send_response(status)
        self.send_header('Content-Type','application/json')
        self.send_header('Cache-Control','no-store')
        self.send_header('Content-Length',str(len(b)))
        self.end_headers()
        self.wfile.write(b)
    def do_GET(self): self.dispatch('GET')
    def do_POST(self): self.dispatch('POST')
    def dispatch(self,method):
        if not equal(self.headers.get('X-SongPC-Proxy'),proxy_key):
            return self.send_json(403,{'error':'forbidden'})
        parsed=urllib.parse.urlsplit(self.path)
        path=parsed.path
        if path.startswith('/api/admin/') and not equal(self.headers.get('Authorization'),'Bearer '+admin_key):
            return self.send_json(401,{'error':'unauthorized'})
        if path=='/api/launcher' and method=='GET':
            q=urllib.parse.parse_qs(parsed.query)
            invite=q.get('invite',[''])[0]
            with lock:
                prune(time.monotonic())
                if invite and (not TOK.fullmatch(invite) or invite not in invites or invites[invite]['used']):
                    return self.send_json(404,{'error':'invitation invalid or expired'})
            name='SoNGPC'+('-'+invite if invite else '')+'.exe'
            try: data=launcher.read_bytes()
            except OSError: return self.send_json(503,{'error':'launcher unavailable'})
            self.send_response(200)
            self.send_header('Content-Type','application/vnd.microsoft.portable-executable')
            self.send_header('Content-Disposition','attachment; filename="'+name+'"')
            self.send_header('Cache-Control','no-store')
            self.send_header('Content-Length',str(len(data)))
            self.end_headers()
            self.wfile.write(data)
            return
        body={}
        if method=='POST':
            try:
                n=int(self.headers.get('Content-Length','0'))
                if not 1<=n<=4096: return self.send_json(400,{'error':'invalid body'})
                if self.headers.get('Content-Type','').split(';')[0]!='application/json': return self.send_json(415,{'error':'json required'})
                body=json.loads(self.rfile.read(n))
                if not isinstance(body,dict): raise ValueError()
            except (ValueError,UnicodeError,TimeoutError): return self.send_json(400,{'error':'invalid JSON'})
        now=time.monotonic()
        with lock:
            prune(now)
            if path=='/api/request' and method=='POST':
                rid=body.get('id',''); invite=body.get('invite','')
                if not isinstance(rid,str) or not ID.fullmatch(rid) or not isinstance(invite,str): return self.send_json(400,{'error':'invalid ID'})
                if not allowed(self.headers.get('X-SongPC-IP','unknown')[:64],now): return self.send_json(429,{'error':'rate limited'})
                if len(requests)>=128 or sum(v['state']=='pending' for v in requests.values())>=MAX_PENDING: return self.send_json(503,{'error':'queue full'})
                if invite:
                    iv=invites.get(invite)
                    if not TOK.fullmatch(invite) or not iv or iv['used']: return self.send_json(409,{'error':'invitation invalid or used'})
                if any(v['id']==rid and v['state'] in ('pending','claimed','connected') for v in requests.values()): return self.send_json(409,{'error':'already pending'})
                k=secrets.token_hex(16); sec=secrets.token_hex(32)
                requests[k]={'id':rid,'secret':sec,'expires':now+TTL,'created':int(time.time()),'state':'pending','invite':invite,'closed':False}
                audit(k,'pending')
                if invite: invites[invite]['used']=True;invites[invite]['request']=k
                return self.send_json(201,{'request':k,'secret':sec,'ttl':TTL})
            if path in ('/api/status','/api/cancel','/api/closed') and method=='POST':
                k=body.get('request',''); s=body.get('secret','')
                v=requests.get(k) if isinstance(k,str) else None
                if not v or not equal(s,v['secret']): return self.send_json(404,{'error':'request not found'})
                if path=='/api/cancel' and v['state'] in ('pending','claimed','connected'):
                    v['state']='cancelled'; v['expires']=now+TERMINAL_TTL; audit(k,'cancelled')
                if path=='/api/closed':
                    if v['state'] not in ('finished','cancelled'): return self.send_json(409,{'error':'request not terminal'})
                    if not v.get('closed',False): audit(k,'client_closed')
                    v['closed']=True
                return self.send_json(200,{'state':v['state'],'closed':v.get('closed',False)})
            if path=='/api/admin/list' and method=='GET':
                return self.send_json(200,{'requests':[{'request':k,'id':v['id'],'created':v['created'],'invited':bool(v['invite'])} for k,v in requests.items() if v['state']=='pending']})
            if path=='/api/admin/invite' and method=='POST':
                if len(invites)>=8: return self.send_json(429,{'error':'too many invitations'})
                t=secrets.token_hex(16);invites[t]={'expires':now+TTL,'used':False,'request':None}
                return self.send_json(201,{'invite':t,'ttl':TTL})
            if path=='/api/admin/revoke' and method=='POST':
                t=body.get('invite','')
                iv=invites.pop(t,None) if isinstance(t,str) else None
                if iv and iv['request'] in requests and requests[iv['request']]['state']=='pending':requests[iv['request']]['state']='cancelled'
                return self.send_json(200,{'state':'revoked'})
            if path=='/api/admin/claim' and method=='POST':
                t=body.get('invite','')
                if t:
                    iv=invites.get(t) if isinstance(t,str) else None
                    if not iv: return self.send_json(404,{'error':'invitation expired'})
                    if not iv['request']: return self.send_json(200,{'state':'waiting'})
                    k=iv['request']
                else:k=body.get('request','')
                v=requests.get(k) if isinstance(k,str) else None
                if not v or v['state']!='pending': return self.send_json(409,{'error':'request not pending'})
                v['state']='claimed'; v['expires']=now+CLAIM_TTL; audit(k,'claimed')
                return self.send_json(200,{'state':'claimed','id':v['id'],'request':k})
            if path=='/api/admin/session' and method=='POST':
                k=body.get('request',''); event=body.get('event','')
                v=requests.get(k) if isinstance(k,str) else None
                if not v: return self.send_json(404,{'error':'request not found'})
                if event=='status': return self.send_json(200,{'state':v['state'],'closed':v.get('closed',False)})
                if event not in ('connected','finished','failed'): return self.send_json(400,{'error':'invalid event'})
                if v['state']==event: return self.send_json(200,{'state':event})
                if v['state'] not in ('claimed','connected'): return self.send_json(409,{'error':'request not active'})
                if event=='failed' and v['state']=='connected': return self.send_json(409,{'error':'connected session cannot fail before connect'})
                v['state']=event; v['expires']=now+(SESSION_TTL if event=='connected' else TERMINAL_TTL); audit(k,event)
                return self.send_json(200,{'state':event})
        self.send_json(404,{'error':'not found'})
class Server(ThreadingHTTPServer):
    daemon_threads=True
    request_queue_size=32
    slots=threading.BoundedSemaphore(24)
    def process_request(self,request,client_address):
        if not self.slots.acquire(False):
            self.shutdown_request(request)
            return
        try: super().process_request(request,client_address)
        except BaseException:
            self.slots.release();raise
    def process_request_thread(self,*a):
        try: super().process_request_thread(*a)
        finally:self.slots.release()
if __name__=='__main__':
    Server((os.environ.get('SONGPC_BIND','172.19.0.1'),int(os.environ.get('SONGPC_PORT','18864'))),Handler).serve_forever()
