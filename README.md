# FocusOS

A Windows study planner that turns focus time into points for entertainment passes and ambient sounds.

Plan recurring sessions in a weekly calendar, check off objectives, and use reminders to start a timer. A streak grows when you log an hour of focus and complete at least three quarters of your tasks. A day with all objectives checked earns a claimable bonus the next day.

## Build and test

Use Windows 11 x64 with .NET Framework 4.8, Windows PowerShell 5.1 and Node.js 20 or newer. Run these commands from the repository root in PowerShell.

~~~powershell
.\build.ps1
node browser-test.cjs
$test = Start-Process .\FocusOS.exe -ArgumentList '--test' -Wait -PassThru
if ($test.ExitCode -ne 0) { throw "Desktop tests failed" }
~~~

The build generates its own icon and compiles the WPF app. The desktop tests use sample state. The browser tests simulate browser APIs. Windows may block unsigned builds. Keep Windows protections enabled.

## Use and remove

Start FocusOS.exe and create a task on Home. For optional app restrictions, open Permissions and select the applications you need. Strict mode minimizes other foreground windows, with exceptions for essential Windows tools. Changes can take 24 hours. A trusted PIN can protect settings. Store its recovery code separately. Closing the app while blocking minimizes it.

For optional site filtering, load the Browser folder as an unpacked extension in Edge or Chrome. This requires developer mode and access to web pages in that browser profile. Set your allowed domains in Permissions. Other browsers and profiles can still reach websites. Filtering stops when the local policy service becomes unavailable. This is a voluntary study aid.

To uninstall, remove the browser extension, remove any FocusOS shortcut you added to Startup, exit the app (use Task Manager if necessary), and remove its program files. Keep or separately delete local data as described in [Privacy](PRIVACY.md).

## Code signing policy

Builds are currently unsigned. No signing approval has been granted. The repository owner is the current author, reviewer of outside contributions and release approver. Contributors must use MFA on GitHub and SignPath. External changes require maintainer review. Only tagged releases built from reviewed source by the Windows workflow are eligible for signing. Each signing request requires explicit maintainer approval.

[Privacy policy](PRIVACY.md) · [MIT license](LICENSE)
