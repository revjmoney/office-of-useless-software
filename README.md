<h1 align="center">The Office of Useless Software</h1>

<p align="center"><b>Solutions without problems. Established 1995, retroactively.</b></p>

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

<p align="center">By Rev. J. Money · <a href="https://jmscnc.com">jmscnc.com</a></p>

## Catalog

| No. | Program | Department | Status |
|---|---|---|---|
| 1 | **[BigLetters95](https://github.com/revjmoney/BigLetters95)** | Uppercase governance. Twelve steps to one capital letter. | Pre-release |
| 2 | **[Quillington's Desktop Companion](https://github.com/revjmoney/quillingtons-desktop-companion)** | Traditional writing expertise. A fountain pen who does not help. Accepts community characters. | Pre-release |
| 3 | **[Gravity Compliance](https://github.com/revjmoney/gravity-compliance)** | Hemispheric orientation. Your desktop turns upside down until Doris approves Form 180-G. | Pre-release |
| 4 | **[Recycle Bin Grief Counseling](https://github.com/revjmoney/recycle-bin-grief-counseling)** | Bereavement. Every file you send to the Recycle Bin gets a funeral, a eulogy and a guestbook. | Pre-release |
| 5 | **[Cursor Registration](https://github.com/revjmoney/cursor-registration)** | Motor pointers. Your mouse pointer is inspected every 500 miles. Lapsed pointers are booted. | Pre-release |
| 6 | **[Lost and Found](https://github.com/revjmoney/lost-and-found)** | Lost property. Brings back windows lost on a sleeping or unplugged monitor, with a claim ticket for each. Under investigation for usefulness. | Pre-release |
| 7 | **[Department of Quiet Hours](https://github.com/revjmoney/department-of-quiet-hours)** | Quiet hours. A weekly timesheet of when each department must keep it down, plus Quiet now. Under investigation for usefulness. | Pre-release |
| 8 | **[Overtime Authorization](https://github.com/revjmoney/overtime-authorization)** | Overtime. One tray click keeps your PC awake until a render finishes or time runs out. Under investigation for usefulness. | Pre-release |
| 9 | **[Dispatch Office](https://github.com/revjmoney/dispatch-office)** | Dispatch. A front-desk bell and a delivery slip when a render finishes, a file stops growing, or a program closes or goes quiet. Under investigation for usefulness. | Pre-release |
| 10 | **[Weights and Measures](https://github.com/revjmoney/weights-and-measures)** | Weights and measures. A ruler and color picker for your screen. Every measurement certified. | Pre-release |

Every program that interrupts on its own honors the Department of Quiet Hours (No. 7). Writing your own department? See the [Quiet Hours protocol](docs/quiet-protocol.md).

## Front Desk (installer)

**[Download OfficeFrontDesk.exe](https://github.com/revjmoney/office-of-useless-software/releases/latest)** from this repo's Releases. One window lists every program in the catalog, with Install, Update and Uninstall buttons and an optional "start at boot" box for each. Doris works the desk. She comments, but she does not reject anything here.

### What the Front Desk does to your PC

This section is not a joke.

- **Network:** none until you press **Check the catalog**, **Install** or **Update**. Then it contacts GitHub only: `github.com`, `raw.githubusercontent.com` (to read [catalog.txt](catalog.txt)), and GitHub's download hosts (`objects.githubusercontent.com`, `release-assets.githubusercontent.com`), over HTTPS. Every redirect is checked against that list. Nothing about you or your PC is sent.
- **Downloads:** each program's exe from its own repo's latest GitHub Release, plus a `.sha256` file from the same release. The exe is written only if its SHA-256 matches. This catches a broken download; since both files come from the same release, it is not a signature.
- **Files:** `%LOCALAPPDATA%\Programs\OfficeOfUselessSoftware\<program>\` for each program, a copy of the Front Desk itself and a cached `catalog.txt` in that same folder, and Start Menu shortcuts in `The Office of Useless Software`.
- **Registry (your user only, no admin):** one entry per program under `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall`, so it shows in Add or Remove Programs. If you tick **start at boot** for a program, one value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Boot is off unless you tick it.
- **Uninstall** (from the Front Desk or Add or Remove Programs) removes that program's folder, shortcut, boot value and Add or Remove entry. When the last program goes, the Front Desk removes its own copy, the cached catalog and the Start Menu folder too. Each program's own saved settings stay; BigLetters95 has `/amnesty` and Gravity Compliance has `/forget` to shred theirs.
- **Ctrl+Alt+Q** closes the Front Desk along with every other Office program, like everything else here.

Building it yourself: `Build.ps1` (uses `csc.exe` from your Windows folder), `Test.ps1` runs the off-screen tests.

## Policies

Every program issued by this Office:

1. **Leaves when asked.** Ctrl+Alt+Q, every window, every time.
2. **Minds its own business.** No telemetry, no admin rights. The programs themselves never go online. The Front Desk installer goes online only when you click, and only to GitHub. Nothing starts at boot unless you tick that box for that program.
3. **Says plainly what it does to your PC,** in a section that is not a joke.
4. **Is free,** open source, and built by the compiler already in your Windows folder.
5. **Is useless.** Reports of utility will be investigated.

## Front desk

Please take a number. Doris will be with you.

## Support

<p align="center">
  <a href="https://buymeacoffee.com/revjmoney"><img src="docs/img/buy-me-a-coffee.svg" width="300" alt="Buy me a coffee"></a>
</p>

For products that do something, visit **[jmscnc.com](https://jmscnc.com)**.

## License

[GPL-3.0](LICENSE). Copyright © 2026 Rev. J. Money, [jmscnc.com](https://jmscnc.com).
