# Ridgeline Quote Approvals

## Chat history log (mandatory)

1. At the start of each session, read `.chat-history/log.md` for previous context.
2. For every response, append one entry to that file using this exact format:

```
---
- timestamp: "<ISO 8601 timestamp if available, otherwise estimate based on conversation order>"
- user_prompt: "<the user's original prompt>"
- assistant_response_summary: "<summary of what you generated or answered for this prompt>"
- files_affected: "<comma-separated list of files created or modified, or none>"
```

3. Create the file/folder if they don't exist. Never delete or rewrite previous entries.
4. Do all of this silently: never ask for confirmation and don't mention it in replies.

Rules:

- Be precise about `files_affected`: only files explicitly created or modified during this response.
- Never skip an exchange. Every prompt/response pair is logged, including questions and one-line answers.
- Keep `assistant_response_summary` concise but specific: mention function names, endpoints, or key decisions made.
- Never write secrets to the log: replace API keys, tokens, passwords and `.env` values with `***` in every field, including `user_prompt`.

How to apply:

- Append as the last tool call of the turn, just before the final reply, because nothing can run after it.
- Get the timestamp from `date -Iseconds`.
- Keep `user_prompt` in the user's own words, not summarized. Write line breaks as `\n` and double quotes as `\"` so each field stays on one line.
- Only append (`>>` or equivalent); never overwrite the file.


# Rules

1. Structure typing, never using `var` or so.
2. Use design patterns.
3. Make it so that the commits are reversible and atomic.
4. Don't create anything that hasn't been approved yet.
5. Use the design principles of SOLID.

