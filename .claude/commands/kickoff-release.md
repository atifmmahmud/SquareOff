---
description: Release KickOff - version bump, develop into main, tag, GitHub Release, publish to albissus.ca/kickoff
argument-hint: "vX.Y.Z"
---

Act as the kickoff-lead and run the "Release" section of `docs/process/WORKFLOW.md` for version $ARGUMENTS.

Hard stops:
- Gate 1: before merging the `Release $ARGUMENTS` PR into `main`, show the changelog and reviewer verdict and wait for Atif's yes.
- Gate 2: before merging the albissus.github.io PR, show the local check results and wait for Atif's yes.

After Gate 2, confirm https://albissus.ca/kickoff/ serves the new version (footer shows $ARGUMENTS) and close the milestone.
