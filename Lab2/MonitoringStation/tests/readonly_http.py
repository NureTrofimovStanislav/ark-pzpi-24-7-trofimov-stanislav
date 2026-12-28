from lab2_http_support import isolated_api, station, user, component_type, USER_PASSWORD

TIME = "2026-12-20 12:00:00.0000000"


def seed(api):
    first = station(api, "FIRST")
    second = station(api, "SECOND")
    actor = user(api)
    kind = component_type(api)
    device = api.post("/api/devices", {"code": "DEV", "model": "demo"})["id"]
    profile = api.post("/api/device-profiles", {
        "deviceId": device, "version": 1, "calibrationStatus": "Unknown", "capabilities": [],
    })["id"]

    api.sql(
        "INSERT INTO Assignments(Id,StationId,DeviceId,StartedAtUtc) VALUES(1,?,?,?)",
        (first, device, TIME),
    )
    api.sql(
        "INSERT INTO Telemetry(Id,AssignmentId,DeviceId,ProfileId,EventId,ObservedAtUtc,ReceivedAtUtc,QualityCode)"
        " VALUES(1,1,?,?,?, ?,?,?)",
        (device, profile, "event", TIME, TIME, "Unknown"),
    )
    api.sql(
        "INSERT INTO Assessments(Id,StationId,AssessedAtUtc,Outcome,RuleVersion) VALUES(1,?,?,?,?)",
        (first, TIME, "Unknown", "test-version"),
    )
    api.sql(
        "INSERT INTO Assessments(Id,StationId,AssessedAtUtc,Outcome,RuleVersion) VALUES(2,?,?,?,?)",
        (second, TIME, "Unknown", "test-version"),
    )
    defect = api.login("inspector", USER_PASSWORD).post("/api/defects", {
        "stationId": first, "reportedById": actor, "description": "test", "isBlocking": True,
    })["id"]
    api.sql("INSERT INTO AssessmentReasons(AssessmentId,ReasonCode) VALUES(1,'demo')")
    api.sql(
        "INSERT INTO AssessmentComponents(AssessmentId,ComponentTypeId,RequiredQuantity,ActualQuantity)"
        " VALUES(1,?,2,1)", (kind,),
    )
    api.sql("INSERT INTO AssessmentTelemetry(AssessmentId,TelemetryId) VALUES(1,1)")
    api.sql("INSERT INTO AssessmentDefects(AssessmentId,DefectId,WasBlocking) VALUES(1,?,1)", (defect,))
    api.sql(
        "INSERT INTO Decisions(Id,StationId,AssessmentId,DecidedById,Decision,Reason,DecidedAtUtc)"
        " VALUES(1,?,1,?,'test','test reason',?)", (first, actor, TIME),
    )
    api.sql(
        "INSERT INTO Audit(ActorId,Action,TargetType,TargetId,OccurredAtUtc,Details)"
        " VALUES(?,'test','Station',?,?,?)", (actor, str(first), TIME, "sensitive fixture"),
    )
    api.sql("INSERT INTO AssessmentTelemetry(AssessmentId,TelemetryId) VALUES(2,1)")
    api.sql("INSERT INTO AssessmentDefects(AssessmentId,DefectId,WasBlocking) VALUES(2,?,1)", (defect,))


def main():
    with isolated_api() as api:
        routes = ("/api/telemetry", "/api/readiness", "/api/admission", "/api/audit")
        for route in routes:
            if route == "/api/audit":
                assert api.get(route)[0]["action"] == "AdministratorBootstrapped"
            else:
                assert api.get(route) == []
            api.get(route + "/999999", 404)
        print("PASS empty and missing reads")

        seed(api)
        telemetry = api.get("/api/telemetry/1")
        assert telemetry["eventId"] == "event"
        assert telemetry["temperatureC"] is None and telemetry["observedAtUtc"].endswith("Z")
        assert api.get("/api/telemetry") == [telemetry]
        print("PASS telemetry provenance and UTC")

        assessment = api.get("/api/readiness/1")
        assert assessment["ruleVersion"] == "test-version"
        assert len(api.get("/api/readiness")) == 2
        for child in ("reasons", "components", "telemetry", "defects"):
            assert len(api.get("/api/readiness/1/" + child)) == 1
            api.get("/api/readiness/999999/" + child, 404)
        api.get("/api/readiness/2/telemetry", 409)
        api.get("/api/readiness/2/defects", 409)
        print("PASS readiness evidence and inconsistent history detection")

        decision = api.get("/api/admission/1")
        assert api.get("/api/admission") == [decision] and decision["assessmentId"] == 1
        audit = next(item for item in api.get("/api/audit") if item["action"] == "test")
        assert api.get(f"/api/audit/{audit['id']}") == audit and "details" not in audit
        print("PASS admission and audit metadata")

        before = {route: api.get(route) for route in routes}
        for route in routes:
            api.post(route, {}, 405)
            api.request("PUT", route + "/1", 405, {})
            api.request("DELETE", route + "/1", 405)
        for route in routes:
            assert api.get(route) == before[route]
        print("PASS no public mutation routes and no changes")

        schema = api.get("/openapi/v1.json")
        for route in routes:
            assert set(schema["paths"][route]) == {"get"}
            assert set(schema["paths"][route + "/{id}"]) == {"get"}
        print("PASS readonly OpenAPI")
    print("READONLY: 6 passed, 0 failed")


if __name__ == "__main__":
    main()

