# Document version history

Each Documents row represents one PDF version. RootId points to the first version and Version is a positive sequence number. Existing rows become their own root at version 1. This keeps existing document URLs valid and requires no file movement or content rewriting. A unique (RootId, Version) index prevents duplicate numbering; a composite foreign key keeps a family within its matter. This simple model avoids a second metadata table until the product needs independent document-level fields.

New-version uploads reuse the bounded PDF validation service. A transaction locks the active matter, reads the family's maximum version and inserts the next row. This serializes uploads and archival within the matter. Concurrent successful uploads create successive versions; neither overwrites the other. The cost is serializing all document writes within one matter. Identical uploads are allowed; lost-response retries can create extra versions.

The main list and filename search show latest versions only. History is paginated newest-first and includes saved names, times and private preview/download links. URLs always identify the exact version, including older URLs after an upload. Latest-version filenames may be renamed; historical names cannot be renamed through the API. Bytes, hashes and creation timestamps are never updated. Runtime database permissions permit only name updates.

Future signing requests must bind to a version ID, not resolve the latest file at signing time. This slice does not implement signing, rollback, version deletion or email. Existing limits remain: no antivirus or isolated parser process, and bounded PDFs are held in PostgreSQL. Migration downgrade preserves all rows but loses grouping, displaying each PDF separately.
