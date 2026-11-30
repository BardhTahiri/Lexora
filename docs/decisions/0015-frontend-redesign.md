# Frontend presentation and public landing page

The public root introduces Lexora. `/workspace` opens the existing authentication and workspace components; `/sign` retains the invitation flow. Existing root workspace hashes remain supported. Landing anchors also survive reloads. The landing page never requests private dashboard data.

The redesign uses near-black surfaces, mint actions, a consistent border and spacing system, readable forms, and local fonts. `visual.css` is the presentation layer over existing structural styles. Existing form handlers, labels, validation, query keys, API calls, authorization and signing transitions are retained. No backend changes belong to this redesign.

The landing preview is static explanatory HTML, with three selectable feature views. It makes no customer, performance or compliance claims. The primary action opens the working application. Skill motion assets are copied unchanged into `public/taste`; only the public landing loads their JavaScript. Existing reduced-motion rules continue to apply. Vendored scripts are excluded from project ESLint because they are maintained as upstream assets.

The design-taste skill dealt a triptych hero, stone/olive palette, Instrument Sans pairing and liquid-type moment. The implemented composition uses a document preview beside the headline, a dark green/mint palette for the requested futuristic direction, and the existing locally hosted Inter font to avoid external font requests. The liquid-type moment and hover layer use the supplied kit. The compact application screens retain their task layouts rather than adopting marketing-page screen heights. These are intentional departures from the skill's marketing template.
