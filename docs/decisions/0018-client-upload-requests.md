# 0018 Client upload requests

A request identifies one active matter and accepts one PDF within seven days. The 256-bit upload token is stored as a SHA-256 hash in a separate table from signing tokens. Creation returns the raw token once so the Admin can share it privately. The public page sends it in a POST body, and inspecting the link leaves the request unchanged.

The API validates the PDF using the existing document rules. A database transaction locks the matter, rechecks expiry and revocation, creates the document and consumes the request. This serializes redemption with another upload, revocation and archiving. The composite foreign key ensures a submitted PDF belongs to the request's matter. The existing Admin document and signing routes then work with the received PDF.

The first release uses manual link sharing. Automated email, review decisions and correction requests are separate slices. A lost upload response can leave the client with an unavailable link after a successful write. The Admin can confirm receipt from the Requests tab.
