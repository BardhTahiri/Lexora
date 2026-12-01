# 0021 Admin notifications and client activity

Persist client upload and client signature events in the same transaction as their source action. The unique event kind and source ID prevent duplicate notifications. The inbox exposes matter titles and event times to authenticated admins. It does not include recipient email, PDF content or access tokens.

The inbox has a shared read marker appropriate for Lexora's single firm workspace. The Activity tab uses the same records, including read events. Archived matters are filtered out of both views. Notification links open the relevant Requests or Signatures tab. Existing historical rows are not backfilled. The browser polls every 15 seconds while active and refreshes after a read. The pending actions dashboard is a separate slice.
