"""Local SQL Server/HTTP smoke checks. Build first; stop both APIs before running.
Requires Python 3 and SQL Server sqlcmd on PATH. No third-party Python packages.
Uses existing development user secrets and deletes only its own patient fixtures.
"""
import base64
import concurrent.futures
import json
import os
from pathlib import Path
import shutil
import socket
import ssl
import subprocess
import tempfile
import time
import urllib.error
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]


def flatten(value, prefix=""):
    result = {}
    for key, item in value.items():
        if isinstance(item, dict):
            result.update(flatten(item, prefix + key + ":"))
        else:
            result[prefix + key] = item
    return result


def configuration(service):
    api = ROOT / service / (service + ".Api")
    result = {}
    for path in (api / "appsettings.json", api / "appsettings.Development.json"):
        if path.exists():
            result.update(flatten(json.loads(path.read_text(encoding="utf-8-sig"))))
    import xml.etree.ElementTree as ET
    secret_id = ET.parse(api / (service + ".Api.csproj")).findtext(".//UserSecretsId")
    secret_path = Path(os.environ["APPDATA"]) / "Microsoft/UserSecrets" / secret_id / "secrets.json"
    if secret_path.exists():
        result.update(flatten(json.loads(secret_path.read_text(encoding="utf-8-sig"))))
    return result


