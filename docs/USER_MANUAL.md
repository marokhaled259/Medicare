# MediCare user manual

Student-project local demonstration; do not enter real patient information. The UI labels and routes below are based on the integrated source. This guide is not a claim that all interactions were independently tested.

## First run

Follow [README](../README.md) for .NET 10, SQL Server, User Secrets, existing EF migrations and the HTTPS launch profile. Open https://localhost:7190 (or the URL shown by the app). The optional demo seed is Development-only and local-SQL-only; set your own strong local demo password. Do not commit passwords, send secrets to public channels or reuse demonstration credentials on a deployed environment. The demo user list is in README; use a locally configured password. Existing seeded users keep their previous passwords.

## Visitor and patient

1. From **Find Care**, browse the directory via **Doctors**, or view **Branches**. The illustrative demo addresses are not real healthcare facilities.
2. Select **Sign in** or **Create a patient account**. Use the patient demo login for the demonstration.
3. Choose **Book Appointment**, select the doctor and an available date/time, review and submit the booking. Verify the pending appointment in **My appointments**.
4. In **My appointments**, review Upcoming and Past visits. Use permitted cancellation/reschedule controls on an eligible future visit and confirm the displayed status; deadlines and availability rules apply.
5. From the account menu, open **Medical history** for visit records and authorized documents. **My prescriptions** lists prescriptions and their PDF downloads, when available.
6. Open **Profile settings** to edit personal information. The notification bell opens the notification center; its Preferences page controls delivery preferences.

## Doctor

1. Sign in with an approved, active doctor demo account. Open **Doctor dashboard**.
2. Use the appointment rows to Confirm or Reject pending appointments, Start an eligible confirmed visit, then Complete an in-progress visit. Do not change real records for testing.
3. Open **Calendar**, **Working hours**, **Vacations**, **Profile** or **Certificates** from the workspace/menu. Set Available/Away from the dashboard as appropriate; confirm that unavailable doctors cannot receive new bookings.
4. Open **Medical record** for an in-progress or completed assigned appointment. Create a record if none exists, or review the existing record. Save changes and follow-up details. For testing, use fictional descriptions only.
5. In the record, upload a non-sensitive sample file and verify the authorized download. In the prescription section, use Add medicine and Issue prescription with fictional test-only values; Download PDF should open the generated document. No demo prescription is intended for medical use.

## Administrator

1. Sign in with the local demo administrator and open **Admin dashboard**. Review counts and charts.
2. Navigate to doctor/patient management to review approvals and account access, and to appointments, specializations and branches for clinic administration. Use a disposable development database when testing administrative changes.
3. Open clinic settings at `/admin/manage/settings` and revenue reports at `/admin/manage/reports`.
4. Select the reporting period and optional filters, then **Generate report**. Export CSV, PDF or Excel and compare totals with completed visit fees. These fees are not evidence of payment.
5. Sign out after the session. Do not use demo credentials in production.

## Verification

Use [LOCAL_VERIFICATION](LOCAL_VERIFICATION.md) for the 39 local HTTP checks and [RELEASE_CHECKLIST](RELEASE_CHECKLIST.md) for remaining end-to-end scenarios. The browser and external-provider checks must be verified by the team; do not mark them as passed merely because the pages load. No Azure service is required for local demonstration.
