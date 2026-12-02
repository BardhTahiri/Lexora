# 0022 Pending actions on the practice overview

The dashboard derives pending work from current upload, review, signature and task records. The query runs inside the existing dashboard read transaction, so counts and previews share one PostgreSQL snapshot. The service captures one UTC timestamp for expiry and due date calculations.

Pending actions cover active matters and show five items per group with the full count. Links open the relevant matter section, where staff carry out the work. Actions leave the dashboard when their underlying state changes. Notification read markers do not participate in this calculation.

The design reuses the existing dashboard endpoint and schema. It adds no work queue or background job.
