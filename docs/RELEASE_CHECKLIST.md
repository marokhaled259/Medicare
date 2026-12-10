# Release and demo checklist

## Local smoke-test record (2026-12-10)

Verified by developer screenshots or reports:
- Application startup, home and database migrations.
- Local demo seeding, admin/doctor/patient login and role routing.
- Admin dashboard counts and visible monthly Chart.js graphs.
- Doctor dashboard and calendar displaying a stored visit.
- Patient booking and doctor confirmation.
- Medical record creation.
- 46/46 automated tests on the existing local test setup (developer report).
- 39/39 local HTTP smoke checks, 0 failed (developer terminal screenshot, 2026-12-10; PR #8).
- GitHub Actions [master run 48497915857](https://github.com/marokhaled259/Medicare/actions/runs/48497915857) completed successfully: isolated test filter, build and publish checks. The CI run is not the complete local SQL suite.

The final follow-up date validation and responsive polish were committed, but all interaction paths have not been independently re-tested. A green automated suite does not certify all browser workflows.

## Remaining manual checks

Use only fictional demo data; do not upload genuine medical documents.

- [ ] Save an invalid follow-up date and confirm an inline error rather than a crash; save a valid future date.
- [ ] Issue a fictional prescription, view it as the demo patient and download its PDF.
- [ ] Upload/download a non-sensitive sample document and verify unrelated accounts are denied.
- [ ] Test booking cancellation, rescheduling, rejected bookings and doctor availability.
- [ ] Check notification unread counts, mark-as-read and live delivery in separate authenticated sessions.
- [ ] Export PDF, Excel and CSV reports; compare totals to displayed completed-visit fees.
- [ ] Test admin approval/rejection, account suspension and branch administration.
- [ ] Test mobile widths, keyboard navigation and dark theme.
- [ ] Verify all chart endpoints, not only the charts visible in the screenshots.
- [ ] Verify background worker scheduling in the running local/deployed app and actual external email/SMS delivery with authorized test recipients. Reminder-cycle/deduplication and provider HTTP contracts passed isolated regression tests in PR #11. Local demo now defaults to enabling the worker; actual provider configuration remains pending. See [notification setup](NOTIFICATION_SETUP.md).
- [ ] Repeat the full automated suite after final changes; investigate recurring intermittent failures.

## Suggested demonstration flow

1. Open the public home and search for a fictional doctor.
2. Sign in as the demo patient and book a future slot.
3. Sign in as the assigned demo doctor and confirm the booking.
4. Show the changed status in the patient account and the doctor's calendar.
5. Open an existing completed demo visit for medical-record and prescription demonstrations.
6. Show the admin dashboard, clinic settings, reports and branch management.
7. Show the automated test results and the merged pull request.

## Deployment prerequisites

No Azure deployment has been performed or verified in this release.

- Provision an authorized hosting environment and an isolated SQL database. Use encrypted connections and least-privilege credentials.
- Set ASPNETCORE_ENVIRONMENT=Production and configure ConnectionStrings__DefaultConnection and AdminSettings__Email through secure settings. Provision the real administrator securely; the bootstrap account is not automatically enabled.
- Configure SendGrid__ApiKey, SendGrid__FromEmail, SendGrid__FromName and Twilio__AccountSid, Twilio__AuthToken, Twilio__FromNumber only when the corresponding provider is used.
- Configure FileStorage__RootPath on private, durable storage and validate upload limits, access restrictions and backup/restore.
- Enable Notifications__EnableBackgroundReminders only after provider and reminder scheduling checks; verify safe operation with the hosting configuration.
- Keep DemoData__Password unset and do not deploy databases containing demo accounts or fictional clinic locations.
- Review authentication and any JWT/CORS settings against the actual application configuration; do not expose unused endpoints.
- Verify HTTPS, secure secrets, access controls, SignalR connectivity, dependency audit, logging without medical data, backup and rollback.
- Review external JS dependencies and hosting availability; browser charts, calendar and map assets may require network access.
- Apply reviewed migrations with a backup and verify the resulting schema before starting the app.
- Run the smoke tests on the deployed environment before exposing it to users.

This is a student project demonstration checklist, not a certification of production medical-system readiness.
