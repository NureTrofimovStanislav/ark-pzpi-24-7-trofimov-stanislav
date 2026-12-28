from lab2_http_support import isolated_api, station


def main():
    with isolated_api() as api:
        first = station(api, "FIRST")
        second = station(api, "SECOND")
        device_body = {"code": "DEV-1", "model": "ESP32 demo"}
        device = api.post("/api/devices", device_body)
        device_id = device["id"]
        assert api.get(f"/api/devices/{device_id}") == device
        assert api.get("/api/devices") == [device]
        api.post("/api/devices", device_body, 409)
        api.post("/api/devices", {"code": " ", "model": "demo"}, 400)
        api.get("/api/devices/999999", 404)
        assert api.get("/api/devices") == [device]
        print("PASS devices create/read/duplicate/invalid/missing")

        capability = {"measurementKind": "temperature", "unit": "C", "rangeMin": -10,
                      "rangeMax": 50, "declaredAccuracy": 1, "demonstrationOnly": True}
        body = {"deviceId": device_id, "version": 1, "calibrationStatus": "Unknown",
                "capabilities": [capability]}
        profile = api.post("/api/device-profiles", body)
        profile_path = f"/api/device-profiles/{profile['id']}"
        original = api.get(profile_path + "/capabilities")
        assert api.get(profile_path) == profile
        assert original[0]["measurementKind"] == "temperature"
        print("PASS profile aggregate and capabilities")

        for invalid, expected in (
            (dict(body, deviceId=999999), 404),
            (dict(body, version=0), 400),
            (dict(body, capabilities=[capability, capability]), 400),
            (dict(body, capabilities=[dict(capability, rangeMin=60)]), 400),
            (dict(body, capabilities=[dict(capability, declaredAccuracy=-1)]), 400),
            (dict(body, calibrationAtUtc="2026-12-20T12:00:00"), 400),
            (body, 409),
        ):
            api.post("/api/device-profiles", invalid, expected)
        assert api.get("/api/device-profiles") == [profile]
        assert api.get(profile_path + "/capabilities") == original
        print("PASS rejected profiles are atomic")

        assignment_body = {"stationId": first, "deviceId": device_id}
        assignment = api.post("/api/device-assignments", assignment_body)
        path = f"/api/device-assignments/{assignment['id']}"
        assert api.get(path) == assignment
        assert api.get("/api/device-assignments") == [assignment]
        api.post("/api/device-assignments", dict(assignment_body, stationId=second), 409)
        api.post("/api/device-assignments", dict(assignment_body, stationId=999999), 404)
        api.post("/api/device-assignments", dict(assignment_body, deviceId=0), 400)
        assert api.get(path) == assignment
        print("PASS assignment and overlap protection")

        closed = api.post(path + "/close", {}, 200)
        assert closed["endedAtUtc"] is not None
        api.post(path + "/close", {}, 409)
        assert api.get(path) == closed
        following = api.post("/api/device-assignments", dict(assignment_body, stationId=second))
        assert following["stationId"] == second and following["endedAtUtc"] is None
        assert api.get(path) == closed
        print("PASS one-way close and reassignment")

        api.post("/api/device-profiles", dict(body, version=2, capabilities=[]))
        assert api.get(profile_path + "/capabilities") == original
        api.request("PUT", profile_path, 405, body)
        api.request("DELETE", path, 405)
        print("PASS historical profile and assignment have no overwrite/delete API")

        api.get("/api/device-profiles/999999/capabilities", 404)
        api.get("/api/device-assignments/999999", 404)
        api.post("/api/device-assignments/999999/close", {}, 404)
        print("PASS absent references")
    print("DEVICES: 7 passed, 0 failed")


if __name__ == "__main__":
    main()

