using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// A pretend internet: only the addresses a test puts here exist.
class FakeNet : INet {
    public Dictionary<string, byte[]> Bytes = new Dictionary<string, byte[]>();
    public Dictionary<string, string> Locs = new Dictionary<string, string>();
    public int Calls; public List<string> Asked = new List<string>();
    public string GetText(string url) { return Encoding.UTF8.GetString(GetBytes(url)); }
    public byte[] GetBytes(string url) {
        Calls++; Asked.Add(url);
        byte[] b; if (!Bytes.TryGetValue(url, out b)) throw new NetException("GitHub answered 404 for " + url + ".");
        return b;
    }
    public string Location(string url) { Calls++; Asked.Add(url); string l; return Locs.TryGetValue(url, out l) ? l : "https://github.com/x/releases"; }
}

// A pretend disk and HKCU.
class FakeMachine : IMachine {
    public Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, Dictionary<string, object>> Reg = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> LockedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public List<string> Later = new List<string>();
    public string Self = @"C:\fake\Downloads\OfficeFrontDesk.exe";
    public FakeMachine() { Files[Self] = Encoding.ASCII.GetBytes("front desk"); }
    public string Root { get { return @"C:\fake\Local\Programs\OfficeOfUselessSoftware"; } }
    public string StartMenu { get { return @"C:\fake\Start\Programs"; } }
    public string SelfPath { get { return Self; } }
    public bool Exists(string p) { return Files.ContainsKey(p); }
    public byte[] Read(string p) { byte[] b; if (!Files.TryGetValue(p, out b)) throw new FileNotFoundException(p); return b; }
    public void Write(string p, byte[] d) { if (LockedFiles.Contains(p)) throw new IOException("locked"); Files[p] = d; }
    public void Move(string a, string b) { if (LockedFiles.Contains(b)) throw new IOException("locked"); Files[b] = Read(a); Files.Remove(a); }
    public void Delete(string p) { if (LockedFiles.Contains(p)) throw new IOException("locked"); Files.Remove(p); }
    public void DeleteDir(string p) {
        string pre = p.TrimEnd('\\') + "\\";
        foreach (string f in new List<string>(Files.Keys)) if (f.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) {
            if (LockedFiles.Contains(f)) throw new IOException("locked");
            Files.Remove(f);
        }
    }
    public bool Locked(string p) { return Files.ContainsKey(p) && LockedFiles.Contains(p); }
    public string RegGet(string k, string n) { Dictionary<string, object> d; object v; return Reg.TryGetValue(k, out d) && d.TryGetValue(n, out v) ? v.ToString() : null; }
    public object RegRaw(string k, string n) { Dictionary<string, object> d; object v; return Reg.TryGetValue(k, out d) && d.TryGetValue(n, out v) ? v : null; }
    public void RegSet(string k, string n, object v) { if (!Reg.ContainsKey(k)) Reg[k] = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase); Reg[k][n] = v; }
    public void RegDelete(string k, string n) { Dictionary<string, object> d; if (Reg.TryGetValue(k, out d)) d.Remove(n); }
    public void RegDeleteKey(string k) { foreach (string x in new List<string>(Reg.Keys)) if (x.Equals(k, StringComparison.OrdinalIgnoreCase) || x.StartsWith(k + "\\", StringComparison.OrdinalIgnoreCase)) Reg.Remove(x); }
    public List<string> RegSubKeys(string k) {
        List<string> l = new List<string>(); string pre = k.TrimEnd('\\') + "\\";
        foreach (string x in Reg.Keys) if (x.StartsWith(pre, StringComparison.OrdinalIgnoreCase) && x.IndexOf('\\', pre.Length) < 0) l.Add(x.Substring(pre.Length));
        return l;
    }
    public void Shortcut(string lnk, string target, string d) { Files[lnk] = Encoding.UTF8.GetBytes("LNK>" + target); }
    public void DeleteSelfLater(string exe, string dir) { Later.Add(exe); }
    public int Count(string prefix) { int n = 0; foreach (string f in Files.Keys) if (f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) n++; return n; }
}

class FakeOffice : IOffice {
    public bool Free = true, Held, Disposed; public int Holding, Broadcasts, HoldCalls;
    public bool RegisterQuit(IntPtr h) { if (Free) Holding++; return Free; }
    public void UnregisterQuit(IntPtr h) { Holding--; }
    public bool OfficeHolds() { return Held; }
    public void HoldOffice() { HoldCalls++; }
    public void BroadcastLeave() { Broadcasts++; }
    public int LeaveMessage { get { return 0xC0DE; } }
    public void Dispose() { Disposed = true; }
}

