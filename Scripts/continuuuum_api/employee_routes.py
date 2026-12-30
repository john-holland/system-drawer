"""HR employee Continuuuum routes."""

from __future__ import annotations

from typing import Any, Callable

from flask import Flask, jsonify, request

GetConn = Callable[[], Any]

_EMPLOYEES: dict[str, dict[str, Any]] = {}


def register_employee_routes(app: Flask, get_conn: GetConn) -> None:
    @app.route("/api/civil/employees", methods=["GET"])
    def api_employees_list():
        return jsonify({"employees": list(_EMPLOYEES.values())})

    @app.route("/api/civil/employees/<employee_id>", methods=["GET", "PUT"])
    def api_employee(employee_id: str):
        if request.method == "GET":
            row = _EMPLOYEES.get(employee_id)
            if not row:
                return jsonify({"error": "not_found", "employeeId": employee_id}), 404
            return jsonify({"employee": row})
        body = request.get_json(silent=True) or {}
        employee = body.get("employee") or body
        row = {
            "employeeId": employee_id,
            "personaKey": employee.get("personaKey") or employee_id,
            "hiringManagerKey": employee.get("hiringManagerKey") or "",
            "hrOfficeId": employee.get("hrOfficeId") or "",
            "companyId": employee.get("companyId") or "",
            "peckingOrder": int(employee.get("peckingOrder") or 20),
            "scheduleCron": employee.get("scheduleCron") or "",
            "roleId": employee.get("roleId") or "",
            "healthApprovalId": employee.get("healthApprovalId") or "",
            "dentalApprovalId": employee.get("dentalApprovalId") or "",
            "conversationHistory": employee.get("conversationHistory") or [],
        }
        _EMPLOYEES[employee_id] = row
        return jsonify({"employee": row})
