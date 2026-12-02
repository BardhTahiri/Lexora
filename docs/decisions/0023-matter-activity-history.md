# 0023 Matter activity history

Matter activity records the dated results of key document, review, task and signing operations. Each event commits in the same transaction as its source change. No-op task updates, renames and repeated revocations produce no new events. The Admin inbox continues to focus on client responses and completed client signatures.

The migration copies existing client notification events and their dates into the new timeline. Earlier staff actions have no historical audit record. Subsequent supported events appear as they occur. Entries contain event type, date and an optional document, request or task label. They contain no tokens, signer credentials, document contents or correction instructions.