static class Tests {
    static int passes, fails;
    static void Ok(bool b, string what) { if (b) passes++; else { fails++; Console.WriteLine("FAIL " + what); } }
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    const string Catalog =
        "# comment\r\n" +
        "1|BigLetters95|BigLetters95|Uppercase governance.|revjmoney/BigLetters95|BigLetters95SP2.exe|/amnesty\r\n" +
        "2|Quillington|Quillington's Desktop Companion|A pen.|revjmoney/quillingtons-desktop-companion|Quillington.exe\r\n" +
        "3|GravityCompliance|Gravity Compliance|Hemispheric orientation.|revjmoney/gravity-compliance|GravityCompliance.exe|/forget\r\n";
    static readonly byte[] GravExe = Encoding.ASCII.GetBytes("MZ gravity 0.1.0"), GravExe2 = Encoding.ASCII.GetBytes("MZ gravity 0.2.0");

    class Rig {
        public FakeNet N = new FakeNet(); public FakeMachine M = new FakeMachine(); public Desk D;
        public Rig(string embedded) { D = new Desk(N, M, embedded); }
        public Rig() : this(Catalog) { }
        public void Publish(string repo, string tag, string exe, byte[] data) {
            N.Locs[Release.LatestUrl(repo)] = "https://github.com/" + repo + "/releases/tag/" + tag;
            N.Bytes[Release.AssetUrl(repo, tag, exe)] = data;
            N.Bytes[Release.AssetUrl(repo, tag, exe + ".sha256")] = Encoding.ASCII.GetBytes(Release.Sha256(data) + "  " + exe + "\n");
        }
        public void Online() { N.Bytes[Manifest.Url] = Encoding.UTF8.GetBytes(Catalog); }
        public Row Grav { get { return D.Find("GravityCompliance"); } }
        public string GravDir { get { return M.Root + @"\GravityCompliance"; } }
        public string GravKey { get { return Desk.UninstallKey + Desk.Prefix + "GravityCompliance"; } }
        public string GravLnk { get { return M.StartMenu + @"\The Office of Useless Software\Gravity Compliance.lnk"; } }
    }

    static int Main(string[] args) {
        if (args.Length > 0 && args[0] == "/real") return Real.Run(args);
        if (args.Length > 1 && args[0] == "/shot") { Shot(args[1]); return 0; }
        ManifestTests(); ReleaseTests(); HostTests(); OfflineTests(); InstallTests(); UninstallTests(); BootTests(); FormTests();
        Console.WriteLine(passes + " passed, " + fails + " failed");
        return fails == 0 ? 0 : 1;
    }

    static void ManifestTests() {
        List<Entry> l = Manifest.Parse("\uFEFF" + Catalog);
        Ok(l.Count == 3, "three programs parsed");
        Ok(l[0].Id == "BigLetters95" && l[0].Forget == "/amnesty" && l[1].Forget == "" && l[2].Exe == "GravityCompliance.exe", "fields and forget switch");
        Ok(l[1].Name == "Quillington's Desktop Companion", "apostrophe kept");
        string bad =
            "4|../evil|Evil|x|a/b|e.exe\n" +           // traversal Id
            "4|Ok1|Ok|x|a/../b|e.exe\n" +              // repo with ..
            "4|Ok2|Ok|x|a/b|..\\e.exe\n" +             // exe with path
            "4|Ok3|Ok|x|a/b|e.bat\n" +                 // not an exe
            "x|Ok4|Ok|x|a/b|e.exe\n" +                 // no number
            "4|Ok5|Ok|x|a/b\n" +                       // too short
            "4|Ok6||x|a/b|e.exe\n" +                   // no name
            "4|Ok7|Ok|x|https://evil.com/b|e.exe\n" +  // repo is a URL
            "  # indented comment\n\n" +
            "5 | Good | Good One | Dept | a/b | good.exe | /rm -rf\n" +   // spaces trimmed, bad forget dropped
            "6|Good|Dup|x|a/b|dup.exe\n";              // duplicate Id
        l = Manifest.Parse(bad);
        Ok(l.Count == 1 && l[0].Id == "Good" && l[0].Exe == "good.exe" && l[0].Forget == "", "only the good line survives");
        Ok(Manifest.Parse(null).Count == 0 && Manifest.Parse("").Count == 0, "empty input");
        Ok(Manifest.Parse("3|C|C|x|a/c|c.exe\n1|A|A|x|a/a|a.exe")[0].Id == "A", "sorted by number");
        Ok(!Manifest.SafeId("a.b") && !Manifest.SafeId("") && !Manifest.SafeId(null) && Manifest.SafeId("No4"), "SafeId");
        // The shipped catalog.txt parses to the three programs.
        Ok(Manifest.Parse(Program.Embedded()).Count >= 3, "embedded catalog.txt parses");
    }

