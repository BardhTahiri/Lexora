# Intentional signature view

Opening an invitation performs metadata inspection only. The first successful public PDF download records ViewedAt. A mail scanner following a link therefore cannot mark the document Viewed through inspection. The download transaction locks the request and matter, checks expiry, revocation and archival, and records the timestamp before serving the original PDF bytes. Concurrent downloads preserve the first timestamp.

Viewed means Lexora provided the PDF in response to a download request. It cannot prove that a person read the PDF. A client may download before the mail worker records Sent. Status prioritizes Viewed while retaining SentAt independently.
