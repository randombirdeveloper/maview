---
name: git-workflow
description: Mandatory commit workflow and MEMORY.md maintenance for RemoteDesk. Use after every change to stage, verify, update MEMORY.md, and commit, and when setting up hooks, branches, or commit messages.
---

# Git Workflow and MEMORY.md Discipline

Two rules are absolute:

1. Every change ends with a commit.
2. `MEMORY.md` is read before every task and updated in the commit of every change.

## 1. Why MEMORY.md exists

- Agents never rescan the whole repository. The Module Map tells them where to look.
- Decisions, conventions, and open issues survive between sessions.
- Token and context limits are saved because only relevant files are opened.

An agent that skips `MEMORY.md` is violating the contract in `AGENT.md`.

## 2. Reading protocol

At the start of every task:
1. Open `MEMORY.md`.
2. Check Open Tasks and Known Issues for related work.
3. Use the Module Map to pick files.
4. Open only those files.

## 3. Update protocol

After the code and tests are done, before committing:

| Section | Update when |
|---|---|
| Project State | Phase, last commit, last updated date change |
| Module Map | A module, contract, or status changes |
| Architecture Decisions | A significant choice is made. Add `ADR-NNN` |
| Conventions Learned | A non-obvious rule is discovered |
| Open Tasks | Work is finished, discovered, or re-prioritized |
| Known Issues | A leak or defect is found or fixed |
| Change Log | Always. One line per commit |

Keep it compact. When the Change Log passes 120 entries, move the oldest into `memory/archive/YYYY-MM.md` and leave a pointer. `MEMORY.md` obeys the 300 line limit.

## 4. Commit procedure

Run in this order:

```
dotnet build -warnaserror
dotnet test
bash scripts/check-rules.sh
git add -A
git commit -m "<type>(<scope>): <summary>"
```

Then fill the real commit hash into the Change Log in the next change, or amend once before pushing. Never leave `pending` in a pushed history.

## 5. Commit message format

Conventional Commits, imperative mood, English, at most 72 characters in the subject.

| Type | Use |
|---|---|
| feat | New behavior |
| fix | Bug fix |
| refactor | Structure change without behavior change |
| test | Tests only |
| perf | Performance or memory improvement |
| docs | Documentation, AGENT.md, SKILL.md, MEMORY.md |
| chore | Build, tooling, dependencies |
| i18n | Locale files and language support |
| theme | Theming changes |

Examples:
```
feat(sessions): derive thumbnail path from session id
fix(capture): return frame lease on cancelled encode
test(localization): add placeholder parity check
refactor(theming): extract contrast validator
i18n(settings): add turkish strings for palette picker
```

A body is optional. It explains why, not what. No comments about code in the message body either.

## 6. Commit size

- One logical change per commit.
- A commit contains code, its tests, and the `MEMORY.md` update.
- Do not mix refactoring and feature work.
- Do not commit generated binaries, secrets, local settings, or `bin` and `obj` folders.

## 7. Hooks

Install once:
```
cp scripts/pre-commit .git/hooks/pre-commit
chmod +x .git/hooks/pre-commit
```

The hook builds with warnings as errors, runs tests, and runs `scripts/check-rules.sh`, which checks:
- No file over 300 lines.
- No comments in C#, Go, and XAML.
- No color literals outside theme files.
- No language branching in code.
- `MEMORY.md` is staged.

Never bypass with `--no-verify`. If a hook fails, fix the cause.

## 8. Branching

- `main` is always buildable and releasable.
- Work happens on `feat/<topic>`, `fix/<topic>`, `refactor/<topic>`.
- Rebase on `main` before merge. Squash only if the history is noisy, and keep the `MEMORY.md` entries.
- Merge conflicts in `MEMORY.md` are resolved by keeping both Change Log rows and recomputing Project State.

## 9. When something fails

- Build or tests fail: fix, do not commit a broken state.
- Rule check fails: split the file or remove the violation, then recheck.
- A discovered problem you will not fix now: add it to Known Issues or Open Tasks in `MEMORY.md`, then commit the current work.

## 10. Review checklist

- [ ] Build, tests, and rule check pass.
- [ ] `MEMORY.md` updated in this commit.
- [ ] Commit message follows the format.
- [ ] One logical change.
- [ ] Working tree clean after commit.
