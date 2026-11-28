---
name: lexora-signing
description: Implement PDF versioning, signing, secure upload requests, review/corrections or email delivery.
---

# lexora-signing

Bind request to exact immutable version and action; validate status/expiry/revocation for every operation. Define explicit progress; distinguish provider accepted from delivered email. Avoid email-scanner state changes; track Viewed on intentional interaction. Require consent and signer name; generate output PDF on server and retain original. Use uniqueness/concurrency and idempotent completion; stage output and clean or reconcile orphan files on failure. Persist events and outbox atomically with business state; retry email with bounded retries and provider idempotency where supported. Correction creates a new version/submission and preserves history. Test expired/revoked/wrong-action tokens, replay, concurrent completion, storage and email failures.
