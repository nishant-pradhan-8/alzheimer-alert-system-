"""
alert-service: API Gateway → Lambda → SNS

Routes (same Lambda):
  POST /subscriptions  body JSON: { "email": "..." }
  POST /alerts         body JSON: { "items": [ { "email", "subject", "message" } ] }
"""

from __future__ import annotations

import base64
import json
import os
import re
from typing import Any

import boto3
from botocore.exceptions import ClientError

EMAIL_RE = re.compile(r"^[^@\s]+@[^@\s]+\.[^@\s]+$")
MAX_SUBJECT = 100
MAX_MESSAGE = 4000
MAX_ITEMS = 50

sns = boto3.client("sns")


def _topic_arn() -> str:
    arn = os.environ.get("TOPIC_ARN", "").strip()
    if not arn:
        raise RuntimeError("TOPIC_ARN is not configured.")
    return arn


def _response(status: int, body: dict | None = None) -> dict:
    payload = "" if body is None else json.dumps(body)
    return {
        "statusCode": status,
        "headers": {"Content-Type": "application/json"},
        "body": payload,
    }


def _error(status: int, message: str) -> dict:
    return _response(status, {"error": message})


def _path_tail(event: dict) -> str:
    resource = (event.get("resource") or "").rstrip("/")
    if resource:
        return resource
    path = (event.get("path") or "").rstrip("/")
    if path.endswith("/subscriptions"):
        return "/subscriptions"
    if path.endswith("/alerts"):
        return "/alerts"
    return path


def _parse_json_body(event: dict) -> dict | None:
    try:
        raw = event.get("body") or "{}"
        if event.get("isBase64Encoded"):
            raw = base64.b64decode(raw).decode("utf-8")
        data = json.loads(raw)
        return data if isinstance(data, dict) else None
    except (ValueError, UnicodeDecodeError):
        return None


def _normalize_email(value: Any) -> str | None:
    if not isinstance(value, str):
        return None
    email = value.strip()
    if not email or not EMAIL_RE.match(email) or len(email) > 254:
        return None
    return email


def _list_email_subscriptions() -> list[dict]:
    topic = _topic_arn()
    found: list[dict] = []
    token: str | None = None
    while True:
        kwargs: dict[str, Any] = {"TopicArn": topic}
        if token:
            kwargs["NextToken"] = token
        page = sns.list_subscriptions_by_topic(**kwargs)
        for sub in page.get("Subscriptions") or []:
            if (sub.get("Protocol") or "").lower() == "email":
                found.append(sub)
        token = page.get("NextToken")
        if not token:
            break
    return found


def _find_subscription(email: str) -> dict | None:
    needle = email.lower()
    for sub in _list_email_subscriptions():
        endpoint = (sub.get("Endpoint") or "").strip().lower()
        if endpoint == needle:
            return sub
    return None


def _ensure_subscribed(email: str) -> tuple[str, str | None]:
    """Returns (status, subscription_arn_or_none). status: confirmed | pendingConfirmation."""
    existing = _find_subscription(email)
    if existing:
        arn = (existing.get("SubscriptionArn") or "").strip()
        if arn and arn != "PendingConfirmation":
            _ensure_recipient_filter(arn, email)
            return "confirmed", arn
        return "pendingConfirmation", None

    sns.subscribe(TopicArn=_topic_arn(), Protocol="email", Endpoint=email)
    return "pendingConfirmation", None


def _ensure_recipient_filter(subscription_arn: str, email: str) -> None:
    # SNS blocks Publish(TargetArn=email sub). Publish to the topic with a
    # per-subscription filter so only that address gets the message.
    # Unfiltered confirmed subs receive every topic publish — lock them down.
    sns.set_subscription_attributes(
        SubscriptionArn=subscription_arn,
        AttributeName="FilterPolicy",
        AttributeValue=json.dumps({"recipient": [email.lower()]}),
    )


