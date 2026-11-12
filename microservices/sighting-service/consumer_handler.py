"""
sighting-service consumer: SQS → Lambda → RDS MySQL

Inserts Sightings (Pending) + CaseUpdates timeline row into the same DB as MVC.
Requires pymysql in the deployment package.
"""

from __future__ import annotations

import json
import os
from datetime import datetime, timezone
from typing import Any

import pymysql

UNVERIFIED_PREFIX = "Unverified sighting reported near "


def _db_conn():
    # shortcut: 5s connect timeout so SG/VPC failures show in logs instead of Lambda timeout
    return pymysql.connect(
        host=os.environ["DB_HOST"],
        port=int(os.environ.get("DB_PORT", "3306")),
        user=os.environ["DB_USER"],
        password=os.environ["DB_PASSWORD"],
        database=os.environ["DB_NAME"],
        charset="utf8mb4",
        connect_timeout=5,
        autocommit=False,
        cursorclass=pymysql.cursors.Cursor,
    )


def _place_label(province: str, district: str, municipality: str, location: str | None) -> str:
    place = f"{municipality}, {district}, {province}"
    if location and location.strip():
        return f"{place} — {location.strip()}"
    return place


def _parse_seen_at(value: str) -> datetime:
    text = value.strip().replace("Z", "+00:00")
    dt = datetime.fromisoformat(text)
    if dt.tzinfo is None:
        return dt.replace(tzinfo=timezone.utc).replace(tzinfo=None)
    return dt.astimezone(timezone.utc).replace(tzinfo=None)


def process_message(body: dict) -> None:
    now = datetime.utcnow()
    seen_at = _parse_seen_at(body["seenAt"])
    place = _place_label(
        body["province"],
        body["district"],
        body["municipality"],
        body.get("location"),
    )
    created_by = body["createdBy"]
    reporter_id = body.get("reporterId")

    conn = _db_conn()
    try:
        with conn.cursor() as cur:
            cur.execute(
                """
                INSERT INTO Sightings (
                    CaseId, ReporterId, Province, District, Municipality, Location,
                    Description, PhotoUrl, SeenAt, Status, CreatedAt, UpdatedAt, CreatedBy, UpdatedBy
                ) VALUES (
                    %s, %s, %s, %s, %s, %s,
                    %s, %s, %s, %s, %s, %s, %s, %s
                )
                """,
                (
                    body["caseId"],
                    reporter_id,
                    body["province"],
                    body["district"],
                    body["municipality"],
                    body.get("location"),
                    body["description"],
                    body.get("photoUrl"),
                    seen_at,
                    "Pending",
                    now,
                    now,
                    created_by,
                    created_by,
                ),
            )
            cur.execute(
                """
                INSERT INTO CaseUpdates (CaseId, Message, CreatedBy, CreatedAt)
                VALUES (%s, %s, %s, %s)
                """,
                (body["caseId"], f"{UNVERIFIED_PREFIX}{place}.", created_by, now),
            )
        conn.commit()
    except Exception:
        conn.rollback()
        raise
    finally:
        conn.close()


def lambda_handler(event: dict, _context: Any) -> dict:
    failures: list[dict] = []
    for record in event.get("Records") or []:
        message_id = record.get("messageId", "")
        try:
            body = json.loads(record["body"])
            if not isinstance(body, dict):
                raise ValueError("body must be a JSON object")
            process_message(body)
        except Exception as ex:
            print(f"sighting consumer failed messageId={message_id}: {ex}")
            if message_id:
                failures.append({"itemIdentifier": message_id})
    # Partial batch failure reporting when enabled on the event source mapping
    return {"batchItemFailures": failures}
