# The Claude Code setup in this repo

A small setup, written for this code. Each part has one job.

| Part | File | What it does |
|---|---|---|
| Project notes | `CLAUDE.md` | build and test commands, and the rules Claude cannot guess (for example: the slow methods are slow on purpose) |
| Permissions | `.claude/settings.json` | build and test run without a question; the first schema script and the raw benchmark file cannot be edited with the edit tools; no push |
| Hook | `.claude/hooks/test-before-stop.sh` | when code changed, Claude cannot finish while `dotnet test` fails. After one more try it may stop, so it never loops |
| Skill | `.claude/skills/fix-n-plus-one/` | the steps for an N+1 fix: prove it, test first, one query, same JSON |
| Review agent | `.claude/agents/query-reviewer.md` | reviews queries with read-only tools |

A rule in `CLAUDE.md` is advice: the model can miss it. A permission or a hook is run by Claude Code itself. So the important rules are in the second group.

Needs bash (Git Bash on Windows) and SQL Server LocalDB for the tests.

First use: start `claude` once in this folder and accept the trust question. Until then Claude Code ignores the `allow` list and asks before it builds or tests.

## Checked in real sessions

Claude Code 2.1.358 on Windows, 25 December 2026, in a fresh clone:

- Claude was asked to edit `001_schema.sql` with the edit tool: refused by the permission rule, file unchanged.
- The skill `fix-n-plus-one` and the agent `query-reviewer` were listed at the start of the session.
- Claude was asked to add a fault (`.Skip(1)` in `FastAsync`) and finish. The hook ran the tests, 3 of 10 failed, and Claude was sent back with the test output. It then removed the fault.
