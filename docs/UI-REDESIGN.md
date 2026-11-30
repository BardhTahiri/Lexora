# Authenticated workspace redesign

Software for legal operations. Keep Lexora's emerald identity, Inter typography and Lucide icons. Apply the design-taste guidance on clear hierarchy, aligned edges, real content and restrained motion. The authenticated workflow calls for compact pages rather than marketing heroes or full-screen sections.

## Audit and plan

- The overview emphasizes large summary cards and a decorative banner. Replace them with an aligned heading and short metric rail above the existing matter and deadline lists.
- The client form permanently displaces the directory. Move creation and editing to dialogs and give the directory a search toolbar, aligned rows and explicit matter actions.
- The register uses a stacked form and omits useful fields that are already returned. Show client, status, priority, opening date and deadline in adaptive rows. Filter and sort the whole register before pagination.
- The existing matter modal combines editing, archive confirmation, documents, tasks and notes in a single narrow scroll area. Use an addressable matter page and sections for implemented features. Keep destructive actions behind confirmation.
- Document actions repeat long filenames and compete for space. Add a compact file list, browse/drop upload and a version panel. Keep signatures attached to the exact PDF version.
- Screenshots referenced in the request were unavailable. Use the running demo and captures under `docs/ui-review/` for comparison.

## Data and interaction boundaries

Add one authenticated read-by-ID route for direct matter links. Reuse the active-matter projection and keep archived records out. Extend existing search with optional priority and sort parameters, preserving existing defaults. No schema change. The interface uses the existing session, write endpoints and PDF validation. Overview shows recent notes and outstanding tasks from their existing first pages, with links to the complete sections. Global activity, document requests and Admin signing remain in PLANS.md.

Use compact semantic tables, visible labels, native-dialog focus handling, consistent empty/loading/error states, and reduced motion. Check 1440, 1280, 768 and 390 pixels against the running app. Exercise real writes with fictional records.

## Implementation

- `workspace.css` scopes emerald surface, text, border, spacing, type, focus and motion tokens to authenticated pages. The public landing, sign-in and public signing retain their styles.
- `WorkspaceUI.tsx` contains page headers, tables, search and select controls, pagination, badges, feedback, toasts, dialogs and contextual actions. Native controls retain keyboard behavior. The table keeps column headings for assistive technology when register rows reflow on small screens.
- `/workspace#matter/{id}` and its section links can be opened directly. Edit and archive use their existing endpoints. Archived matters show a clear unavailable state. Notes are described as notes, since the application does not yet have an activity log.
- Document versions are in a drawer. The Signatures section uses the same document and version queries, so an invitation targets the user's selected PDF version. Drop and browse feed the same upload path and show a pending state. The current fetch upload API does not expose byte progress. Document rows show known metadata without inventing a document-wide signing state.
- Client rows show the only client fields currently available, ID and name, using the ID internally. The directory offers a direct Create matter action and the register offers client selection. Both call the same create endpoint.

## Files in this redesign

| Area | Files |
| --- | --- |
| Shared UI and routes | `frontend/src/workspace.css`, `components/WorkspaceUI.tsx`, `dashboard/Workspace.tsx`, `dashboard/Overview.tsx`, `main.tsx`, `api.ts` |
| Clients and matters | `clients/Clients.tsx`, `matters/MatterRegister.tsx`, `matters/MatterWorkspace.tsx`, `matters/OpenMatter.tsx`. Removed `dashboard/MatterDetail.tsx`. |
| Matter sections | `matters/MatterDocuments.tsx`, `matters/PdfUpload.tsx`, `matters/DocumentVersions.tsx`, `matters/SignatureRequests.tsx`, `matters/MatterTasks.tsx`, `matters/MatterNotes.tsx` |
| Matter reads | `MattersController.cs`, `IMatterService.cs`, `IMatterStore.cs`, `MatterService.cs`, `MatterSearch.cs`, `MatterStore.cs`, `ResponseConvention.cs` |
| Tests and documentation | `frontend/e2e/workspace.spec.ts`, `tests/Lexora.Tests/WorkspaceTests.cs`, `docs/API.md`, `docs/decisions/0016-addressable-matter-workspace.md`, `docs/ui-review/`, `PLANS.md` |

Frontend component paths in the table are relative to `frontend/src/`. The previous landing-page changes and existing skill files were already present when this work began.

## Verification and review

- `npm run typecheck`, `npm run lint`, `npm run build` and `npm test` passed, including all four frontend unit tests. `dotnet build Lexora.slnx -c Release --no-restore -m:1` passed without warnings. `dotnet test Lexora.slnx -c Release --no-restore -m:1` passed all 40 tests with `LEXORA_TEST_CONNECTION` pointing to temporary PostgreSQL 17.
- `npm run test:e2e` passed all 26 tests with the rebuilt application on loopback and local Mailpit. The suite exercises real create, edit, filter, archive, PDF upload and version operations. A focused repeat of the visual test passed with a unique filename fixture.
- The four-width browser audit walked eight authenticated views with reduced motion enabled, checked for horizontal overflow and ran axe. Checked console errors after authentication, because the initial anonymous session probe intentionally returns 401. Escape restored focus to the New matter trigger. The keyboard-accessible browse action remains available alongside drag-and-drop.
- [Before and after screenshots](ui-review/README.md) show desktop and phone layouts. Visual inspection found cramped file names, stacked directory actions and wrapping matter navigation on phone. The subsequent captures show the revised layout.
- The Playwright skill's standalone CLI was unavailable in the local npm cache. Verification used the checked-in Playwright runner. The design-taste marketing gate expects a public hero and full-screen sections, so it was not applied to these authenticated screens. Used its hierarchy, local assets and visual inspection guidance within the operational application.
- Reviewed with Web Design Guidelines and Lexora Review. Verified visible focus, labeled actions, semantic lists and tables, route reloads, reduced motion, server-side validation and authenticated access. Axe checks are automated coverage and do not establish complete WCAG conformance.
