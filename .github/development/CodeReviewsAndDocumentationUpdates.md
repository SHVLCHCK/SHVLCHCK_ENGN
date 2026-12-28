# SHVLSHCK_ENGN: Development code review / documentation updates

## Overview

Code reviews and documentation updates are done in four stages:

- [a.b.c.**D** updates](#abcd-updates)  
Minor updates/fixes do not require code reviews, and documentation updates are done by the model modifying the SHVLCHK_ENGN source code automatically.

- [a.b.**C**.d updates](#abcd-updates-1)  
These are generally new features/functionality updates, and require both code reviews and documentation updates, both of which are done by ChatGPT and Claude.

- [a.**B**.c.d updates](#abcd-updates-2)  
These are monthly releases, and (in theory) the code/documentation should be all set, since it's just a version bump. However, it's probably a good idea to have Claude to do a code review/documenation quarterly (depending on what usage is available).

- [**A**.b.c.d updates](#abcd-updates-3)  
This is a annual release, and coincides with the last monthly release, so it's just a version bump. No code review/documentation updates necessary.

## a.b.c.**D** updates

Nothing to do here.

## a.b.**C**.d updates

> Use ChatGPT Astra 6.3/Medium

### Step 1: Code review

***ChatGPT is in charge of this***

1. Copy `SHVLCHCK_ENGN/*` to `SHVLCHCK_ENGN_review/*`

Windows:

```text
git clone --no-local D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN D:\Repositories\.trash\SHVLCHCK\SHVLCHCK_ENGN_review
```

2. Give Claude and ChatCGPT access to `SHVLCHCK_ENGN_review/*`

3. Give ChatGPT this prompt

```text
Read AGENTS.md and then .github/agents/SHVLCHCK-CodeReview.agent.md, and follow them. Change nothing in the repository, and give me your findings as one Markdown document. Review the whole current version, in this order:
1. The engine in src/, one library at a time
2. The tools in tools/
3. The games in games/, mainly for bugs a player would run into
Work through it in parts if it is too much at once. Say clearly at the end what you covered and what you did not.
```

4. Give Claude the markdown file ChatGPT generated.

5. Wait until Claude finishes the code review.

6. Delete Copy `SHVLCHCK_ENGN_review/*`

### Step 1: Documentation updates

***ChatGPT is in charge of this***

7. Copy `SHVLCHCK_ENGN/*` to `SHVLCHCK_ENGN_review/*`

Windows:

```text
git clone --no-local D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN D:\Repositories\.trash\SHVLCHCK\SHVLCHCK_ENGN_review
```

8. Give ChatGPT this prompt

```text
Read AGENTS.md and then .github/agents/SHVLCHCK-Documentation.agent.md, and follow them. Add to and reorganize the documentation, starting with docs/man, and remove nothing. When you're done, list every file you changed and what you changed in it.
```

9. Give Claude the markdown file ChatGPT generated.

10. Wait until Claude finishes the documentation update.

11. Delete Copy `SHVLCHCK_ENGN_review/*`

## a.**B**.c.d updates

Claude should do a code review/documentation update for the following releases (depending on remaining usage):

- a.**3**.c.d
- a.**6**.c.d
- a.**9**.c.d
- a.**12**.c.d


## **A**.b.c.d updates

Nothing to do here.
