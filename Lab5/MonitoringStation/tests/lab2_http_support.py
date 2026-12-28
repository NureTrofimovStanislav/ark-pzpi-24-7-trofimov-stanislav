"""Isolated loopback HTTP tests with synthetic bootstrap credentials."""

from contextlib import contextmanager, closing
import base64
import json
import os
from pathlib import Path
import secrets
import socket
import sys
import sqlite3
import subprocess
import tempfile
import time
import urllib.error
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
API = ROOT / "src" / "Monitoring.Api"
PORT = int(os.environ.get("MONITORING_TEST_PORT", "5187"))
BASE = f"http://127.0.0.1:{PORT}"
TEST_SIGNING_KEY = secrets.token_bytes(32)
BOOTSTRAP_LOGIN = "lab-test-admin"
BOOTSTRAP_PASSWORD = secrets.token_urlsafe(24)
USER_PASSWORD = "test-only-password"


def test_environment(database):
    return dict(
        os.environ,
        ASPNETCORE_ENVIRONMENT="Development",
        DatabasePath=str(database),
        ApiPort=str(PORT),
        Jwt__SigningKey=base64.b64encode(TEST_SIGNING_KEY).decode(),
        Jwt__Issuer="Monitoring.Api",
        Jwt__Audience="Monitoring.Client",
        Bootstrap__Login=BOOTSTRAP_LOGIN,
        Bootstrap__Password=BOOTSTRAP_PASSWORD,
    )


class Api:
    def __init__(self, database, token=None):
        self.database = database
        self.token = token

    def request(self, method, path, expected=200, body=None):
        data = None if body is None else json.dumps(body).encode()
        headers = {"Content-Type": "application/json"}

        if self.token:
            headers["Authorization"] = "Bearer " + self.token

        request = urllib.request.Request(BASE + path, data=data, method=method, headers=headers)

        try:
            response = urllib.request.urlopen(request, timeout=45)
        except urllib.error.HTTPError as error:
            response = error

        with response:
            raw = response.read()
            assert response.status == expected, (method, path, response.status, raw[:500])
            payload = json.loads(raw) if raw else None
            return payload, dict(response.headers)

    def get(self, path, expected=200):
        return self.request("GET", path, expected)[0]

    def post(self, path, body, expected=201):
        return self.request("POST", path, expected, body)[0]

    def login(self, login, password):
        result = self.post("/api/auth/login", {"login": login, "password": password}, 200)
        return Api(self.database, result["accessToken"])

    def sql(self, statement, parameters=()):
        with closing(sqlite3.connect(self.database)) as connection:
            connection.execute("PRAGMA foreign_keys=ON")
            with connection:
                return connection.execute(statement, parameters).fetchall()


@contextmanager
def isolated_api():
    with socket.socket() as port:
        port.bind(("127.0.0.1", PORT))

    with tempfile.TemporaryDirectory(dir=ROOT) as temporary:
        database = Path(temporary) / "test.db"
        log = Path(temporary) / "api.log"
        environment = test_environment(database)

        with log.open("w", encoding="utf-8") as output:
            dll = os.environ.get("MONITORING_API_DLL", str(API / "bin/Debug/net10.0/Monitoring.Api.dll"))
            server = subprocess.Popen(
                ["dotnet", dll, "--contentRoot", str(API)],
                env=environment, stdout=output, stderr=subprocess.STDOUT,
            )

            try:
                anonymous = Api(database)
                for _ in range(150):
                    if server.poll() is not None:
                        raise RuntimeError("API exited")
                    try:
                        api = anonymous.login(BOOTSTRAP_LOGIN, BOOTSTRAP_PASSWORD)
                        break
                    except OSError:
                        time.sleep(0.1)
                else:
                    raise RuntimeError("API startup timed out")

                yield api
            except Exception:
                output.flush()
                log_tail = log.read_text(encoding="utf-8", errors="replace")[-5000:]
                print(log_tail.encode(sys.stdout.encoding, errors="replace").decode(sys.stdout.encoding))
                raise
            finally:
                if server.poll() is None:
                    server.terminate()
                    server.wait(timeout=10)


def station(api, code="ST"):
    return api.post("/api/stations", {"code": code, "name": code})["id"]


def user(api, login="inspector", role="Inspector"):
    return api.post("/api/users", {
        "login": login, "password": USER_PASSWORD, "role": role,
    })["id"]


def component_type(api, code="CT"):
    return api.post("/api/component-types", {"code": code, "name": code})["id"]


def check(name, action):
    action()
    print("PASS", name, flush=True)

