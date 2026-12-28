"""Real loopback HTTP against an isolated migrated SQLite file."""
import json, os, pathlib, socket, subprocess, tempfile, time, urllib.error, urllib.request

root=pathlib.Path(__file__).resolve().parents[1]
api=root/'src/Monitoring.Api'
dll=pathlib.Path(os.environ.get('MONITORING_API_DLL',str(api/'bin/Debug/net10.0/Monitoring.Api.dll')))
port=int(os.environ.get('MONITORING_TEST_PORT','5187'))
base=f'http://127.0.0.1:{port}'
from lab2_http_support import Api, test_environment, BOOTSTRAP_LOGIN, BOOTSTRAP_PASSWORD
passed=0
token=None
def request(path, method='GET', body=None, expected=200):
    data=None if body is None else json.dumps(body).encode()
    req=urllib.request.Request(base+path,data=data,method=method,headers={'Content-Type':'application/json','Authorization':'Bearer '+str(token)})
    try: response=urllib.request.urlopen(req,timeout=5)
    except urllib.error.HTTPError as error: response=error
    with response:
        raw=response.read(); assert response.status==expected,(response.status,raw[:500]); return json.loads(raw) if raw and 'json' in response.headers.get('Content-Type','') else raw
def run():
    global passed, token
    with socket.socket() as sock: sock.bind(('127.0.0.1',port))
    with tempfile.TemporaryDirectory(dir=root) as tmp:
        env=test_environment(pathlib.Path(tmp)/'test.db')
        proc=None
        def start():
            global token
            p=subprocess.Popen(['dotnet',str(dll),'--contentRoot',str(api)],env=env,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
            for _ in range(100):
                if p.poll() is not None: raise RuntimeError('API exited: '+str(p.returncode))
                try: token=Api(pathlib.Path(tmp)/'test.db').login(BOOTSTRAP_LOGIN,BOOTSTRAP_PASSWORD).token; return p
                except OSError: time.sleep(.1)
            p.terminate(); p.wait(); raise RuntimeError('API startup timed out')
        def check(name,fn):
            global passed
            fn(); passed+=1; print('PASS',name,flush=True)
        try:
            proc=start()
            check('empty list',lambda: None if request('/api/stations')==[] else 1/0)
            item=request('/api/stations','POST',{'code':'TEST-1','name':'Station','location':'Lab'},201); passed+=1; print('PASS create',flush=True)
            check('get id',lambda: None if request('/api/stations/'+str(item['id']))['code']=='TEST-1' else 1/0)
            check('listed',lambda: None if any(x['id']==item['id'] for x in request('/api/stations')) else 1/0)
            check('not found',lambda:request('/api/stations/999999',expected=404))
            check('invalid',lambda:request('/api/stations','POST',{'code':' ','name':''},400))
            check('duplicate',lambda:request('/api/stations','POST',{'code':'TEST-1','name':'Again'},409))
            check('openapi',lambda: None if len(request('/openapi/v1.json')['paths'])>=2 else 1/0)
            check('swagger',lambda: None if b'swagger' in request('/swagger/index.html').lower() else 1/0)
            bootstrap_before = Api(pathlib.Path(tmp)/"test.db").sql("SELECT Id,PasswordHash FROM Users")
            proc.terminate(); proc.wait(timeout=10); proc=start()
            assert Api(pathlib.Path(tmp)/"test.db").sql("SELECT Id,PasswordHash FROM Users") == bootstrap_before
            assert Api(pathlib.Path(tmp)/"test.db").sql("SELECT COUNT(*) FROM Audit WHERE Action='AdministratorBootstrapped'") == [(1,)]
            check('persistence after restart',lambda: None if request('/api/stations/'+str(item['id']))['code']=='TEST-1' else 1/0)
        finally:
            if proc and proc.poll() is None: proc.terminate(); proc.wait(timeout=10)
    print(f'HTTP: {passed} passed, 0 failed')
if __name__=='__main__': run()

