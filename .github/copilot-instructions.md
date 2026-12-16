# Token economy (all projects)

Every call re-reads the whole conversation, so long sessions cost the most. Keep context small:

- Search before reading: Grep/Glob first, then Read only the needed range (offset/limit). Don't re-read a file already read or just edited.
- Filter command output (first N lines, grep, counts) instead of printing whole logs, transcripts or big JSON.
- Edit files in place; don't rewrite a whole file for a small change.
- Don't spawn subagents unless the user asks.
- Keep replies short; don't repeat what was already said.
- When a task is finished and the next one is unrelated, suggest `/clear` (memory keeps what matters). If the session has grown very long, suggest `/compact` or a fresh session.

# graphify
- **graphify** (`.github/skills/graphify/SKILL.md`) - any input to knowledge graph. Trigger: `/graphify`
When the user types `/graphify`, use the installed graphify skill or instructions before doing anything else.
