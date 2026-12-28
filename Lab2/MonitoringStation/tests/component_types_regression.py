from lab2_http_support import isolated_api


def main():
    with isolated_api() as api:
        assert api.get("/api/component-types") == []
        body = {"code": "SENSOR", "name": " Sensor "}
        created, headers = api.request("POST", "/api/component-types", 201, body)
        path = f"/api/component-types/{created['id']}"
        assert headers["Location"] == path
        assert created["active"] and created["name"] == "Sensor"
        assert api.get(path) == created
        assert api.get("/api/component-types") == [created]
        print("PASS create/read/list")

        api.post("/api/component-types", body, 409)
        api.post("/api/component-types", {"code": "!", "name": ""}, 400)
        api.get("/api/component-types/999999", 404)
        assert api.get("/api/component-types") == [created]
        print("PASS duplicate/invalid/missing and unchanged data")

    print("COMPONENT TYPES: 2 passed, 0 failed")


if __name__ == "__main__":
    main()

