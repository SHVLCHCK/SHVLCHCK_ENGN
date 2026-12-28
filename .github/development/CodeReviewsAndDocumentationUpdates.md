# SHVLSHCK_ENGN: Development code review / documentation updates

## a.b.c.**D** updates

Minor updates/fixes do not require code reviews, and documentation updates are done by the model modifying the SHVLCHK_ENGN source code automatically.

## a.b.**C**.d updates

| # | Who | What |
|---|---|---|
| 1 | You | Push `development`, so ChatGPT sees the latest code |
| **2** | ChatGPT | Reviews the code, including comments that no longer match it |
| 3 | You | Send me the review |
| 4 | Me | Check each finding, fix the ones that hold up, commit |
| 5 | Me | Do the refactoring round, run all tests, commit |
| 6 | You | Push again, so ChatGPT documents the final code |
| **7** | ChatGPT | Updates the documentation, then the API reference |
| 8 | You | Send me both, with the findings list |
| 9 | Me | Check them against the code, fix wrong comments, commit |
| 10 | Me | Raise the version to x.x.X.0, write the release notes, run all tests, commit |
| 11 | You | Push, then merge `development` into `main` |
| 12 | Me | Check on GitHub that `main` has the right version |

Claude will give the prompts for **2** and **7**.

### Clone SHVLCHCK_ENGN

Windows

```text
git clone --no-local D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN D:\Repositories\.trash\SHVLCHCK\SHVLCHCK_ENGN_review
```

MacOS

```
git clone --no-local D:\Repositories\SHVLCHCK\SHVLCHCK_ENGN D:\Repositories\.trash\SHVLCHCK\SHVLCHCK_ENGN_review
```

## a.**B**.c.d updates

These are monthly releases, and (in theory) the code/documentation should be all set, since it's just a version bump. However, it's probably a good idea to have Claude to do a code review/documenation quarterly (depending on what usage is available).

## **A**.b.c.d updates
This is a annual release, and coincides with the last monthly release, so it's just a version bump. No code review/documentation updates necessary.