    static void ReleaseTests() {
        Ok(Release.TagFromLocation("https://github.com/a/b/releases/tag/v0.1.0", "a/b") == "v0.1.0", "tag from redirect");
        Ok(Release.TagFromLocation("https://github.com/a/b/releases", "a/b") == null, "no release yet");
        Ok(Release.TagFromLocation(null, "a/b") == null, "no redirect");
        Ok(Release.TagFromLocation("https://github.com/a/OTHER/releases/tag/v1", "a/b") == null, "other repo rejected");
        Ok(Release.TagFromLocation("https://github.com/a/b/releases/tag/..%2F..%2Fx", "a/b") == null, "escaped traversal tag rejected");
        Ok(Release.Version("v0.1.0") == "0.1.0" && Release.Version("0.2") == "0.2" && Release.Version("vintage") == "vintage", "version from tag");
        string h = Release.Sha256(Encoding.ASCII.GetBytes("abc"));
        Ok(h == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "sha256 of abc");
        Ok(Release.HashFromFile(Encoding.ASCII.GetBytes(h.ToUpperInvariant() + "  x.exe\r\n")) == h, "sha256sum line, upper case");
        Ok(Release.HashFromFile(Encoding.ASCII.GetBytes(h)) == h, "bare hash");
        byte[] u16 = Encoding.Unicode.GetPreamble(); byte[] body = Encoding.Unicode.GetBytes(h + "  x.exe\r\n");
        byte[] both = new byte[u16.Length + body.Length]; u16.CopyTo(both, 0); body.CopyTo(both, u16.Length);
        Ok(Release.HashFromFile(both) == h, "UTF-16 file from PowerShell 5");
        Ok(Release.HashFromFile(Encoding.UTF8.GetBytes("\uFEFF" + h)) == h, "UTF-8 BOM");
        Ok(Release.HashFromFile(Encoding.ASCII.GetBytes("nope")) == null && Release.HashFromFile(Encoding.ASCII.GetBytes(h + "ff")) == null && Release.HashFromFile(null) == null, "bad hash files");
    }

    static void HostTests() {
        Ok(Hosts.Allowed("https://github.com/a/b/releases/latest"), "github.com");
        Ok(Hosts.Allowed("https://raw.githubusercontent.com/x") && Hosts.Allowed("https://release-assets.githubusercontent.com/x") && Hosts.Allowed("https://objects.githubusercontent.com/x"), "GitHub content hosts");
        Ok(Hosts.Allowed("https://GitHub.com/x"), "host case ignored");
        Ok(!Hosts.Allowed("http://github.com/x"), "plain http refused");
        Ok(!Hosts.Allowed("https://github.com.evil.com/x"), "look-alike host refused");
        Ok(!Hosts.Allowed("https://github.com@evil.com/x"), "user-info trick refused");
        Ok(!Hosts.Allowed("https://evil.com/github.com"), "other host refused");
        Ok(!Hosts.Allowed("https://github.com:8443/x"), "odd port refused");
        Ok(!Hosts.Allowed("https://api.github.com/x"), "API host not on the list");
        Ok(!Hosts.Allowed(null) && !Hosts.Allowed("github.com/x") && !Hosts.Allowed("file:///c:/x"), "not absolute https");
    }

    static void OfflineTests() {
        Rig r = new Rig();
        Ok(r.N.Calls == 0, "opening never goes online");
        Ok(r.D.Rows.Count == 3 && r.D.Rows[0].E.No == 1, "rows from the built-in catalog");
        Ok(r.Grav.Installed == null && r.Grav.Tag == null && !r.Grav.CanInstall, "nothing installable before Check");
        Ok(r.D.Install(r.Grav).Contains("Check the catalog") && r.N.Calls == 0, "Install before Check refuses without going online");
        // A cached catalog wins over the built-in one.
        FakeMachine m = new FakeMachine();
        m.Files[m.Root + @"\catalog.txt"] = Encoding.UTF8.GetBytes(Catalog + "4|GriefCounseling|Recycle Bin Grief Counseling|Loss.|revjmoney/grief|Grief.exe\n");
        Desk d = new Desk(new FakeNet(), m, Catalog);
        Ok(d.Rows.Count == 4 && d.Find("GriefCounseling") != null, "cached catalog used offline");
        // A broken cache falls back to the built-in one.
        m.Files[m.Root + @"\catalog.txt"] = Encoding.UTF8.GetBytes("garbage");
        Ok(new Desk(new FakeNet(), m, Catalog).Rows.Count == 3, "broken cache falls back");
    }

