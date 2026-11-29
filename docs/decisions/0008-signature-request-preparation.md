# Signature request preparation

This slice implements Admin-only preparation and revocation. A request stores the signer name/email, the exact immutable PDF version ID, UTC creation/expiry and optional revocation time. A composite foreign key guarantees that the PDF belongs to the selected matter. Uploading a newer version never changes an existing request's target.

Application validates recipient details and sets a seven-day lifetime. Status is derived as Revoked, Expired or Prepared using server UTC. There is no Sent status because delivery is not implemented. Request histories show the latest 25 entries per PDF version and label that limit. Recipient fields cannot be edited after preparation; revoke and prepare another request instead.

Creation and revocation lock the active matter inside a transaction. Creation rejects an existing unrevoked, unexpired request for the same version. This serializes competing requests with each other and archival. Revocation is idempotent and retains the first timestamp. This concurrency guarantee relies on all application writes using this store; there is no partial database uniqueness constraint involving the current clock. All routes require the Admin policy; writes require CSRF. Runtime permissions permit SELECT/INSERT and only RevokedAt updates.

No client link or token is generated in this slice. The next delivery slice must generate a 256-bit random action-scoped token, persist its hash, encrypt any raw delivery payload, and enqueue email atomically. It must recheck expiry/revocation/version on public operations and use an explicit sent/delivery state. Signing completion later needs its own database uniqueness guarantee for one signer per version. This preparation feature alone does not complete secure-link or signing requirements.

Limits: fixed seven-day expiry starts at preparation; no sending, resend, public signing portal, signed PDF generation or notifications yet. Revoked and expired requests are retained. Email syntax validation does not verify mailbox ownership.
