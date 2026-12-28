from lab2_http_support import isolated_api, station, user, component_type, USER_PASSWORD

TIME = "2026-12-20T12:00:00Z"


def main():
    with isolated_api() as api:
        first = station(api, "FIRST")
        second = station(api, "SECOND")
        inspector = user(api)
        kind = component_type(api)
        api.request("PUT", f"/api/stations/{first}/components/{kind}", 201,
                    {"requiredQuantity": 2, "actualQuantity": 1})

        api = api.login("inspector", USER_PASSWORD)

        inspection_body = {
            "stationId": first, "inspectorId": inspector,
            "inspectedAtUtc": TIME, "status": "Recorded",
            "checks": [{"checkType": "visual", "result": "observed"}],
            "components": [{"componentTypeId": kind, "requiredQuantity": 2, "actualQuantity": 1}],
        }
        inspection = api.post("/api/inspections", inspection_body)
        path = f"/api/inspections/{inspection['id']}"
        assert api.get(path) == inspection
        assert api.get("/api/inspections") == [inspection]
        assert api.get(path + "/checks")[0]["checkType"] == "visual"
        assert api.get(path + "/components")[0]["actualQuantity"] == 1
        print("PASS inspection aggregate and read")

        for field, value, expected in (
            ("stationId", 99999, 404), ("inspectorId", 99999, 403),
            ("inspectedAtUtc", "2026-12-20T12:00:00", 400),
            ("status", "", 400), ("checks", None, 400),
            ("checks", inspection_body["checks"] * 2, 400),
            ("components", inspection_body["components"] * 2, 400),
            ("components", [{"componentTypeId": 99999, "requiredQuantity": 1, "actualQuantity": 1}], 404),
            ("components", [{"componentTypeId": kind, "requiredQuantity": -1, "actualQuantity": 1}], 400),
        ):
            api.post("/api/inspections", dict(inspection_body, **{field: value}), expected)
        assert api.get("/api/inspections") == [inspection]
        assert len(api.get(path + "/checks")) == len(api.get(path + "/components")) == 1
        print("PASS rejected inspection inputs leave aggregate intact")

        for suffix in ("", "/checks", "/components"):
            api.get("/api/inspections/999999" + suffix, 404)
        print("PASS missing inspection")

        defect_body = {
            "stationId": first, "inspectionId": inspection["id"], "componentTypeId": kind,
            "description": "Missing item", "isBlocking": True, "reportedById": inspector,
        }
        defect = api.post("/api/defects", defect_body)
        assert api.get(f"/api/defects/{defect['id']}") == defect
        assert api.get("/api/defects") == [defect]
        assert defect["closedAtUtc"] is None
        print("PASS defect create and read")

        for field, value, expected in (
            ("stationId", second, 409), ("stationId", 99999, 404),
            ("reportedById", 99999, 403), ("inspectionId", 99999, 404),
            ("componentTypeId", 99999, 404),
            ("description", "", 400), ("isBlocking", None, 400),
        ):
            api.post("/api/defects", dict(defect_body, **{field: value}), expected)
        api.post("/api/defects", dict(defect_body, stationId=second, inspectionId=None), 409)
        assert api.get("/api/defects") == [defect]
        api.get("/api/defects/99999", 404)
        print("PASS invalid defect, cross-station links and unchanged data")

        independent = api.post("/api/defects", dict(defect_body, inspectionId=None, componentTypeId=None))
        assert independent["inspectionId"] is None and independent["componentTypeId"] is None
        print("PASS optional associations")

    print("INSPECTIONS/DEFECTS: 6 passed, 0 failed")


if __name__ == "__main__":
    main()

