# AI usage log (บันทึกการใช้ AI)

> Summary: _to be written at the end of the project._

| # | Date & time | Part of the project | AI used (tool, agent role) | What we asked for | What it produced (files) | How it was verified (build, tests, .http run, review) | Problems found (e.g. hallucinated API, wrong rule) and fixes | Team check (who reviewed, what they changed) |
|---|---|---|---|---|---|---|---|---|
| 1 | 30 Oct 2026, revised 2 Dec 2026 | Project plan and kickoff prompt | Claude (claude.ai chat) | Draft a project plan and a Claude Code prompt (incl. agent roles) from the assignment text and the course brief PDF | `PROMPT.md` | Read by the team before use | — | ⬜ team to fill |
| 2 | 2 Dec 2026, 22:30 | Phase 0: project setup | Claude Code desktop app (Opus 5.5), lead session | Check toolchain and repo, create folders, `.gitignore`, the 8 agent files, `.claude/settings.json`, `CLAUDE.md`, README, this log, `progress.md`; look up package versions | `.gitignore`, `.claude/agents/*.md`, `.claude/settings.json`, `CLAUDE.md`, `README.md`, `docs/ai-usage-log.md`, `docs/progress.md`, folder skeleton | Agent files extracted from PROMPT.md by script (verbatim); versions read from the NuGet and npm registries, not guessed | Newest NuGet versions are 11.x (.NET 11); pinned the 10.x line instead to match .NET 10 LTS. Docker not installed, which is fine because the team chose local PostgreSQL; Testcontainers API tests will be skipped unless Docker is added | ⬜ team to fill |
