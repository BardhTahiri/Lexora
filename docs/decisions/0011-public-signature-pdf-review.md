# Public signature PDF review

Clients deliberately request the PDF from the public review page. The browser posts the token in a JSON body and starts an attachment download using a short lived object URL. It does not place the token in an attachment URL or embed the uploaded PDF in the signing page. Clients open the attachment in their PDF reader.

Inspection and PDF retrieval use the same token checks and IP limit. The database query resolves the request and its exact version together and filters out archived matters and expired or revoked requests. Inspection projects metadata. Download includes the stored PDF bytes, already bounded at upload.

Review leaves the request state unchanged. An already downloaded copy cannot be recalled after revocation. Viewed tracking, consent, signing and email delivery remain separate slices. No database migration is required.
