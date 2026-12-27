# SHVLSHCK_ENGN: Development code review / documentation updates

> The first pass at code reviews and documentation updates are performed by ChatGPT

Prior to development on a new x.x.**X**.x version of SHVLCHCK:

1. Copy `SHVLCHCK_ENGN/*` to `SHVLCHCK_ENGN_review/*`

2. Give Claude and ChatCGPT access to `SHVLCHCK_ENGN_review/*`

3. Give ChatGPT this prompt

```text
Read AGENTS.md and then .github/agents/SHVLCHCK-CodeReview.agent.md, and follow them. Change nothing in the repository, and give me your findings as one Markdown document.
Review: everything that changed since version <X.X.X.X>
```

4. Give Claude the markdown file ChatGPT generated.

5. Wait until Claude finishes the code review.

6. Delete Copy `SHVLCHCK_ENGN_review/*`

7. Copy `SHVLCHCK_ENGN/*` to `SHVLCHCK_ENGN_review/*`

8. Give ChatGPT this prompt

```text
Read AGENTS.md and then .github/agents/SHVLCHCK-Documentation.agent.md, and follow them. Add to and reorganize the documentation, starting with docs/man, and remove nothing. When you're done, list every file you changed and what you changed in it.
```

9. Give Claude the markdown file ChatGPT generated.

10. Wait until Claude finishes the documentation update.

11. Delete Copy `SHVLCHCK_ENGN_review/*`