def _lock_down_all_email_filters() -> None:
    """Caregivers confirm SNS at signup but may not be in this alert batch.
    Without a filter they get every volunteer Missing-person publish too."""
    for sub in _list_email_subscriptions():
        arn = (sub.get("SubscriptionArn") or "").strip()
        endpoint = (sub.get("Endpoint") or "").strip()
        if not endpoint or not arn or arn == "PendingConfirmation":
            continue
        _ensure_recipient_filter(arn, endpoint)


def _publish_to_email(email: str, subject: str, message: str, subscription_arn: str) -> None:
    _ensure_recipient_filter(subscription_arn, email)
    sns.publish(
        TopicArn=_topic_arn(),
        Subject=subject,
        Message=message,
        MessageAttributes={
            "recipient": {
                "DataType": "String",
                "StringValue": email.lower(),
            }
        },
    )


def _client_error_message(ex: ClientError) -> str:
    err = ex.response.get("Error") or {}
    code = err.get("Code") or "ClientError"
    return f"{code}"


def _handle_subscribe(event: dict) -> dict:
    data = _parse_json_body(event)
    if data is None:
        return _error(400, "Request body must be JSON.")

    email = _normalize_email(data.get("email"))
    if email is None:
        return _error(400, "A valid email is required.")

    try:
        status, arn = _ensure_subscribed(email)
        if status == "confirmed" and arn:
            _ensure_recipient_filter(arn, email)
    except ClientError as ex:
        return _error(502, f"Could not subscribe email ({_client_error_message(ex)}). Try again.")
    except RuntimeError as ex:
        return _error(500, str(ex))

    return _response(200, {"status": status})


def _handle_alerts(event: dict) -> dict:
    data = _parse_json_body(event)
    if data is None:
        return _error(400, "Request body must be JSON.")

    raw_items = data.get("items")
    if not isinstance(raw_items, list):
        return _error(400, "items must be an array.")
    if len(raw_items) == 0:
        return _response(200, {"sent": 0, "pendingConfirmation": 0})
    if len(raw_items) > MAX_ITEMS:
        return _error(400, f"At most {MAX_ITEMS} items per request.")

    sent = 0
    pending = 0

    try:
        # Before any publish: filter every confirmed sub (incl. caregivers not in items).
        _lock_down_all_email_filters()

        for raw in raw_items:
            if not isinstance(raw, dict):
                return _error(400, "Each item must be an object.")
            email = _normalize_email(raw.get("email"))
            subject = (raw.get("subject") or "").strip() if isinstance(raw.get("subject"), str) else ""
            message = (raw.get("message") or "").strip() if isinstance(raw.get("message"), str) else ""
            if email is None:
                return _error(400, "Each item needs a valid email.")
            if not subject or len(subject) > MAX_SUBJECT:
                return _error(400, f"Subject is required (max {MAX_SUBJECT} characters).")
            if not message or len(message) > MAX_MESSAGE:
                return _error(400, f"Message is required (max {MAX_MESSAGE} characters).")

            status, arn = _ensure_subscribed(email)
            if status == "confirmed" and arn:
                _publish_to_email(email, subject, message, arn)
                sent += 1
            else:
                pending += 1
    except ClientError as ex:
        return _error(502, f"Alert delivery failed ({_client_error_message(ex)}). Try again.")
    except RuntimeError as ex:
        return _error(500, str(ex))

    return _response(200, {"sent": sent, "pendingConfirmation": pending})


def lambda_handler(event: dict, context: Any) -> dict:
    method = (event.get("httpMethod") or "").upper()
    path = _path_tail(event)

    if method == "POST" and path.endswith("/subscriptions"):
        return _handle_subscribe(event)
    if method == "POST" and path.endswith("/alerts"):
        return _handle_alerts(event)

    return _error(404, "Not found.")


assert _normalize_email("a@b.com") == "a@b.com"
assert _normalize_email("bad") is None
assert _normalize_email(" a@b.com ") == "a@b.com"
