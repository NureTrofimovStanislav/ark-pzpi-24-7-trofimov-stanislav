"""JWT, authorization, administrative invariants and audit on isolated SQLite."""

import base64
import concurrent.futures
import hashlib
import hmac
import json
import time
from lab2_http_support import (
    Api, BOOTSTRAP_LOGIN, BOOTSTRAP_PASSWORD, TEST_SIGNING_KEY, USER_PASSWORD,
    isolated_api, station, component_type, user,
)


def encoded(value):
    return base64.urlsafe_b64encode(value).rstrip(b"=").decode()


def signed_token(user_id, version, **changes):
    now = int(time.time())
    payload = {
        "sub": str(user_id), "av": version, "role": "Administrator",
        "iss": "Monitoring.Api", "aud": "Monitoring.Client",
        "iat": now, "nbf": now, "exp": now + 3600,
    }
    payload.update(changes)
    body = encoded(b'{"alg":"HS256","typ":"JWT"}') + "." + encoded(json.dumps(payload).encode())
    signature = hmac.new(TEST_SIGNING_KEY, body.encode(), hashlib.sha256).digest()
    return body + "." + encoded(signature)


def put(api, path, body, expected=200):
    return api.request("PUT", path, expected, body)[0]


def main():
    with isolated_api() as admin:
        anonymous = Api(admin.database)
        admin_id = admin.get("/api/users")[0]["id"]
        inspector_id = user(admin, "inspector", "Inspector")
        operator_id = user(admin, "operator", "Operator")
        inspector = anonymous.login("inspector", USER_PASSWORD)
        operator = anonymous.login("operator", USER_PASSWORD)

        anonymous.get("/api/stations", 401)
        anonymous.post("/api/users", {"login": "bad", "role": "Administrator", "password": "test"}, 401)
        anonymous.post("/api/auth/login", {"login": BOOTSTRAP_LOGIN, "password": "wrong"}, 401)
        response = anonymous.post(
            "/api/auth/login", {"login": BOOTSTRAP_LOGIN, "password": BOOTSTRAP_PASSWORD}, 200,
        )
        assert response["expiresIn"] == 3600 and response["tokenType"] == "Bearer"
        assert "refreshToken" not in response
        payload_segment = response["accessToken"].split(".")[1]
        token_claims = json.loads(base64.urlsafe_b64decode(payload_segment + "=" * (-len(payload_segment) % 4)))
        assert token_claims["exp"] - token_claims["iat"] == 3600
        print("PASS anonymous denial, login, token contract")

        version = admin.sql("SELECT AuthenticationVersion FROM Users WHERE Id=?", (admin_id,))[0][0]
        valid = signed_token(admin_id, version)
        Api(admin.database, valid).get("/api/stations")
        body, signature = valid.rsplit(".", 1)
        wrong_signature = ("A" if signature[0] != "A" else "B") + signature[1:]
        now = int(time.time())
        invalid = [
            "not-a-token", body + "." + wrong_signature,
            signed_token(admin_id, version, iat=now - 3601, nbf=now - 3601, exp=now - 1),
            signed_token(admin_id, version, nbf=int(time.time()) + 60),
            signed_token(admin_id, version, iss="wrong"),
            signed_token(admin_id, version, aud="wrong"),
            signed_token(admin_id, version + 1),
            signed_token(999999, 1),
        ]
        for token in invalid:
            Api(admin.database, token).get("/api/stations", 401)
        print("PASS invalid signature, expiration, not-before, issuer, audience, version, identity")

        first = station(admin, "FIRST")
        kind = component_type(admin)
        device = admin.post("/api/devices", {"code": "DEV", "model": "demo"})["id"]
        quantity_path = f"/api/stations/{first}/components/{kind}"
        for client in (inspector, operator):
            for route in (
                "/api/stations", "/api/component-types", "/api/inspections", "/api/defects",
                "/api/devices", "/api/device-profiles", "/api/device-assignments",
                "/api/telemetry", "/api/readiness", "/api/admission", quantity_path.rsplit("/", 1)[0],
            ):
                client.get(route)
            client.get("/api/users", 403)
            client.get("/api/audit", 403)
            for route in ("/api/stations", "/api/component-types", "/api/devices", "/api/device-profiles"):
                client.post(route, {}, 403)
            client.post("/api/users", {}, 403)
            put(client, f"/api/users/{admin_id}/role", {"role": "Operator"}, 403)
            put(client, f"/api/users/{admin_id}/active", {"active": False}, 403)

        quantity = {"requiredQuantity": 1, "actualQuantity": 1}
        put(inspector, quantity_path, quantity, 201)
        put(operator, quantity_path, quantity, 403)
        assignment = inspector.post("/api/device-assignments", {"stationId": first, "deviceId": device})
        operator.post("/api/device-assignments", {}, 403)
        operator.post(f"/api/device-assignments/{assignment['id']}/close", {}, 403)
        inspector.post(f"/api/device-assignments/{assignment['id']}/close", {}, 200)

        inspection = {
            "stationId": first, "inspectorId": inspector_id,
            "inspectedAtUtc": "2026-12-20T12:00:00Z", "status": "Completed",
            "checks": [{"checkType": "visual", "result": "Passed"}], "components": [],
        }
        operator.post("/api/inspections", inspection, 403)
        inspector.post("/api/inspections", dict(inspection, inspectorId=admin_id), 403)
        inspector.post("/api/inspections", inspection)

        defect = {
            "stationId": first, "reportedById": inspector_id,
            "description": "test", "isBlocking": False,
        }
        operator.post("/api/defects", defect, 403)
        inspector.post("/api/defects", dict(defect, reportedById=admin_id), 403)
        inspector.post("/api/defects", defect)
        assert len(admin.get("/api/inspections")) == len(admin.get("/api/defects")) == 1
        print("PASS all role families, allowed inspector actions, denied operator actions and spoofed authors")

        forged = Api(admin.database, signed_token(operator_id, 1, role="Administrator"))
        forged.get("/api/users", 403)
        put(admin, f"/api/users/{operator_id}/role", {"role": "Inspector"})
        put(operator, quantity_path, quantity, 200)
        put(admin, f"/api/users/{operator_id}/role", {"role": "Operator"})
        put(operator, quantity_path, quantity, 403)
        print("PASS current role from DB overrides stale or forged role claim")

        before = admin.get(f"/api/users/{operator_id}")
        put(admin, f"/api/users/{operator_id}/role", {"role": "Bogus"}, 400)
        put(admin, "/api/users/999999/active", {"active": False}, 404)
        assert admin.get(f"/api/users/{operator_id}") == before
        put(admin, f"/api/users/{operator_id}/active", {"active": False})
        operator.get("/api/stations", 401)
        anonymous.post("/api/auth/login", {"login": "operator", "password": USER_PASSWORD}, 401)
        put(admin, f"/api/users/{operator_id}/active", {"active": True})
        operator.get("/api/stations", 401)
        anonymous.login("operator", USER_PASSWORD).get("/api/stations")
        print("PASS validation, deactivation and old token stays revoked after reactivation")

        inspector2 = anonymous.login("inspector", USER_PASSWORD)
        inspector.post("/api/auth/change-password", {"currentPassword": "bad", "newPassword": "new"}, 401)
        old_version = admin.sql("SELECT AuthenticationVersion FROM Users WHERE Id=?", (inspector_id,))[0][0]
        replacement = "synthetic-new-password"
        inspector.post("/api/auth/change-password", {
            "currentPassword": USER_PASSWORD, "newPassword": replacement,
        }, 204)
        assert admin.sql("SELECT AuthenticationVersion FROM Users WHERE Id=?", (inspector_id,))[0][0] == old_version + 1
        inspector.get("/api/stations", 401)
        inspector2.get("/api/stations", 401)
        anonymous.post("/api/auth/login", {"login": "inspector", "password": USER_PASSWORD}, 401)
        anonymous.login("inspector", replacement).get("/api/stations")
        print("PASS password change, all old tokens revoked, new credentials work")

        audit = admin.sql("SELECT ActorId,Action,TargetId,Details FROM Audit ORDER BY Id")
        actions = {entry[1] for entry in audit}
        assert {
            "AdministratorBootstrapped", "UserCreated", "UserRoleChanged",
            "UserDeactivated", "UserActivated", "UserPasswordChanged",
        }.issubset(actions)
        assert any(entry[:3] == (inspector_id, "UserPasswordChanged", str(inspector_id)) for entry in audit)
        audit_text = str(audit)
        for secret in (BOOTSTRAP_PASSWORD, USER_PASSWORD, replacement, inspector.token, admin.token):
            assert secret not in audit_text
        print("PASS audit actor, target, action and absence of passwords/tokens")

        put(admin, f"/api/users/{admin_id}/role", {"role": "Operator"}, 409)
        put(admin, f"/api/users/{admin_id}/active", {"active": False}, 409)
        assert admin.get(f"/api/users/{admin_id}")["active"]
        print("PASS last active administrator invariant")

        before_count = admin.sql("SELECT COUNT(*) FROM Audit")[0][0]
        admin.sql(
            "CREATE TRIGGER TestRejectAudit BEFORE INSERT ON Audit WHEN NEW.Action='UserRoleChanged' "
            "BEGIN SELECT RAISE(ABORT,'synthetic audit failure'); END"
        )
        put(admin, f"/api/users/{operator_id}/role", {"role": "Inspector"}, 500)
        admin.sql("DROP TRIGGER TestRejectAudit")
        assert admin.get(f"/api/users/{operator_id}")["role"] == "Operator"
        assert admin.sql("SELECT COUNT(*) FROM Audit")[0][0] == before_count
        print("PASS administrative change rolls back when audit insert fails")

        second_id = user(admin, "second-admin", "Administrator")
        second_admin = anonymous.login("second-admin", USER_PASSWORD)

        def deactivate(client, target):
            try:
                put(client, f"/api/users/{target}/active", {"active": False})
                return 200
            except AssertionError as error:
                return error.args[0][2]

        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            first_future = pool.submit(deactivate, admin, admin_id)
            second_future = pool.submit(deactivate, second_admin, second_id)
            outcomes = [first_future.result(), second_future.result()]

        assert outcomes.count(200) == 1 and all(code in (200, 409) for code in outcomes), outcomes
        assert admin.sql("SELECT COUNT(*) FROM Users WHERE Role='Administrator' AND Active=1") == [(1,)]
        print("PASS concurrent deactivation preserves one administrator")

        for _ in range(5):
            anonymous.post("/api/auth/login", {"login": "rate-test", "password": "bad"}, 401)
        _, headers = anonymous.request(
            "POST", "/api/auth/login", 429, {"login": "rate-test", "password": "bad"},
        )
        assert int(headers["Retry-After"]) > 0
        blocked = False
        for index in range(21):
            try:
                anonymous.post("/api/auth/login", {"login": f"alias-{index}", "password": "bad"}, 401)
            except AssertionError as error:
                assert error.args[0][2] == 429
                blocked = True
                break
        assert blocked
        print("PASS rate limit by login/IP and protection from rotating logins")

    print("AUTH SECURITY: 11 groups passed, 0 failed")


if __name__ == "__main__":
    main()

