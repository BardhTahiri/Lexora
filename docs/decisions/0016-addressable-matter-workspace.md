# Addressable matter workspace

The authenticated UI uses the existing hash routing convention for matter IDs and section names. Refreshing or sharing a link therefore requires a direct read by ID. A new Admin-only GET returns the existing matter summary projection and excludes archived rows. It reads one active matter without depending on list pagination, recent dashboard entries or browser storage.

Optional priority and sorting parameters extend register search so filtering applies to the whole data set before pagination. Existing query parameters, result fields, defaults and write rules are preserved. The database schema remains the same. The API accepts four explicit sort choices and uses the matter reference for stable ordering.
