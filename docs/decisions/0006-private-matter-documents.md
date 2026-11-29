# Private matter PDFs

## Filename organization follow-up

Admins can rename a document within its matter. Only Name is mutable; bytes, hash, ID and creation time remain unchanged. The runtime role receives UPDATE permission only on Name. A parent row lock serializes renaming with archival, and concurrent renames use the last committed value. Search and download names reflect the saved filename. This provides simple organization within matters; folders and moving documents between matters are outside this slice.

Each upload creates a new document with a random ID, original bytes, SHA-256 and server UTC creation time. The Application service validates names and bounds reads to 5 MiB; Infrastructure parses PDFs with PDFsharp and persists them. Controllers handle HTTP only. Existing SuccessfulResponse/ErrorResponse classes remain the service contract.

For this bounded demo, PostgreSQL bytea keeps bytes and metadata in one transaction. This avoids orphan files and separate storage recovery. It increases database and backup size; larger workloads should move bytes to private object storage. The existing files volume is not used by this slice.

Uploads lock the active parent matter before insertion, serializing with archive. Runtime database access permits only SELECT/INSERT on documents. No API overwrites or deletes originals. Lists fetch metadata only, in 25-item pages. Every read checks the Admin session and active parent matter; uploads additionally require CSRF. Download responses disable caching. Preview opens the browser's PDF viewer in a new tab with sandbox CSP; browser support varies, so download remains available.

Only parseable, unencrypted PDFs with 1–200 pages are accepted. Parsing is not malware scanning or sanitization. No antivirus, isolated parsing worker, total storage quota or request idempotency is included. Retrying a lost-response upload can create duplicates. Parsing occurs in the API process; hostile decompression/CPU workloads require further hardening before accepting public uploads. Source bytes remain unchanged. Version grouping, document search/organization and signing follow in separate slices.

PDFsharp 6.2.4 is pinned with System.Security.Cryptography.Pkcs 10.0.15 to avoid its older vulnerable transitive cryptography dependency.

## Filename search follow-up

Document listings now support bounded, case-insensitive filename search. Application validates and normalizes the search; Infrastructure escapes PostgreSQL LIKE metacharacters and filters before pagination. Matter scoping and archive checks remain unchanged. The UI resets pages when the query changes and clears filters after upload so the new file is visible. No schema or original-byte changes are needed. A larger collection may justify a search index; the current substring query is appropriate for the demo scale. PDF text indexing, folders and version grouping are separate work.
