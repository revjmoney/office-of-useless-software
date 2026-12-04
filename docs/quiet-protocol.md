# The Quiet Hours protocol (version 1)

No. 7, the **Department of Quiet Hours**, tells the other Office programs when to keep quiet: on a weekly schedule per department, or "quiet now for N minutes" from its tray. Every Office program that interrupts on its own should honor it. A program that follows this page works exactly as before when Quiet Hours is not installed or not running.

## The signal

While a quiet period is in force, Quiet Hours holds named mutexes in the session namespace:

| Name | Meaning |
|------|---------|
| `Local\OfficeOfUselessSoftware.Quiet` | Every department is quiet. |
| `Local\OfficeOfUselessSoftware.Quiet.<Id>` | Only the program with this Id is quiet. `<Id>` is the program's Id in `catalog.txt` (letters and digits, for example `GriefCounseling`). |

The names exist only while Quiet Hours runs. If it exits, crashes or leaves on Ctrl+Alt+Q, Windows removes them, so no program can be left silent.

Optional hint: whenever the set of quiet names changes, Quiet Hours posts the registered window message `OfficeOfUselessSoftware.QuietChanged` to `HWND_BROADCAST` (wParam 0, lParam 0). Use it only to refresh something at once (tray text, a sleeping character). Always decide with the mutex check, never from the message. Broadcasts reach only unowned top-level windows: the same hidden host window you use for the `OfficeOfUselessSoftware.Leave` broadcast works (do not set `ShowInTaskbar = false` on it).

## The check

Copy this into your program (C# 5, .NET Framework 4.x, built by Windows' csc.exe):

```csharp
// Quiet Hours protocol v1: is the Department of Quiet Hours asking this program to keep quiet?
// Never keeps a handle (a kept handle would keep the name alive after Quiet Hours exits) and never creates one.
public static bool OfficeQuiet(string id) {
    return Exists(@"Local\OfficeOfUselessSoftware.Quiet") || Exists(@"Local\OfficeOfUselessSoftware.Quiet." + id);
}
static bool Exists(string name) {
    System.Threading.Mutex m = null;
    try { return System.Threading.Mutex.TryOpenExisting(name, System.Security.AccessControl.MutexRights.Synchronize, out m); }
    catch (Exception) { return false; }                 // any trouble means "not quiet"
    finally { if (m != null) m.Dispose(); }
}
```

Rules:

- **Never** call `new Mutex(..., name)` with these names. That creates the name and makes your own program quiet forever.
- **Never keep** the opened handle. Open, look, dispose.
- Any exception means **not quiet** (fail open).
- Names are case-sensitive: use your Id exactly as it is written in `catalog.txt`.
- Checking once a second at most is plenty. Put it behind your fake shell so tests can switch quiet on and off.

## What to do when quiet

- **Check right before every unprompted interruption:** anything that would open a window or notice, make a sound, speak, or take the pointer or keyboard when the user did not just ask for it.
- **Prompted actions always run:** tray menu items, command-line switches like `/demo`, buttons in a window the user is using.
- **Held, not saved up:** an interruption that comes due during quiet is skipped or pushed back. When quiet ends, do **at most one** held thing, and not sooner than **2 minutes** after quiet ends. Never fire a backlog.
- **Already on screen:** something that started before quiet may finish (or end early if it is long). Quiet only stops new things.
- Quiet things that are not interruptions (counting, recording, logging to your own settings) carry on as normal.
- Add one line to your README: "Honors the Department of Quiet Hours (see the catalog's quiet protocol)." and use your catalog Id.

## How the existing programs honor it

- **BigLetters95** and **Lost and Found** only act when you start them, so they have nothing to silence.
- **Quillington's Desktop Companion** falls asleep without a word: no lectures, drips, antics or sounds of his own. Clicking or dragging him still works.
- **Gravity Compliance** pushes back glitches, downgrades and flips that come due.
- **Recycle Bin Grief Counseling** records a quiet service at once (no notice, no organ); a state funeral waits.
- **Cursor Registration** keeps counting miles; inspections wait; a grace period does not run down and no boot or citation is issued; an existing boot is hidden and comes back when quiet ends.
