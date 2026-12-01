# 0019 Upload submission review

Admins review a submitted request once. Accepting records a UTC review time. Requesting a correction records the decision and creates a fresh upload request in the same transaction. The matter row lock serializes reviews with uploads and archiving. A composite foreign key and a unique index restrict each correction to one parent in the same matter.

The correction uses the existing single-use upload flow. The client sees the requested changes and uploads a separate PDF. The original submission and its signed or unsigned PDF records stay available. Each replacement can itself be accepted or corrected. Links are shared manually. If a correction link expires, is revoked, or is lost before sharing, the Admin can create a new standalone request. Automated delivery and linked reissue are outside this slice.
