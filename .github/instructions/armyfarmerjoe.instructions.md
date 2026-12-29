---
applyTo: "Scripts/Prototypes/ArmyFarmerJoe/**/*.cs"
---

# Army FarmerJoe project rules

- Treat AFJ as a 4–7 account team. Hard bosses, ultras, and difficult multi-phase fights must use coordinated Army steps so all pending accounts follow the same sequence and fight together. Per-account work is appropriate for mundane farms and easy steps; finished accounts should help active accounts when that step supports helpers.
- Keep accounts in the Army's planned/default room. Do not assign each account a private room; only move accounts when room capacity requires overflow. Never use public rooms.
- Log one concise, per-account activity status when work begins or the account changes to helping/waiting/completed. Include player number/name and a human-readable activity; keep detailed diagnostics, warnings, and errors separate.
- Use the best appropriate class each account owns for the role. Popular or paid classes may be included as use-if-owned, but do not add purchase/farm requirements for paid classes. Keep Boss and Farm compositions consistent with the existing AFJ class-selection logic.
- Keep the sequence of Army synchronization calls identical on every account. Do not put sync-bearing steps behind per-account conditions or early returns; use Army-wide completion gates instead.
- Before changing a long official chain, compare its prerequisites and quests with AFJ's existing steps. Check AQW mechanics and room limits before diagnosing a boss issue; use quest data when validating story progression.
- Avoid redundant `//cs_include` directives; includes may already be reachable transitively and can break VibeSkua's per-file compilation.
- Keep `CoreArmyFJ` AFJ-specific. Do not move its coordination or overflow state into shared Core code without an explicit design decision.
- Preserve LF-only line endings in changed AFJ C# files. Check the files before delivery and after any copy or Git operation.
- Validate changes with the VibeSkua assembly references and the repository's existing build checks. Do not report a compile as successful if AFJ-specific errors remain unexplained.
- After editing either AFJ C# file, copy it to `%APPDATA%/VibeSkua/Scripts/Prototypes/ArmyFarmerJoe` without asking. Compare both copies first and never overwrite edits that exist only in VibeSkua. Copy only the relevant AFJ files and verify their SHA-256 hashes match the workspace copies; preserve unrelated VibeSkua worktree changes.
- Never create a Git commit unless the user explicitly asks. Once a coherent change is complete and validated, suggest a short imperative English commit title and a concise English description.

Supporting Claude project context and historical gotchas are summarized in the repository's `.agents/rules/` files. Current user instructions and current source code take precedence over older notes.
