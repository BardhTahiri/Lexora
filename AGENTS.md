# Lexora repository instructions
Build a polished legal matter workspace for the Amanet take-home. Read docs/BRIEF.md and PLANS.md before implementation. The brief outranks optional enhancements.
- Use ASP.NET Core controllers, EF Core/PostgreSQL, React/TypeScript/Vite, Tailwind and accessible components. Modular monolith: API -> Application -> Domain; Infrastructure implements inner interfaces. Prefer feature folders, thin controllers and simple abstractions.
- For each task select relevant skills in .agents/skills; use lexora-delivery for multi-feature work. Explicitly read relevant SKILL.md if automatic discovery fails. Skills are instructions, not independent running agents.
- Inspect existing files; avoid unrelated changes, unnecessary dependencies, microservices, AI features and speculative abstractions. Record significant decisions in docs/decisions/.
- Never commit secrets, real client data, raw access tokens or sensitive logs. Do not use external signing platforms. Require authorization, validation, CSRF protection for cookie sessions, and private file access.
- Every feature must include appropriate tests, loading/error/empty states, accessible controls, and documented API contracts. Never claim tests passed unless executed. Report blockers and exact commands/results.
- Keep PLANS.md updated with completed work, next steps and known limitations. Work in small reviewable changes; do not deploy, push, merge or expose credentials without explicit approval. Stop at milestone boundaries for human review.
- Explain key design choices and failure modes in plain English so the candidate can defend the code.
