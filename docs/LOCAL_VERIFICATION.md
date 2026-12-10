# Local HTTP verification (no Azure)

Run with fictional demo accounts only, on the existing local Development app. No cloud credentials or live patient data are needed. The script performs GET requests and ordinary demo login POST requests, with separate cookie sessions, CSRF token handling and no automatic redirect following. It does not change clinic records, upload files, send messages or change settings. Login may update ordinary authentication state. Do not use this script with production users.

1. Keep the local SQL database and User Secrets configured as described in README. Start MediCare.Web with the HTTPS profile. The default port is 7190; trust the local ASP.NET development certificate through your normal Visual Studio setup if necessary.
2. In a separate Developer PowerShell window, from the repository root, run:

```powershell
.\scripts\Test-LocalDemo.ps1
```

Enter the existing shared demo password at the hidden prompt. If using another local HTTPS port, pass `-Port <port>`. No password is written to a file or printed. If your local demo accounts use different passwords, this script is not suitable without adaptation. Do not disable certificate validation or execution-policy safeguards.

The checks cover public pages, unauthenticated redirects/denials, login redirects, protected patient/doctor/admin page responses, and cross-role access restrictions. The script returns exit code 1 if a check fails. A 200 confirms the HTTP page responded, not that every visual or interactive feature works. It does not run browser JavaScript or test individual record ownership, booking mutations, document uploads, downloads, PDF/Excel contents, SignalR live delivery, external email/SMS, accessibility or responsive layouts. Those remain in RELEASE_CHECKLIST.md. Tests were authored against the controller routes; actual local execution is required before marking them passed.

CI now targets pushes and pull requests on both develop and master. The existing CI test filter still covers isolated tests only; SQL integration tests must run on the developer's separately provisioned test database.
