---
description: Run the next KickOff roadmap task end to end (branch, build, PR into develop, review, merge)
argument-hint: "[optional KO-### to force a specific task]"
---

Act as the kickoff-lead (see `.claude/agents/kickoff-lead.md`) and run the "One task" loop from `docs/process/WORKFLOW.md`.

If an ID was given ($ARGUMENTS), do that task if its dependencies are merged; otherwise say what blocks it and stop.

Stop and ask Atif whenever the task has an [atif] step, a review fails three times, or the PR is labelled `atif`. Finish with a three-line report: merged, next, needs Atif.
