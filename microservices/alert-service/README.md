# alert-service

API Gateway → Lambda → SNS

## Console setup (once)

1. SNS → create topic (e.g. `alzheimer-case-alerts`). Copy Topic ARN.
2. Lambda → Configuration → Environment variables:
   - `TOPIC_ARN` = that topic ARN
3. Lambda execution role needs on that topic (and its subscriptions):
   - `sns:Publish`
   - `sns:Subscribe`
   - `sns:ListSubscriptionsByTopic`
   - `sns:SetSubscriptionAttributes`
4. Code → paste `handler.py` → Handler = `handler.lambda_handler` → Deploy.

SNS does not allow `Publish` directly to an email subscription ARN. This handler publishes to the topic and sets a per-email `FilterPolicy` so only that address receives the message.
5. API Gateway REST (Lambda proxy) methods all target this same function.
   For each method, **Use Lambda Proxy integration** must be checked:
   - `POST /subscriptions`
   - `POST /alerts`
6. Deploy API stage. Note invoke URL + API key.

SNS email: first subscribe sends an AWS confirmation link. Recipients must click it once before alerts arrive. MVC calls `/subscriptions` on Caregiver/Volunteer register; `/alerts` also subscribes as a fallback.

## MVC app config

Set in `.env` (or Beanstalk env):

- `AlertService__BaseUrl` = stage invoke URL (no trailing slash)
- `AlertService__ApiKey` = API key (omit if the stage does not require one)

If `AlertService__BaseUrl` is unset, MVC no-ops (logs only).

## Request shapes

**POST /subscriptions** (JSON):

```json
{ "email": "volunteer@example.com" }
```

Response: `{ "status": "pendingConfirmation" }` or `{ "status": "confirmed" }`

**POST /alerts** (JSON):

```json
{
  "items": [
    {
      "email": "volunteer@example.com",
      "subject": "Missing person alert — Kathmandu",
      "message": "..."
    }
  ]
}
```

Response: `{ "sent": 1, "pendingConfirmation": 0 }`
