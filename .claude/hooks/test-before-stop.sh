#!/usr/bin/env bash
# Stop hook: Claude may not finish with failing tests.
# Exit 0 = Claude may stop. Exit 2 = Claude sees stderr and keeps working.
input=$(cat)

# This is already the second try: let Claude stop, so it can never loop for ever.
if grep -Eq '"stop_hook_active"[[:space:]]*:[[:space:]]*true' <<<"$input"; then exit 0; fi

cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0

# Nothing changed in the code: no need to run the tests.
if [ -z "$(git status --porcelain -- src tests bench)" ]; then exit 0; fi

if ! output=$(dotnet test --nologo --verbosity quiet 2>&1); then
  {
    echo "dotnet test failed. Fix the cause, or tell the user plainly that the tests fail. Last lines:"
    tail -n 30 <<<"$output"
  } >&2
  exit 2
fi
