# 0020 Upload request email

Initial and correction requests may include an explicit recipient. The transaction that creates the request also stores the encrypted token and next delivery time. The existing SMTP configuration and worker serve both signing and upload emails. Upload messages use the configured public origin and carry no PDF or correction instructions.

PostgreSQL row locks coordinate delivery with concurrent workers, upload, revoke and archive. After SMTP accepts the invitation, one reminder is scheduled three days later if the link will still be valid. Failures retry up to three attempts per send. The encrypted payload is removed after the last send or terminal failure, on submission or revocation, or when the worker finds a due request is no longer valid. The SMTP server may accept mail before the database commits, so a crash in that window can cause a duplicate email.

Keep the existing ASP.NET data protection key directory persistent across deployments so the worker can decrypt pending requests. On hosted environments set `SignatureEmail__PublicOrigin` to the public HTTPS origin. Manual sharing remains available when SMTP is disabled.