class Smoke:
    def __init__(self):
        self.processes = []
        self.logs = []
        self.token = None
        self.patient = None
        self.admissions = []
        self.patient_config = configuration("PatientService")
        self.identity_config = configuration("IdentityService")
        self.opener = urllib.request.build_opener(
            urllib.request.ProxyHandler({}),
            urllib.request.HTTPSHandler(context=ssl._create_unverified_context()))
        self.checks = 0

    def start(self, service, port):
        api = ROOT / service / (service + ".Api")
        env = os.environ.copy()
        env.update(ASPNETCORE_ENVIRONMENT="Development", DOTNET_ENVIRONMENT="Development",
                   ASPNETCORE_URLS="https://localhost:" + str(port))
        env["NO_PROXY"] = env["no_proxy"] = "localhost,127.0.0.1,::1"
        log = tempfile.TemporaryFile()
        process = subprocess.Popen(
            ["dotnet", str(api / "bin/Debug/net10.0" / (service + ".Api.dll"))],
            cwd=api, env=env, stdout=log, stderr=log,
            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        self.logs.append(log)
        self.processes.append(process)
        for _ in range(60):
            if process.poll() is not None:
                raise RuntimeError(service + " failed to start; check local configuration.")
            try:
                self.http("/health/live", port=port, authenticated=False)
                return process
            except (OSError, AssertionError):
                time.sleep(0.25)
        raise RuntimeError(service + " startup timed out.")

    def http(self, path, body=None, expected=200, method=None, authenticated=True,
             headers=None, port=7201):
        request_headers = {"Content-Type": "application/json", **(headers or {})}
        if authenticated and self.token:
            request_headers["Authorization"] = "Bearer " + self.token
        request = urllib.request.Request(
            "https://localhost:" + str(port) + path, headers=request_headers,
            data=None if body is None else json.dumps(body).encode(), method=method)
        try:
            with self.opener.open(request, timeout=15) as response:
                status, raw, response_headers = response.status, response.read(), response.headers
        except urllib.error.HTTPError as error:
            status, raw, response_headers = error.code, error.read(), error.headers
        if status not in (expected if isinstance(expected, tuple) else (expected,)):
            # Never include bodies or headers: authentication responses contain tokens.
            raise AssertionError(f"{method or ('POST' if body is not None else 'GET')} {path}: expected {expected}, got {status}")
        self.checks += 1
        return (json.loads(raw) if raw else None), response_headers

    def sql(self, query):
        # Parse only the non-secret target; sqlcmd uses Windows authentication.
        connection = self.patient_config["ConnectionStrings:PatientDb"]
        parts = dict(part.split("=", 1) for part in connection.split(";") if "=" in part)
        parts = {key.strip().lower(): value.strip() for key, value in parts.items()}
        server = parts.get("data source", parts.get("server"))
        database = parts.get("initial catalog", parts.get("database"))
        if database != "hospital-manager":
            raise RuntimeError("Smoke cleanup is limited to hospital-manager.")
        result = subprocess.run(
            ["sqlcmd", "-S", server, "-d", database, "-E", "-C", "-b", "-l", "5",
             "-Q", "SET QUOTED_IDENTIFIER ON; " + query],
            capture_output=True, timeout=20)
        if result.returncode:
            raise RuntimeError("Fixture SQL verification/cleanup failed.")

    def test_authentication(self):
        data, _ = self.http("/api/auth/login", {
            "email": self.identity_config["BootstrapAdmin:Email"],
            "password": self.identity_config["BootstrapAdmin:Password"]
        }, authenticated=False)
        self.token = data["accessToken"]
        self.http("/api/auth/me")
        self.http("/api/patients/search", {}, expected=401, authenticated=False)
        self.http("/api/patients/search", {}, expected=401,
                  authenticated=False, headers={"Authorization": "Bearer invalid"})
        self.http("/api/auth/login", {
            "email": "missing-" + uuid.uuid4().hex + "@example.invalid",
            "password": "InvalidPassword123"
        }, expected=401, authenticated=False)

    def test_tables(self):
        self.http("/api/tables", expected=401, authenticated=False)
        tables = self.http("/api/tables")[0]
        for name in ("patients", "admissions", "transfers", "discharges"):
            path = "/api/" + name + "/search"
            columns = list(dict.fromkeys(c["field"] for c in tables[name] if c["sortable"]))
            sort = [{"col": c, "direction": "asc"} for c in columns]
            self.http(path, {"sort": sort})
            if name != "patients":
                self.http(path, {"columnFilters": [{"col": "departmentName", "type": "contains", "value": "قلب"}]})
            self.http(path, {"sort": [{"col": "actions", "direction": "asc"}]}, expected=400)
            self.http(path, {"sort": [{"col": columns[0], "direction": "bad"}]}, expected=400)
        self.http("/api/employees?sort=name:asc,email:desc,status:asc,createdAt:desc")
        self.http("/api/employees?sort=bad:asc", expected=400)
        self.http("/api/patients/search", {"columnFilters": [None]}, expected=400)
        sort = [{"col": "nationalCode", "direction": "desc"}]
        path = "/api/patients/search"
        rows = self.http(path, {"sort": sort, "pageSize": 2})[0]["items"]
        for index, row in enumerate(rows):
            page = self.http(path, {"sort": sort, "pageSize": 1, "pageNumber": index + 1})[0]
            assert page["items"][0]["id"] == row["id"]
            filtered = self.http(path, {"columnFilters": [
                {"col": "nationalCode", "type": "equal", "value": row["nationalCode"]}]} )[0]
            assert filtered["totalCount"] == 1

    def test_cors(self):
        _, headers = self.http("/api/patients/search", expected=204, method="OPTIONS",
            authenticated=False, headers={"Origin": "http://localhost:4200",
            "Access-Control-Request-Method": "POST",
            "Access-Control-Request-Headers": "authorization,content-type"})
        assert headers.get("Access-Control-Allow-Origin") == "http://localhost:4200"
        _, headers = self.http("/api/patients/search", expected=204, method="OPTIONS",
            authenticated=False, headers={"Origin": "https://unlisted.example",
            "Access-Control-Request-Method": "POST"})
        assert headers.get("Access-Control-Allow-Origin") is None

    def test_workflow_and_queries(self):
        data, _ = self.http("/api/patients", {
            "firstName": "Smoke", "lastName": "Temporary",
            "nationalCode": uuid.uuid4().hex[:20], "birthDate": "1990-01-01", "gender": 1
        }, expected=201)
        self.patient = data["id"]
        admission, _ = self.http("/api/admissions", {"patientId": self.patient}, expected=201)
        aid = admission["id"]
        self.admissions.append(aid)
        def progress():
            return self.http("/api/admissions/open-progress", [self.patient])[0]
        assert progress()[0]["admissionId"] == aid and not progress()[0]["hasMedicalRecord"]
        departments, _ = self.http("/api/departments")
        assign = "/api/admissions/" + aid + "/assign-department"
        self.http(assign, {"departmentId": departments[0]["id"]}, expected=409)
        self.http("/api/admissions/" + aid + "/medical-records",
                  {"reason": "Observation", "notes": None}, expected=201)
        self.http(assign, {"departmentId": departments[0]["id"]})
        self.http(assign, {"departmentId": departments[0]["id"]}, expected=409)
        transfer, _ = self.http("/api/transfers", {
            "admissionId": aid, "toDepartmentId": departments[1]["id"], "reason": "Monitoring"
        }, expected=201)
        tid = transfer["id"]
        assert progress()[0]["transferId"] == tid and progress()[0]["isActive"]
        self.http("/api/transfers/" + tid + "/complete", method="POST", expected=409)
        self.http("/api/transfers/" + tid + "/approve", method="POST")
        self.http("/api/transfers/" + tid + "/complete", method="POST")
        moved, _ = self.http("/api/admissions/" + aid)
        assert moved["departmentId"] == departments[1]["id"]
        discharge, _ = self.http("/api/discharges", {"admissionId": aid, "reason": "Recovered"}, expected=201)
        did = discharge["id"]
        assert progress()[0]["dischargeId"] == did
        self.http("/api/discharges/" + did + "/complete", method="POST", expected=409)
        self.http("/api/discharges/" + did + "/approve", method="POST")
        def complete(_):
            return self.http("/api/discharges/" + did + "/complete",
                             method="POST", expected=(200, 409))[0]
        with concurrent.futures.ThreadPoolExecutor(2) as pool:
            outcomes = list(pool.map(complete, range(2)))
        assert sorted(item["status"] for item in outcomes) == [2, 409]
        finished, _ = self.http("/api/admissions/" + aid)
        assert progress() == []
        assert self.http("/api/dashboard")[0]["active"] is not None
        summaries = self.http("/api/admissions/patient-summaries", [aid])[0]
        assert len(summaries) == 1 and summaries[0]["patientId"] == self.patient
        self.http("/api/admissions/patient-summaries", [], expected=400)
        timeline = "/api/patients/" + self.patient + "/timeline"
        events = self.http(timeline)[0]["items"]
        steps = [event["step"] for event in events]
        assert steps.count("CompleteDischarge") == steps.count("CreateMedicalRecord") == 1
        assert "CompleteTransfer" in steps and "RegisterPatient" in steps
        assert self.http(timeline+"?pageNumber=2&pageSize=2")[0]["items"] == events[2:4]
        self.http(timeline+"?pageSize=101",expected=400)
        self.http(timeline,expected=401,authenticated=False)
        assert finished["status"] == 2 and finished["dischargeDate"]
        history, _ = self.http("/api/admissions/" + aid + "/history")
        assert [h["step"] for h in history] == [
            "CreateAdmission", "CreateMedicalRecord", "AssignDepartment", "CompleteDischarge"]
        page, _ = self.http("/api/admissions/search", {
            "filters": [{"col": "patientId", "type": "equal", "value": self.patient}]})
        assert page["totalCount"] == 1 and page["items"][0]["id"] == aid
        self.http("/api/admissions/search", {"filters": [
            {"col": "unknown", "type": "equal", "value": 1}]}, expected=400)
        self.http("/api/admissions/" + str(uuid.uuid4()) + "/history", expected=404)
        for resource, identifier in (("transfers", tid), ("discharges", did)):
            entries, _ = self.http("/api/" + resource + "/" + identifier + "/history")
            assert len(entries) == 3 and entries[-1]["toStatus"] == "Completed"
        later, _ = self.http("/api/admissions", {"patientId": self.patient}, expected=201)
        self.admissions.append(later["id"])
        draft = self.http("/api/admissions/search", {"filters":[
            {"col":"patientId","type":"equal","value":self.patient},
            {"col":"hasMedicalRecord","type":"equal","value":False}]})[0]
        assert draft["totalCount"] == 1 and draft["items"][0]["id"] == later["id"]
        self.sql("IF (SELECT COUNT(*) FROM dbo.ProcessHistories WHERE ProcessId='" +
                 str(uuid.UUID(aid)) + "' AND Step='CompleteDischarge') <> 1 THROW 50000,'History mismatch',1;")

    def test_audit(self):
        # Use a unique trace so a previous run cannot satisfy these assertions.
        def headers(trace):
            return {"traceparent": "00-" + trace + "-0123456789abcdef-01"}

        trace, denied, permissions = (uuid.uuid4().hex for _ in range(3))
        path = "/api/patients/" + str(uuid.UUID(self.patient))
        self.http(path, headers=headers(trace))
        self.http(path, headers=headers(denied), authenticated=False, expected=401)
        self.http("/api/admin/roles/Nurse/permissions", headers=headers(permissions))
        # The server may finish recording the audit after the response arrives.
        for attempt in range(20):
            try:
                self.sql(f"""
                    IF NOT EXISTS (SELECT 1 FROM dbo.AuditEntries
                        WHERE TraceId='{trace}' AND ActorId IS NOT NULL AND Result='200'
                        AND Targets='id={uuid.UUID(self.patient)}')
                        THROW 50001,'Missing patient access',1;
                    IF NOT EXISTS (SELECT 1 FROM dbo.AuditEntries
                        WHERE TraceId='{denied}' AND ActorId IS NULL AND Result='401')
                        THROW 50002,'Missing rejection',1;
                    IF NOT EXISTS (SELECT 1 FROM dbo.AuditEntries
                        WHERE TraceId='{permissions}' AND Operation='GET Permissions.Get' AND Result='200')
                        THROW 50003,'Missing permissions access',1;
                """)
                return
            except RuntimeError:
                if attempt == 19:
                    raise
                time.sleep(0.1)

    def test_identity_outage(self, identity):
        identity.terminate()
        identity.wait(timeout=10)
        self.http("/api/auth/login", {
            "email": self.identity_config["BootstrapAdmin:Email"],
            "password": self.identity_config["BootstrapAdmin:Password"]
        }, expected=503, authenticated=False)
        self.http("/api/patients/search", {}, expected=503)  # Account status cannot be verified during the outage.

    def cleanup(self):
        try:
            if self.admissions:
                ids = ",".join("'" + str(uuid.UUID(item)) + "'" for item in self.admissions)
                self.sql(
                    "DELETE FROM dbo.ProcessHistories WHERE ProcessId IN (" + ids + ") "
                    "OR ProcessId IN (SELECT Id FROM dbo.Transfers WHERE AdmissionId IN (" + ids + ")) "
                    "OR ProcessId IN (SELECT Id FROM dbo.Discharges WHERE AdmissionId IN (" + ids + ")); "
                    "DELETE FROM dbo.Transfers WHERE AdmissionId IN (" + ids + "); "
                    "DELETE FROM dbo.Discharges WHERE AdmissionId IN (" + ids + "); "
                    "DELETE FROM dbo.MedicalRecords WHERE AdmissionId IN (" + ids + "); "
                    "DELETE FROM dbo.Admissions WHERE Id IN (" + ids + ");")
            if self.patient:
                self.sql("DELETE FROM dbo.Patients WHERE Id='" + str(uuid.UUID(self.patient)) + "';")
        finally:
            for process in reversed(self.processes):
                if process.poll() is None:
                    process.terminate()
                    try:
                        process.wait(timeout=10)
                    except subprocess.TimeoutExpired:
                        process.kill()
                        process.wait()
            for log in self.logs:
                log.close()


def main():
    if not shutil.which("sqlcmd"):
        raise RuntimeError("Install SQL Server sqlcmd before running fixture verification.")
    for port in (7101, 7201):
        with socket.socket() as connection:
            if connection.connect_ex(("localhost", port)) == 0:
                raise RuntimeError("Stop both APIs before running the smoke checks.")
    smoke = Smoke()
    try:
        # Verify cleanup access before creating fixture data.
        smoke.sql("SELECT 1;")
        identity = smoke.start("IdentityService", 7101)
        smoke.start("PatientService", 7201)
        smoke.test_authentication()
        print("PASS test_authentication")
        smoke.test_cors()
        print("PASS test_cors")
        smoke.test_workflow_and_queries()
        print("PASS test_workflow_and_queries")
        smoke.test_tables()
        print("PASS test_tables")
        smoke.test_audit()
        print("PASS test_audit")
        smoke.test_identity_outage(identity)
        print("PASS test_identity_outage")
        print("HTTP assertions:", smoke.checks)
    finally:
        smoke.cleanup()
        print("Owned services stopped; fixture cleanup attempted.")


if __name__ == "__main__":
    main()
