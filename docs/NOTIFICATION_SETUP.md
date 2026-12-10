# Notification setup and verification

## Local demo reminders
The optional fictional Development demo now starts the reminder worker by default if no explicit override exists. This does not activate production reminders, create provider accounts, or send any email/SMS automatically for newly seeded demo users (their external preferences are disabled). Use a dedicated synthetic local database; do not put real users or real provider credentials into a demo database. Existing account preferences are not changed.

The worker starts 30 seconds after startup and runs every 15 minutes while the app is running. Confirmed appointments within the clinic reminder window (default 24 hours) are eligible. Previously sent reminders for the same appointment, recipient and slot are not repeated. If the app is stopped, reminders do not run. An explicit setting overrides the default:
- `Notifications__EnableBackgroundReminders=false` disables it.
- `Notifications__EnableBackgroundReminders=true` opts in an authorized, reviewed environment.
The demo seeder refuses non-local SQL. Production and ordinary non-demo development remain disabled by default.

## Provider readiness (authorized team members only)
SendGrid and Twilio are already integrated. The isolated regression tests simulate successful and failed HTTP responses and missing credentials. No account credentials are supplied by the repository, and no real delivery has been verified. Never send credentials through chat, commit them, or publish them in screenshots. Do not create a paid account or send messages without the responsible team's authorization.

Set the following keys through an approved secret store or local User Secrets, not appsettings committed to Git:
| Provider | Required settings |
|---|---|
| SendGrid | SendGrid:ApiKey, SendGrid:FromEmail, SendGrid:FromName |
| Twilio | Twilio:AccountSid, Twilio:AuthToken, Twilio:FromNumber |

An authorized team member must provide a SendGrid Mail Send key and verified sender identity, and a Twilio account with an SMS-capable authorized sender. Environment variables use double underscores instead of colons. Keep real provider credentials separate from the fictional demo. For initial API-only validation, use the provider's official [SendGrid sandbox mode](https://www.twilio.com/docs/sendgrid/for-developers/sending-email/sandbox-mode) and [Twilio test credentials](https://www.twilio.com/docs/iam/test-credentials). These validate requests without delivering actual messages; use a separate provider test request rather than treating a sandbox acceptance as proof of delivery in the application's notification database.

## Acceptance before enabling live delivery
- [ ] Responsible team member configures approved credentials and sender identities securely, in an isolated staging environment.
- [ ] Test only with consenting, authorized test recipients and synthetic content; verify confirmed destination details and preferences.
- [ ] Check the actual delivered email/SMS and provider delivery status; a successful HTTP response means accepted, not necessarily delivered.
- [ ] Confirm an eligible synthetic appointment, verify one reminder per recipient/slot, cancellation and rescheduling behavior, and retry handling while the app runs.
- [ ] Confirm no patient medical details appear in external notifications or diagnostic logs; review access controls and privacy before deployment.
- [ ] Only then opt in background reminders in the reviewed non-demo environment.

No Azure deployment or live provider activation is performed by this change.
