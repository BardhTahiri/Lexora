---
name: lexora-security
description: Review authentication, authorization, token handling, file storage and privacy before merging or deploying.
---

# lexora-security

Threat-model admin and public boundaries. Use Identity, secure HttpOnly cookies, antiforgery, restricted CORS, rate limits; check authorization on all records and downloads. Generate 256-bit random tokens, store hashes, constant-time comparisons where relevant, no raw tokens in logs, URLs in analytics or referrer. If outbox needs raw link, encrypt payload with managed key, restrict access and purge after sending; do not expose via API. Validate PDF size and parse safely; reject malformed/encrypted unsupported files; private random storage keys, never trust filenames. Document malware scanning as limitation if absent. Check secrets and fictional data. Report findings by severity, fix and regression-test critical issues.
