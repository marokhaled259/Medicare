# Team handoff — 2026-12-10

## Baseline and evidence

- Integrated frontend/backend: PR #6; promoted to master through [PR #7](https://github.com/marokhaled259/Medicare/pull/7).
- Local verification script and master/develop CI: [PR #8](https://github.com/marokhaled259/Medicare/pull/8), merge commit e0a5bf75b2fcb970a45dbb74856f167c9cd70e55.
- Developer reported 46/46 automated tests passing on the existing local SQL fixture setup. A subsequent local terminal screenshot shows 39/39 HTTP smoke checks passing (0 failed). These are separate suites.
- [Master CI run](https://github.com/marokhaled259/Medicare/actions/runs/48497915857): success. This workflow runs the isolated test filter, builds references and verifies publish output; it does not provision SQL test fixtures or run every browser scenario.
- Local booking/confirmation, medical record creation and visible admin charts were previously demonstrated. No claim is made that all original requirements are independently verified or that the software is production-ready.

## Local team setup

Use [README](../README.md) and [user manual](USER_MANUAL.md). Pull the current master or develop; make changes in a new branch, open a PR to develop, and promote verified changes to master. Preserve Git history. Keep existing local backups and secrets on their authorized machines. Do not share genuine medical records, upload a demo database to production, or publish passwords. Each teammate creates their own demo configuration; the local demo password PDF is not part of the repository.

## Remaining work / suggested ownership

| Workstream | Acceptance criteria | Status |
|---|---|---|
| Clinical workflows | Valid and invalid follow-up dates, fictional prescription PDF, document upload/download, unrelated account denied | End-to-end verification pending |
| Scheduling | Book, confirm, reject, cancel and reschedule; verify conflicts, working hours and availability | Partial demonstration; remaining verification pending |
| Admin and reports | Account approvals and access changes, branches, correct chart data and CSV/PDF/Excel totals | Remaining verification pending |
| UI and real-time | Mobile layout, dark mode, keyboard access, two authenticated sessions and live notification counts | Remaining verification pending |
| External notifications | Authorized SendGrid/Twilio test recipients, notification preferences and 24h reminder scheduling | Mock provider and reminder-cycle tests passed in PR #11; demo worker defaults on; real credentials and delivery verification pending |
| Deployment (deferred) | Approved Azure App Service, SQL and SignalR service; secure admin provisioning; production secrets and private storage; CI/CD, migration and staged smoke tests | Not deployed |

The original project brief requires Azure; deferral is a team handoff decision, not a waiver of the requirement. The team should also verify requirement-level coverage (including appointment and notification factory patterns) against the original brief. See [release checklist](RELEASE_CHECKLIST.md) and [Azure staging guide](AZURE_DEPLOYMENT.md). Do not expose this student demo as a real medical system.

## Release decision

This is a source-code and local demonstration handoff. Changes to application code should be driven by reproducible issues; no database or runtime configuration changes are made by this documentation update. Record pending checks as pending, attach non-sensitive evidence to the team's tracking issue, and fix failures before final delivery.
