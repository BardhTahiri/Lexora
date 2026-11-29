# Signature token and delivery staging

Each newly prepared signature request gets 32 random bytes. Application stores only its SHA-256 hash on the request; Infrastructure encrypts the raw token with ASP.NET Data Protection into a one-row email outbox in the same transaction. The admin API never returns either value. A unique hash index and one-outbox-row-per-request constraint protect against accidental duplication. Existing prepared requests migrate with null hashes and no outbox item; they cannot receive a link without an explicit later reissue flow.

The outbox is staging only. No email worker sends it and no public route accepts it yet. The next slice must build a link with the intended action, decrypt only for sending, clear the encrypted payload after delivery, and verify token hash, action, expiry and revocation on every public operation. The Data Protection key ring must persist across restarts; Compose already mounts its key volume. Loss of that key ring makes staged tokens unrecoverable and requires reissue. The outbox contains private data and has INSERT-only runtime permission; a future sender needs a separate restricted read/update role.

This keeps the model small: `SignatureRequest` holds the exact document version, recipient, expiry, revocation and token hash; `EmailOutbox` holds the encrypted delivery payload. No client account is created.
