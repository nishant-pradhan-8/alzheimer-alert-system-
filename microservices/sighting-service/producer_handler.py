"""
sighting-service producer: API Gateway → Lambda → SQS

Route:
  POST /sightings  body JSON → enqueue → 202 { "messageId": "..." }
"""

from __future__ import annotations

import base64
import json
import os
from typing import Any

import boto3

MAX_DESCRIPTION = 2000
MAX_PLACE = 100
MAX_LOCATION = 300
MAX_PHOTO = 500
MAX_ACTOR = 450

_sqs = None


def _sqs_client():
    global _sqs
    if _sqs is None:
        _sqs = boto3.client("sqs")
    return _sqs


def _queue_url() -> str:
    url = os.environ.get("QUEUE_URL", "").strip()
    if not url:
        raise RuntimeError("QUEUE_URL is not configured.")
    return url


def _response(status: int, body: dict | None = None) -> dict:
    payload = "" if body is None else json.dumps(body)
    return {
        "statusCode": status,
        "headers": {"Content-Type": "application/json"},
        "body": payload,
    }


def _error(status: int, message: str) -> dict:
    return _response(status, {"error": message})


def _parse_json_body(event: dict) -> dict | None:
    try:
        raw = event.get("body") or "{}"
        if event.get("isBase64Encoded"):
            raw = base64.b64decode(raw).decode("utf-8")
        data = json.loads(raw)
        return data if isinstance(data, dict) else None
    except (ValueError, UnicodeDecodeError):
        return None


def _str_field(data: dict, name: str, max_len: int, required: bool = True) -> str | None:
    value = data.get(name)
    if value is None:
        return None if required else ""
    if not isinstance(value, str):
        return None
    text = value.strip()
    if required and not text:
        return None
    if len(text) > max_len:
        return None
    return text


def validate_payload(data: dict) -> tuple[dict | None, str | None]:
    """Returns (normalized_payload, error_message)."""
    case_id = data.get("caseId")
    if not isinstance(case_id, int) or case_id <= 0:
        return None, "caseId must be a positive integer."

    description = _str_field(data, "description", MAX_DESCRIPTION)
    if description is None:
        return None, "description is required."

    province = _str_field(data, "province", MAX_PLACE)
    district = _str_field(data, "district", MAX_PLACE)
    municipality = _str_field(data, "municipality", MAX_PLACE)
    if province is None or district is None or municipality is None:
        return None, "province, district, and municipality are required."

    seen_at = _str_field(data, "seenAt", 40)
    if seen_at is None:
        return None, "seenAt is required (ISO-8601)."

    created_by = _str_field(data, "createdBy", MAX_ACTOR)
    if created_by is None:
        return None, "createdBy is required."

    location = _str_field(data, "location", MAX_LOCATION, required=False)
    if location is None:
        return None, "location is invalid."

    photo_url = data.get("photoUrl")
    if photo_url is None or photo_url == "":
        photo_norm: str | None = None
    elif isinstance(photo_url, str) and 0 < len(photo_url.strip()) <= MAX_PHOTO:
        photo_norm = photo_url.strip()
    else:
        return None, "photoUrl is invalid."

    reporter_id = data.get("reporterId")
    if reporter_id is None or reporter_id == "":
        reporter_norm: str | None = None
    elif isinstance(reporter_id, str) and 0 < len(reporter_id.strip()) <= MAX_ACTOR:
        reporter_norm = reporter_id.strip()
    else:
        return None, "reporterId is invalid."

    return {
        "caseId": case_id,
        "reporterId": reporter_norm,
        "province": province,
        "district": district,
        "municipality": municipality,
        "location": location or None,
        "description": description,
        "photoUrl": photo_norm,
        "seenAt": seen_at,
        "createdBy": created_by,
    }, None


assert validate_payload({"caseId": 1})[0] is None
assert validate_payload(
    {
        "caseId": 1,
        "description": "Near the park",
        "province": "Bagmati",
        "district": "Kathmandu",
        "municipality": "Kathmandu",
        "seenAt": "2026-11-12T10:00:00Z",
        "createdBy": "user-1",
    }
)[0] is not None


def lambda_handler(event: dict, _context: Any) -> dict:
    method = (event.get("httpMethod") or "").upper()
    if method != "POST":
        return _error(405, "Method not allowed.")

    data = _parse_json_body(event)
    if data is None:
        return _error(400, "Request body must be JSON.")

    payload, err = validate_payload(data)
    if err or payload is None:
        return _error(400, err or "Invalid payload.")

    result = _sqs_client().send_message(QueueUrl=_queue_url(), MessageBody=json.dumps(payload))
    return _response(202, {"messageId": result["MessageId"]})