    static void InstallTests() {
        Rig r = new Rig(); r.Online();
        r.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);
        string said = r.D.Check();
        Ok(r.D.Checked && said.Contains("1 program is"), "check finds one release: " + said);
        Ok(r.N.Asked.Contains(Manifest.Url) && r.N.Asked.Contains(Release.LatestUrl("revjmoney/BigLetters95")), "check asked for catalog and each latest release");
        foreach (string u in r.N.Asked) Ok(Hosts.Allowed(u), "only GitHub asked: " + u);
        Ok(r.M.Exists(r.D.CachePath), "catalog cached");
        Ok(r.Grav.Latest == "0.1.0" && r.Grav.CanInstall, "gravity installable");
        Row big = r.D.Find("BigLetters95");
        Ok(big.NoRelease && !big.CanInstall, "no release yet");

        // Bad hash: nothing written.
        r.N.Bytes[Release.AssetUrl("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe")] = Encoding.ASCII.GetBytes("tampered");
        said = r.D.Install(r.Grav);
        Ok(said.Contains("did not match") && r.M.Count(r.M.Root) == 1 && r.M.Reg.Count == 0, "hash mismatch writes nothing");
        r.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);
        // Missing hash file: nothing written.
        r.N.Bytes.Remove(Release.AssetUrl("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe.sha256"));
        try { said = r.D.Install(r.Grav); } catch (NetException e) { said = e.Message; }
        Ok(said.Contains("404") && r.M.Reg.Count == 0, "missing hash file writes nothing");
        r.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);

        said = r.D.Install(r.Grav);
        string exe = r.GravDir + @"\GravityCompliance.exe";
        Ok(said.Contains("has been issued"), "install message: " + said);
        Ok(r.M.Exists(exe) && Encoding.ASCII.GetString(r.M.Read(exe)) == "MZ gravity 0.1.0" && !r.M.Exists(exe + ".new"), "exe in place, no .new left");
        Ok(r.M.RegGet(r.GravKey, "DisplayVersion") == "0.1.0" && r.M.RegGet(r.GravKey, "DisplayName") == "Gravity Compliance", "Add or Remove Programs entry");
        Ok(r.M.RegGet(r.GravKey, "UninstallString") == "\"" + r.M.Root + "\\OfficeFrontDesk.exe\" /uninstall GravityCompliance", "uninstall string calls the copied Front Desk");
        Ok(r.M.RegRaw(r.GravKey, "NoModify") is int && r.M.RegGet(r.GravKey, "Publisher") == "Rev. J. Money", "dword values and publisher");
        Ok(r.M.Exists(r.GravLnk) && Encoding.UTF8.GetString(r.M.Read(r.GravLnk)) == "LNK>" + exe, "Start Menu shortcut");
        Ok(r.M.Exists(r.M.Root + @"\OfficeFrontDesk.exe") && r.M.Exists(r.M.StartMenu + @"\The Office of Useless Software\Office Front Desk.lnk"), "Front Desk copied itself with a shortcut");
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") == null, "start at boot off by default");
        Ok(r.Grav.Installed == "0.1.0" && !r.Grav.CanInstall, "row shows installed, nothing to do");

        // Update while running: old exe kept.
        r.Publish("revjmoney/gravity-compliance", "v0.2.0", "GravityCompliance.exe", GravExe2);
        r.D.Check();
        Ok(r.Grav.CanInstall && r.Grav.Latest == "0.2.0", "update offered");
        r.M.LockedFiles.Add(exe); int asked = r.N.Calls;
        said = r.D.Install(r.Grav);
        Ok(said.Contains("still at its desk") && said.Contains("own menu") && r.N.Calls == asked, "running program: refused before downloading");
        Ok(Encoding.ASCII.GetString(r.M.Read(exe)) == "MZ gravity 0.1.0" && r.M.RegGet(r.GravKey, "DisplayVersion") == "0.1.0", "old version kept");
        r.M.LockedFiles.Clear();
        said = r.D.Install(r.Grav);
        Ok(said.Contains("updated to 0.2.0") && Encoding.ASCII.GetString(r.M.Read(exe)) == "MZ gravity 0.2.0" && r.M.RegGet(r.GravKey, "DisplayVersion") == "0.2.0", "update replaces exe and version");
        // Running from the installed copy: it does not copy over itself.
        r.M.Self = r.M.Root + @"\OfficeFrontDesk.exe";
        r.Publish("revjmoney/gravity-compliance", "v0.3.0", "GravityCompliance.exe", GravExe);
        r.D.Check(); r.D.Install(r.Grav);
        Ok(r.Grav.Installed == "0.3.0", "update from the installed Front Desk");
        // Catalog check that fails leaves the rows alone.
        r.N.Bytes.Remove(Manifest.Url);
        bool threw = false; try { r.D.Check(); } catch (NetException) { threw = true; }
        Ok(threw && r.D.Rows.Count == 3 && r.Grav.Installed == "0.3.0", "failed check keeps the menu");
    }

    static Rig Installed() {
        Rig r = new Rig(); r.Online();
        r.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);
        r.Publish("revjmoney/BigLetters95", "v0.1.0", "BigLetters95SP2.exe", Encoding.ASCII.GetBytes("MZ big"));
        r.D.Check(); r.D.Install(r.Grav); r.D.Install(r.D.Find("BigLetters95"));
        return r;
    }

    static void UninstallTests() {
        Rig r = Installed();
        r.D.SetBoot(r.Grav, true);
        string exe = r.GravDir + @"\GravityCompliance.exe";
        r.M.LockedFiles.Add(exe);
        string said = r.D.Uninstall("GravityCompliance");
        Ok(said.Contains("still at its desk") && r.M.Exists(exe) && r.M.RegGet(r.GravKey, "DisplayName") != null, "running program not uninstalled");
        r.M.LockedFiles.Clear();
        said = r.D.Uninstall("GravityCompliance");
        Ok(said.Contains("left the building") && !said.Contains("lights"), "uninstall message: " + said);
        Ok(r.M.Count(r.GravDir) == 0 && !r.M.Exists(r.GravLnk), "files and shortcut removed");
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") == null && !r.M.Reg.ContainsKey(r.GravKey), "boot entry and Add or Remove entry removed");
        Ok(r.Grav.Installed == null && r.M.Exists(r.D.SelfInstalled), "row back to not installed; Front Desk stays while others remain");
        Ok(r.D.Uninstall("GravityCompliance").Contains("no record"), "second uninstall is harmless");
        Ok(r.D.Uninstall("..\\x").Contains("form number"), "unsafe id refused");

        // Last one, with its folder already deleted by hand.
        r.M.DeleteDir(r.M.Root + @"\BigLetters95");
        said = r.D.Uninstall("BigLetters95");
        Ok(said.Contains("lights"), "last uninstall closes the Office");
        Ok(r.M.Count(r.M.Root) == 0 && r.M.Count(r.M.StartMenu) == 0 && r.M.Reg.Count == 0 || OnlyEmptyRun(r.M), "nothing left behind: " + string.Join(",", new List<string>(r.M.Files.Keys).ToArray()));
        Ok(r.M.Later.Count == 0 && r.M.Exists(r.M.Self), "Front Desk from Downloads deletes the copy directly, keeps itself");

        // Uninstalled from Add or Remove Programs (the installed copy): it deletes itself after exit.
        r = Installed(); r.M.Self = r.D.SelfInstalled;
        r.D.Uninstall("GravityCompliance"); r.D.Uninstall("BigLetters95");
        Ok(r.M.Later.Count == 1 && r.M.Later[0] == r.D.SelfInstalled, "installed copy deletes itself later");

        // A program dropped from the catalog can still be uninstalled, from its registry record alone.
        r = Installed();
        r.N.Bytes[Manifest.Url] = Encoding.UTF8.GetBytes("1|BigLetters95|BigLetters95|x|revjmoney/BigLetters95|BigLetters95SP2.exe\n");
        r.D.Check();
        Row gone = r.D.Find("GravityCompliance");
        Ok(gone != null && !gone.Known && gone.Installed == "0.1.0" && !gone.CanInstall, "dropped program still listed");
        Desk fresh = new Desk(new FakeNet(), r.M, "");
        Ok(fresh.Uninstall("GravityCompliance").Contains("left the building") && r.M.Count(r.GravDir) == 0, "uninstall with no catalog at all");
    }
    static bool OnlyEmptyRun(FakeMachine m) {
        foreach (var kv in m.Reg) if (kv.Key != Desk.RunKey || kv.Value.Count != 0) return false;
        return m.Count(m.Root) == 0 && m.Count(m.StartMenu) == 0;
    }

    static void BootTests() {
        // A row held from before an install still works afterwards (found by the real end-to-end run).
        Rig h = new Rig(); h.Online(); h.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);
        h.D.Check(); Row held = h.Grav; h.D.Install(held); h.D.SetBoot(held, true);
        Ok(held.Installed == "0.1.0" && h.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") != null && object.ReferenceEquals(held, h.Grav), "held row stays current");
        Rig r = Installed();
        string exe = r.GravDir + @"\GravityCompliance.exe";
        r.D.SetBoot(r.Grav, true);
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") == "\"" + exe + "\"", "boot entry quoted path");
        r.D.Refresh();
        Ok(r.Grav.Boot, "boot remembered");
        r.D.SetBoot(r.Grav, false);
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") == null && !r.Grav.Boot, "boot off");
        Row q = r.D.Find("Quillington");
        r.D.SetBoot(q, true);
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "Quillington") == null && !q.Boot, "no boot entry for a program not installed");
        // Update keeps boot on.
        r.D.SetBoot(r.Grav, true);
        r.Publish("revjmoney/gravity-compliance", "v0.2.0", "GravityCompliance.exe", GravExe2);
        r.D.Check(); r.D.Install(r.Grav);
        Ok(r.Grav.Boot && r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") != null, "update keeps boot");
    }

    static DeskForm Form(Rig r, FakeOffice o) {
        DeskForm f = new DeskForm(r.D, o); f.Sync = true;
        f.StartPosition = FormStartPosition.Manual; f.Location = new System.Drawing.Point(-30000, -30000); f.ShowInTaskbar = false;
        f.Show(); Application.DoEvents();
        return f;
    }
    static DeskForm.RowControls View(DeskForm f, string id) { foreach (DeskForm.RowControls v in f.RowViews) if (v.Row.E.Id == id) return v; return null; }

    // Pictures of the window for Rev: fresh, and after Check with one program installed.
    static void Shot(string dir) {
        Rig r = new Rig(); DeskForm f = Form(r, new FakeOffice()); Save(f, Path.Combine(dir, "desk_offline.png")); f.Close();
        r = Installed(); r.D.SetBoot(r.Grav, true);
        r.Publish("revjmoney/BigLetters95", "v0.2.0", "BigLetters95SP2.exe", Encoding.ASCII.GetBytes("MZ big 2"));
        r.Publish("revjmoney/quillingtons-desktop-companion", "v0.1.0", "Quillington.exe", Encoding.ASCII.GetBytes("MZ q"));
        f = Form(r, new FakeOffice()); f.CheckButton.PerformClick(); Application.DoEvents(); Save(f, Path.Combine(dir, "desk_checked.png")); f.Close();
    }
    static void Save(Form f, string path) {
        using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new System.Drawing.Rectangle(0, 0, f.Width, f.Height)); b.Save(path); }
    }

    static void FormTests() {
        Rig r = new Rig(); FakeOffice o = new FakeOffice();
        DeskForm f = Form(r, o);
        Ok(f.RowViews.Count == 3 && r.N.Calls == 0, "window opens offline with three rows");
        Ok(!View(f, "GravityCompliance").Act.Enabled && !View(f, "GravityCompliance").Boot.Enabled && !View(f, "GravityCompliance").Remove.Enabled, "nothing to press before Check");
        Ok(View(f, "GravityCompliance").Latest.Text == "?", "latest unknown");
        Ok(f.Holder && o.Holding == 1 && o.HoldCalls == 1, "holds the Office quit key");
        Ok(f.Said.Contains("Nothing has gone online"), "Doris greets");
        r.Online(); r.Publish("revjmoney/gravity-compliance", "v0.1.0", "GravityCompliance.exe", GravExe);
        f.CheckButton.PerformClick(); Application.DoEvents();
        Ok(r.D.Checked && View(f, "GravityCompliance").Act.Enabled && View(f, "GravityCompliance").Act.Text == "Install", "Check enables Install");
        Ok(View(f, "BigLetters95").Latest.Text == "none yet" && !View(f, "BigLetters95").Act.Enabled, "no release shown");
        View(f, "GravityCompliance").Act.PerformClick(); Application.DoEvents();
        Ok(r.Grav.Installed == "0.1.0" && View(f, "GravityCompliance").Installed.Text == "0.1.0" && View(f, "GravityCompliance").Remove.Enabled, "Install from the window");
        Ok(!View(f, "GravityCompliance").Act.Enabled && View(f, "GravityCompliance").Boot.Enabled && !View(f, "GravityCompliance").Boot.Checked, "boot box enabled, unticked");
        View(f, "GravityCompliance").Boot.Checked = true; Application.DoEvents();
        Ok(r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") != null && f.Said.Contains("report for duty"), "boot box writes the Run entry");
        bool asked = false; f.Confirm = delegate(Row x) { asked = true; return false; };
        View(f, "GravityCompliance").Remove.PerformClick(); Application.DoEvents();
        Ok(asked && r.Grav.Installed == "0.1.0", "uninstall asks, No keeps it");
        f.Confirm = delegate(Row x) { return true; };
        View(f, "GravityCompliance").Remove.PerformClick(); Application.DoEvents();
        Ok(r.Grav.Installed == null && r.M.Count(r.GravDir) == 0 && r.M.RegGet(Desk.RunKey, Desk.Prefix + "GravityCompliance") == null, "uninstall from the window");
        // Errors land in Doris's line, not a crash.
        r.N.Bytes.Remove(Manifest.Url);
        f.CheckButton.PerformClick(); Application.DoEvents();
        Ok(f.Said.Contains("404") && !f.Busy && f.CheckButton.Enabled, "network error shown, window usable");
        // Closing with X does not send anyone else home.
        f.Close(); Application.DoEvents();
        Ok(o.Broadcasts == 0 && o.Holding == 0 && o.Disposed, "close: no broadcast, key and mutex released");

        // Ctrl+Alt+Q: holder sends everyone home.
        o = new FakeOffice(); f = Form(new Rig(), o);
        SendMessage(f.Handle, 0x312, (IntPtr)95, IntPtr.Zero); Application.DoEvents();
        Ok(o.Broadcasts == 1 && f.IsDisposed && o.Holding == 0, "Ctrl+Alt+Q broadcasts and closes");
        // Another Office program holds the key: listen, and leave when told.
        o = new FakeOffice(); o.Held = true; f = Form(new Rig(), o);
        Ok(!f.Holder && o.Holding == 0, "listens when another program holds the key");
        SendMessage(f.Handle, 0xC0DE, IntPtr.Zero, IntPtr.Zero); Application.DoEvents();
        Ok(f.IsDisposed && o.Broadcasts == 0, "leaves on the broadcast");
    }
}

