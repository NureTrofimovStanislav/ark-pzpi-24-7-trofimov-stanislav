"""HTTP integration tests using an isolated migrated SQLite file."""
import concurrent.futures
from contextlib import closing
import json
import os
import pathlib
import socket
import sqlite3
import subprocess
import tempfile
import time
import urllib.error
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[1]
API = ROOT / 'src' / 'Monitoring.Api'
PORT = int(os.environ.get('MONITORING_TEST_PORT', '5187'))
from lab2_http_support import Api, test_environment, BOOTSTRAP_LOGIN, BOOTSTRAP_PASSWORD
token = None
BASE = f'http://127.0.0.1:{PORT}'

def request(path, method='GET', body=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(BASE + path, data=data, method=method, headers={'Content-Type': 'application/json', 'Authorization': 'Bearer '+str(token)})
    try:
        result = urllib.request.urlopen(req, timeout=45)
    except urllib.error.HTTPError as error:
        result = error
    with result:
        raw = result.read()
        return result.status, dict(result.headers), json.loads(raw) if raw else None

def main():
    global token
    with socket.socket() as port:
        port.bind(('127.0.0.1', PORT))
    passed = failed = 0
    with tempfile.TemporaryDirectory(dir=ROOT) as temporary:
        database = pathlib.Path(temporary) / 'stations.db'
        env = test_environment(database)
        server = subprocess.Popen(['dotnet', os.environ.get('MONITORING_API_DLL', str(API / 'bin/Debug/net10.0/Monitoring.Api.dll')), '--contentRoot', str(API)], env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            for _ in range(100):
                if server.poll() is not None: raise RuntimeError('Server exited')
                try:
                    token = Api(database).login(BOOTSTRAP_LOGIN, BOOTSTRAP_PASSWORD).token
                    break
                except OSError:
                    time.sleep(.1)
            else: raise RuntimeError('Server did not start')
            def test(name, fn):
                nonlocal passed, failed
                try: fn(); passed += 1; print('PASS', name, flush=True)
                except Exception as error: failed += 1; print('FAIL', name, repr(error), flush=True)
            def status(path, method, body, expected):
                actual, headers, payload = request(path, method, body)
                assert actual == expected, (actual, expected, payload)
                return headers, payload
            station = status('/api/stations', 'POST', {'code':'SC-1','name':'Station'}, 201)[1]['id']
            component = status('/api/component-types', 'POST', {'code':'CT-1','name':'Sensor'}, 201)[1]['id']
            path = f'/api/stations/{station}/components'
            item = f'{path}/{component}'
            pair = {'requiredQuantity':2,'actualQuantity':1}
            test('01 empty list', lambda: (_ for _ in ()).throw(AssertionError()) if status(path,'GET',None,200)[1] != [] else None)
            test('02 missing station list', lambda: status('/api/stations/999999/components','GET',None,404))
            def create():
                headers, result = status(item,'PUT',pair,201)
                assert headers['Location'] == item and result == {'stationId':station,'componentTypeId':component,**pair}
            test('03 create and Location', create)
            test('04 read item', lambda: status(item,'GET',None,200))
            test('05 list', lambda: (_ for _ in ()).throw(AssertionError()) if len(status(path,'GET',None,200)[1]) != 1 else None)
            updated = {'requiredQuantity':3,'actualQuantity':2}
            test('06 update', lambda: status(item,'PUT',updated,200))
            test('07 repeated PUT', lambda: status(item,'PUT',updated,200))
            test('08 negative required', lambda: status(item,'PUT',{'requiredQuantity':-1,'actualQuantity':0},400))
            test('09 negative actual', lambda: status(item,'PUT',{'requiredQuantity':0,'actualQuantity':-1},400))
            test('10 zeros', lambda: status(item,'PUT',{'requiredQuantity':0,'actualQuantity':0},200))
            test('11 actual greater', lambda: status(item,'PUT',{'requiredQuantity':1,'actualQuantity':4},200))
            def missing_fields():
                for body in ({},{'requiredQuantity':0},{'actualQuantity':0}): status(item,'PUT',body,400)
            test('12 missing fields', missing_fields)
            test('13 missing station PUT', lambda: status(f'/api/stations/999999/components/{component}','PUT',pair,404))
            test('14 missing type PUT', lambda: status(f'{path}/999999','PUT',pair,404))
            def set_state(sql):
                with closing(sqlite3.connect(database)) as connection, connection: connection.execute(sql)
            set_state(f"UPDATE Stations SET RetiredAtUtc='2026-01-01' WHERE Id={station}")
            test('15 retired station', lambda: status(item,'PUT',pair,409))
            test('17a read retired', lambda: status(item,'GET',None,200))
            set_state(f'UPDATE Stations SET RetiredAtUtc=NULL WHERE Id={station}')
            set_state(f'UPDATE ComponentTypes SET Active=0 WHERE Id={component}')
            test('16 inactive type', lambda: status(item,'PUT',pair,409))
            test('17b read inactive', lambda: status(item,'GET',None,200))
            set_state(f'UPDATE ComponentTypes SET Active=1 WHERE Id={component}')
            def concurrent_puts():
                other = status('/api/component-types', 'POST', {'code':'CT-2','name':'Cable'}, 201)[1]['id']
                new_item = f'{path}/{other}'
                with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
                    results = list(pool.map(lambda _: request(new_item,'PUT',pair)[0], range(8)))
                assert sorted(results) == [200]*7+[201], results
                with closing(sqlite3.connect(database)) as connection:
                    assert connection.execute('SELECT COUNT(*) FROM StationComponents WHERE StationId=? AND ComponentTypeId=?',(station,other)).fetchone()[0] == 1
            test('18 concurrent PUT', concurrent_puts)
            def locked_timeout():
                with closing(sqlite3.connect(database, timeout=1)) as connection:
                    connection.execute('BEGIN IMMEDIATE')
                    try:
                        headers, payload = status(item,'PUT',{'requiredQuantity':9,'actualQuantity':9},503)
                        assert payload['status'] == 503
                    finally:
                        connection.rollback()
            test('18b BEGIN IMMEDIATE timeout', locked_timeout)
            def integrity():
                with closing(sqlite3.connect(database)) as connection:
                    rows=connection.execute('SELECT RequiredQuantity, ActualQuantity FROM StationComponents WHERE StationId=? AND ComponentTypeId=?',(station,component)).fetchall()
                    assert rows == [(1,4)], rows
                    assert not connection.execute('PRAGMA foreign_key_check').fetchall()
            test('19 integrity after rejected requests', integrity)
            print(f'STATION COMPONENTS: {passed} passed, {failed} failed', flush=True)
            if failed: raise SystemExit(1)
        finally:
            server.terminate(); server.wait(timeout=10)

if __name__ == '__main__': main()

