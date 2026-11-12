"""
photo-service: API Gateway → Lambda → S3

Routes (same Lambda):
  POST   /photos          body JSON: category, contentType, fileName, contentBase64
  GET    /photos/url?key= returns { "url": "<presigned>" }
  DELETE /photos?key=     deletes object
"""

from __future__ import annotations

import base64
import json
import os
import re
import uuid
from typing import Any

import boto3
from botocore.exceptions import ClientError

URL_EXPIRY_SECONDS = int(os.environ.get("URL_EXPIRY_SECONDS", "900"))
MAX_BYTES = 2 * 1024 * 1024
ALLOWED_EXTENSIONS = {".jpg", ".jpeg", ".png", ".webp"}
ALLOWED_CONTENT_TYPES = {"image/jpeg", "image/png", "image/webp"}
CATEGORY_RE = re.compile(r"^[a-z0-9]+$")
# category/file only — matches LocalFileStorage.NormalizeKey
KEY_RE = re.compile(r"^[a-z0-9]+/[A-Za-z0-9._-]+$")

s3 = boto3.client("s3")


def _bucket() -> str:
    name = os.environ.get("BUCKET_NAME", "").strip()
    if not name:
        raise RuntimeError("BUCKET_NAME is not configured.")
    return name


def _response(status: int, body: dict | None = None) -> dict:
    payload = "" if body is None else json.dumps(body)
    return {
        "statusCode": status,
        "headers": {"Content-Type": "application/json"},
        "body": payload,
    }


def _error(status: int, message: str) -> dict:
    return _response(status, {"error": message})


def _query(event: dict, name: str) -> str | None:
    params = event.get("queryStringParameters") or {}
    value = params.get(name)
    return value if value else None


def _normalize_key(stored: str | None) -> str | None:
    if not stored or "://" in stored or stored.startswith("/") or ".." in stored or "?" in stored:
        return None
    if stored.count("/") != 1 or not KEY_RE.match(stored):
        return None
    return stored


def _validate_upload(length: int, content_type: str | None, file_name: str | None) -> str | None:
    if length <= 0:
        return "Choose a photo file to upload."
    if length > MAX_BYTES:
        return "Photo must be 2 MB or smaller."
    ext = os.path.splitext(file_name or "")[1].lower()
    if ext not in ALLOWED_EXTENSIONS:
        return "Photo must be a JPG, PNG, or WebP image."
    if not content_type or content_type.lower() not in ALLOWED_CONTENT_TYPES:
        return "Photo must be a JPG, PNG, or WebP image."
    return None


def _path_tail(event: dict) -> str:
    # Prefer resource template (/photos, /photos/url); fall back to request path.
    resource = (event.get("resource") or "").rstrip("/")
    if resource:
        return resource
    path = (event.get("path") or "").rstrip("/")
    if path.endswith("/photos/url"):
        return "/photos/url"
    if path.endswith("/photos"):
        return "/photos"
    return path


def _handle_upload(event: dict) -> dict:
    try:
        raw = event.get("body") or "{}"
        if event.get("isBase64Encoded"):
            raw = base64.b64decode(raw).decode("utf-8")
        data = json.loads(raw)
    except (ValueError, UnicodeDecodeError):
        return _error(400, "Request body must be JSON.")

    category = (data.get("category") or "").strip()
    content_type = (data.get("contentType") or "").strip()
    file_name = (data.get("fileName") or "").strip()
    content_b64 = data.get("contentBase64") or ""

    if not CATEGORY_RE.match(category):
        return _error(400, "Invalid upload category.")

    try:
        file_bytes = base64.b64decode(content_b64, validate=True)
    except Exception:
        return _error(400, "Choose a photo file to upload.")

    err = _validate_upload(len(file_bytes), content_type, file_name)
    if err:
        return _error(400, err)

    ext = os.path.splitext(file_name)[1].lower()
    if ext == ".jpeg":
        ext = ".jpg"
    key = f"{category}/{uuid.uuid4().hex}{ext}"

    try:
        s3.put_object(
            Bucket=_bucket(),
            Key=key,
            Body=file_bytes,
            ContentType=content_type,
        )
    except ClientError:
        return _error(502, "Photo upload failed. Try again.")

    return _response(200, {"key": key})


def _handle_url(event: dict) -> dict:
    key = _normalize_key(_query(event, "key"))
    if key is None:
        return _error(400, "Invalid photo key.")

    try:
        url = s3.generate_presigned_url(
            "get_object",
            Params={"Bucket": _bucket(), "Key": key},
            ExpiresIn=URL_EXPIRY_SECONDS,
        )
    except ClientError:
        return _error(502, "Could not create photo URL.")

    return _response(200, {"url": url})


def _handle_delete(event: dict) -> dict:
    key = _normalize_key(_query(event, "key"))
    if key is None:
        return _error(400, "Invalid photo key.")

    try:
        s3.delete_object(Bucket=_bucket(), Key=key)
    except ClientError:
        return _error(502, "Photo delete failed. Try again.")

    return _response(204)


def lambda_handler(event: dict, context: Any) -> dict:
    method = (event.get("httpMethod") or "").upper()
    path = _path_tail(event)

    if method == "POST" and path.endswith("/photos") and not path.endswith("/photos/url"):
        return _handle_upload(event)
    if method == "GET" and path.endswith("/photos/url"):
        return _handle_url(event)
    if method == "DELETE" and path.endswith("/photos") and not path.endswith("/photos/url"):
        return _handle_delete(event)

    return _error(404, "Not found.")


# Self-check: validation mirrors MVC LocalFileStorage rules.
assert _validate_upload(1, "image/gif", "x.gif") is not None
assert _validate_upload(3_000_000, "image/jpeg", "x.jpg") is not None
assert _validate_upload(100, "image/jpeg", "x.jpg") is None
assert _normalize_key("patients/abc.jpg") == "patients/abc.jpg"
assert _normalize_key("/uploads/patients/abc.jpg") is None
assert _normalize_key("https://bucket/patients/abc.jpg") is None