class LocalCatalog : INet {
    readonly RealNet real = new RealNet(); public List<string> Hops = new List<string>();
    public string GetText(string url) { if (url == Manifest.Url) return File.ReadAllText("catalog.txt"); Hops.Add(url); return real.GetText(url); }
    public byte[] GetBytes(string url) { Hops.Add(url); return real.GetBytes(url); }
    public string Location(string url) { Hops.Add(url); return real.Location(url); }
}

// Integration pass against the real disk and registry, in a temp folder and a throwaway HKCU key.
static class Real {
    public static int Run(string[] args) {
        string tmp = Path.Combine(Path.GetTempPath(), "frontdesk_real_" + Guid.NewGuid().ToString("N"));
        string reg = @"Software\OfficeFrontDeskTest\";
        RealMachine m = new RealMachine(Path.Combine(tmp, "Programs"), Path.Combine(tmp, "Start"), reg);
        int bad = 0;
        Action<bool, string> ok = delegate(bool b, string w) { Console.WriteLine((b ? "ok   " : "FAIL ") + w); if (!b) bad++; };
        try {
            FakeNet n = new FakeNet();
            byte[] exe = File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "where.exe"));
            n.Bytes[Manifest.Url] = Encoding.UTF8.GetBytes("1|Where|Where|A real exe for the test.|a/where|where.exe\n");
            n.Locs[Release.LatestUrl("a/where")] = "https://github.com/a/where/releases/tag/v0.1.0";
            n.Bytes[Release.AssetUrl("a/where", "v0.1.0", "where.exe")] = exe;
            n.Bytes[Release.AssetUrl("a/where", "v0.1.0", "where.exe.sha256")] = Encoding.ASCII.GetBytes(Release.Sha256(exe) + "  where.exe\n");
            Desk d = new Desk(n, m, "");
            d.Check();
            Console.WriteLine(d.Install(d.Find("Where")));
            string path = Path.Combine(tmp, @"Programs\Where\where.exe"), lnk = Path.Combine(tmp, @"Start\The Office of Useless Software\Where.lnk");
            ok(File.Exists(path), "exe written");
            ok(File.Exists(lnk) && new FileInfo(lnk).Length > 100, "real .lnk made");
            ok(File.Exists(Path.Combine(tmp, @"Programs\OfficeFrontDesk.exe")), "self copied");
            ok(m.RegGet(Desk.UninstallKey + "OfficeOfUselessSoftware.Where", "DisplayVersion") == "0.1.0", "registry written");
            d.SetBoot(d.Find("Where"), true);
            ok(m.RegGet(Desk.RunKey, "OfficeOfUselessSoftware.Where") == "\"" + path + "\"", "run value written (in the test key)");
            using (FileStream hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                ok(m.Locked(path), "open file reported locked");
                ok(d.Uninstall("Where").Contains("still at its desk") && File.Exists(path), "locked: nothing removed");
            }
            ok(!m.Locked(path), "closed file not locked");
            Console.WriteLine(d.Uninstall("Where"));
            ok(!Directory.Exists(Path.Combine(tmp, "Programs")) && !Directory.Exists(Path.Combine(tmp, @"Start\The Office of Useless Software")), "all files gone");
            ok(m.RegSubKeys(Desk.UninstallKey).Count == 0 && m.RegGet(Desk.RunKey, "OfficeOfUselessSoftware.Where") == null, "registry clean");
            if (args.Length > 1 && args[1] == "/selfdel") {
                string dir = Path.Combine(tmp, "Self"), f = Path.Combine(dir, "OfficeFrontDesk.exe");
                Directory.CreateDirectory(dir); File.Copy(Path.Combine(Environment.SystemDirectory, "where.exe"), f);
                m.DeleteSelfLater(f, dir); System.Threading.Thread.Sleep(5000);
                ok(!File.Exists(f) && !Directory.Exists(dir), "hidden cmd removed the copy and its folder");
            }
            if (args.Length > 1 && args[1] == "/e2e") {
                // The real GitHub release, real download hosts; only the catalog comes from the local file (not pushed yet).
                LocalCatalog net = new LocalCatalog(); RealMachine m2 = new RealMachine(Path.Combine(tmp, "P2"), Path.Combine(tmp, "S2"), reg);
                Desk d2 = new Desk(net, m2, "");
                Console.WriteLine(d2.Check());
                Row g = d2.Find("GravityCompliance");
                ok(g != null && g.Latest != null && g.CanInstall, "real latest release found: " + (g == null ? "-" : g.Latest));
                Console.WriteLine(d2.Install(g));
                string gexe = Path.Combine(tmp, @"P2\GravityCompliance\GravityCompliance.exe");
                ok(File.Exists(gexe) && Release.Sha256(File.ReadAllBytes(gexe)) == Release.HashFromFile(net.GetBytes(Release.AssetUrl(g.E.Repo, g.Tag, "GravityCompliance.exe.sha256"))), "downloaded exe matches published hash");
                foreach (string u in net.Hops) ok(Hosts.Allowed(u), "asked only GitHub: " + u);
                d2.SetBoot(g, true);
                ok(m2.RegGet(Desk.RunKey, "OfficeOfUselessSoftware.GravityCompliance") != null, "boot value (test key)");
                using (new FileStream(gexe, FileMode.Open, FileAccess.Read, FileShare.Read)) ok(d2.Uninstall("GravityCompliance").Contains("still at its desk"), "held file refuses uninstall");
                Console.WriteLine(d2.Uninstall("GravityCompliance"));
                ok(!Directory.Exists(Path.Combine(tmp, "P2")) && m2.RegSubKeys(Desk.UninstallKey).Count == 0, "clean after uninstall");
            }
            if (args.Length > 1 && args[1] == "/net") {
                RealNet net = new RealNet();
                string loc = net.Location(Release.LatestUrl("cli/cli"));
                ok(Release.TagFromLocation(loc, "cli/cli") != null, "real GitHub latest redirect: " + loc);
                ok(Release.TagFromLocation(net.Location(Release.LatestUrl("revjmoney/gravity-compliance")), "revjmoney/gravity-compliance") == null, "real repo with no release");
                try { ok(Manifest.Parse(net.GetText(Manifest.Url)).Count > 0, "catalog fetched"); } catch (NetException e) { Console.WriteLine("note catalog: " + e.Message); }
                bool refused = false; try { net.GetText("https://example.com/"); } catch (NetException) { refused = true; }
                ok(refused, "non-GitHub refused");
            }
        } catch (Exception e) { Console.WriteLine("FAIL " + e); bad++; }
        finally {
            try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\OfficeFrontDeskTest", false); } catch (Exception) { }
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception) { }
        }
        Console.WriteLine(bad == 0 ? "real: all ok" : "real: " + bad + " failed");
        return bad == 0 ? 0 : 1;
    }
}
