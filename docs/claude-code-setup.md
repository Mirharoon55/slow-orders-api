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
