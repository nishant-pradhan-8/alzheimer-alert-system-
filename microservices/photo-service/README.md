# photo-service

API Gateway → Lambda → S3

Lambda: `arn:aws:lambda:us-east-1:975050063483:function:photo-service`

## Console setup (once)

1. Lambda → Configuration → Environment variables:
   - `BUCKET_NAME` = your S3 bucket (same as `AWS__BucketName`)
   - `URL_EXPIRY_SECONDS` = `900`
2. Lambda execution role needs on that bucket:
   - `s3:PutObject`
   - `s3:GetObject`
   - `s3:DeleteObject`
3. Code → paste `handler.py` → Handler = `handler.lambda_handler` → Deploy.
4. API Gateway REST (Lambda proxy) methods all target this same function.
   For each method, **Use Lambda Proxy integration** must be checked:
   - `POST /photos`
   - `GET /photos/url`
   - `DELETE /photos`
5. Deploy API stage. Note invoke URL + API key.

## MVC app config

Set in `.env` (or Beanstalk env):

- `PhotoService__BaseUrl` = stage invoke URL (no trailing slash)
- `PhotoService__ApiKey` = API key (omit if the stage does not require one)

If `PhotoService__BaseUrl` is unset, MVC uses local `wwwroot/uploads`.

## Request shapes

**POST /photos** (JSON):

```json
{
  "category": "patients",
  "contentType": "image/jpeg",
  "fileName": "photo.jpg",
  "contentBase64": "<base64 bytes>"
}
```

Response: `{ "key": "patients/<uuid>.jpg" }`

**GET /photos/url?key=patients%2Fabc.jpg** → `{ "url": "<presigned>" }`

**DELETE /photos?key=patients%2Fabc.jpg** → `204`

Categories used by MVC today: `patients`, `sightings`, `reports`.
