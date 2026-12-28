import base64
from lab2_http_support import isolated_api


def main():
    with isolated_api() as api:
        bootstrap = api.get("/api/users")
        assert len(bootstrap) == 1 and bootstrap[0]["role"] == "Administrator"
        print("PASS initial administrator")

        body = {"login": " operator ", "password": "secret-demo-password", "role": "Operator"}
        created, headers = api.request("POST", "/api/users", 201, body)
        path = f"/api/users/{created['id']}"
        assert headers["Location"] == path
        assert created["login"] == "operator" and created["active"]
        assert set(created) == {"id", "login", "role", "active", "createdAtUtc"}
        assert api.get(path) == created
        assert api.get("/api/users") == bootstrap + [created]
        print("PASS create, Location, list and read without credentials")

        hashed = api.sql("SELECT PasswordHash FROM Users WHERE Id=?", (created["id"],))[0][0]
        assert hashed != body["password"]
        assert base64.b64decode(hashed)[0] == 1
        print("PASS stored Identity V3 hash, not plaintext")

        api.get("/api/users/999999", 404)
        print("PASS missing user")

        for invalid in (
            {"login": "", "password": "p", "role": "Operator"},
            {"login": "new", "password": "", "role": "Operator"},
            {"login": "new", "password": "p", "role": ""},
        ):
            api.post("/api/users", invalid, 400)
        print("PASS required fields")

        api.post("/api/users", body, 409)
        assert api.get("/api/users") == bootstrap + [created]
        assert api.sql("SELECT PasswordHash FROM Users WHERE Id=?", (created["id"],)) == [(hashed,)]
        print("PASS duplicate, unchanged data")

        spec = api.get("/openapi/v1.json")
        assert "/api/users" in spec["paths"]
        assert "PasswordHash" not in str(spec["components"]["schemas"])
        print("PASS OpenAPI")
    print("USERS: 7 passed, 0 failed")


if __name__ == "__main__":
    main()

