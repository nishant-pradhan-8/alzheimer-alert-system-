# sighting-service

API Gateway → producer Lambda → SQS → consumer Lambda → RDS MySQL

Submit only. Verify/reject stay in the MVC app.

## Console setup (once)

1. SQS → create standard queue (e.g. `sighting-ingest`). Copy Queue URL.
2. **Producer** Lambda (Python 3.11+):
   - Paste `producer_handler.py` → Handler = `producer_handler.lambda_handler`
   - Env: `QUEUE_URL` = that queue URL
   - Role needs `sqs:SendMessage` on the queue
3. **Consumer** Lambda (Python 3.11+):
   - Upload ready-made `sighting-service-worker.zip` (contains `lambda_function.py` + `pymysql`)
   - Or rebuild: `pip install -r requirements.txt -t dist && cp consumer_handler.py dist/lambda_function.py && (cd dist && zip -r ../sighting-service-worker.zip .)`
   - Handler = `lambda_function.lambda_handler` (same as your other Lambdas)
   - Do not paste this in the console editor alone — `pymysql` must be in the zip
   - Env (same RDS as Beanstalk):
     - `DB_HOST`, `DB_PORT` (3306), `DB_NAME`, `DB_USER`, `DB_PASSWORD`
   - Add SQS trigger on `sighting-ingest`
   - Role needs `sqs:ReceiveMessage`, `sqs:DeleteMessage`, `sqs:GetQueueAttributes`
   - Timeout: set Lambda timeout to **30 seconds** (default 3s is too low)
   - Network: Lambda must reach RDS. If Lambda is **not** in a VPC, RDS must be publicly accessible and its security group must allow inbound **3306** from `0.0.0.0/0` (or you put Lambda in the RDS VPC and allow that SG). A Mac IP-only SG rule will time out the worker.

4. API Gateway REST (same API as photo/alert). For `POST /sightings`:
   - Integration = **producer** Lambda
   - **Use Lambda Proxy integration** must be checked
5. Deploy API stage. Note invoke URL + API key.

## MVC app config

Set in `.env` (or Beanstalk env):

- `SightingService__BaseUrl` = stage invoke URL (no trailing slash)
- `SightingService__ApiKey` = API key (omit if the stage does not require one)

If `SightingService__BaseUrl` is unset, MVC inserts into MySQL directly (local/dev).

## Request shape

**POST /sightings** (JSON):

```json
{
  "caseId": 1,
  "reporterId": "user-guid-or-null",
  "province": "Bagmati",
  "district": "Kathmandu",
  "municipality": "Kathmandu",
  "location": "optional detail",
  "description": "...",
  "photoUrl": "sightings/uuid.jpg",
  "seenAt": "2026-11-12T10:00:00Z",
  "createdBy": "user-guid-or-anonymous"
}
```

Response: `202` `{ "messageId": "..." }`

Consumer writes `Sightings` (`Status = Pending`) and a matching `CaseUpdates` timeline row.
