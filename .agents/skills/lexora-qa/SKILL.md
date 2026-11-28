---
name: lexora-qa
description: Create or run unit, integration and end-to-end tests; review defects and release readiness.
---

# lexora-qa

Map tests to mandatory brief. Test auth, CRUD persistence, versions, signing status, duplicate/concurrent signing, link expiry/revocation/action isolation, uploads and corrections, notifications, email/storage failure. Use real PostgreSQL integration tests where feasible; no mocks for concurrency guarantees. Playwright: admin creates matter; invite via local email then client signs and admin downloads; client upload and correction loop; admin signing. Verify output PDF opens and hashes match. Run actual checks and report commands, failures and untested paths.
