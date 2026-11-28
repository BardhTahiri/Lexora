---
name: lexora-architecture
description: Design or review architecture, schema, API contracts, migrations and cross-layer changes.
---

# lexora-architecture

Keep Domain independent; Application owns use cases and ports; Infrastructure implements persistence/storage/email; API handles transport. Use EF transactions, constraints, UTC times and immutable versions. Design pagination and ProblemDetails errors; document Swagger contracts. Record tradeoffs in ADRs. Avoid generic repository wrappers over EF unless justified. Check migration on clean database and upgrade path.
