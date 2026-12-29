from __future__ import annotations

import sys
from pathlib import Path

from flask import Flask

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "continuuuum_api"))

from employee_routes import register_employee_routes  # noqa: E402


def test_employee_get_put_roundtrip():
    app = Flask(__name__)
    register_employee_routes(app, lambda: None)
    client = app.test_client()
    put = client.put(
        "/api/civil/employees/hire-a",
        json={"employee": {"personaKey": "hire-a", "companyId": "parent_co", "roleId": "clerk", "peckingOrder": 18}},
    )
    assert put.status_code == 200
    got = client.get("/api/civil/employees/hire-a").get_json()["employee"]
    assert got["personaKey"] == "hire-a"
    assert got["companyId"] == "parent_co"
    listed = client.get("/api/civil/employees").get_json()["employees"]
    assert any(row["employeeId"] == "hire-a" for row in listed)
