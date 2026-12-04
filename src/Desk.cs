using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// One line of the menu.
public class Row {
    public Entry E;
    public bool Known;           // in the catalog (false: installed earlier, since dropped from the catalog)
    public string Installed;     // version, or null
    public string Tag, Latest;   // from GitHub, after Check
    public bool NoRelease, Boot;
    public bool CanInstall { get { return Known && Tag != null && Installed != Latest; } }
}

// What the Front Desk does, with no window attached.
public class Desk {
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\",
        RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Prefix = "OfficeOfUselessSoftware.",
        MenuFolder = "The Office of Useless Software", SelfName = "OfficeFrontDesk.exe", SelfLink = "Office Front Desk.lnk";

    readonly INet net; readonly IMachine m; readonly string embedded;
    List<Entry> entries = new List<Entry>();
    public List<Row> Rows = new List<Row>();
    public bool Checked;

    // Builds the menu from what is on this PC. Never touches the network.
    public Desk(INet net, IMachine machine, string embeddedCatalog) {
        this.net = net; m = machine; embedded = embeddedCatalog;
        string cached = null;
        try { if (m.Exists(CachePath)) cached = Encoding.UTF8.GetString(m.Read(CachePath)); } catch (Exception) { }
        entries = Manifest.Parse(cached);
        if (entries.Count == 0) entries = Manifest.Parse(embedded);
        Refresh();
    }

    public string CachePath { get { return Path.Combine(m.Root, "catalog.txt"); } }
    public string SelfInstalled { get { return Path.Combine(m.Root, SelfName); } }
    public string MenuDir { get { return Path.Combine(m.StartMenu, MenuFolder); } }
    public string Dir(string id) { return Path.Combine(m.Root, id); }
    public string ExePath(Entry e) { return Path.Combine(Dir(e.Id), e.Exe); }
    public string LinkPath(string name) { return Path.Combine(MenuDir, FileName(name) + ".lnk"); }
    static string Key(string id) { return UninstallKey + Prefix + id; }

    static string FileName(string s) {
        StringBuilder b = new StringBuilder();
        foreach (char c in s) b.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 ? '_' : c);
        return b.ToString().Trim();
    }

    // Rebuilds the rows from the catalog and the registry, keeping what Check learned.
    public void Refresh() {
        Dictionary<string, Row> old = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);
        foreach (Row r in Rows) old[r.E.Id] = r;
        List<Row> rows = new List<Row>();
        HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Entry e in entries) { rows.Add(MakeRow(e, true, old)); ids.Add(e.Id); }
        // Installed earlier but no longer in the catalog: still listed, so it can be uninstalled.
        foreach (string sub in m.RegSubKeys(UninstallKey)) {
            if (!sub.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) continue;
            string id = sub.Substring(Prefix.Length);
            if (!Manifest.SafeId(id) || ids.Contains(id)) continue;
            Entry e = FromRegistry(id);
            if (e != null) { rows.Add(MakeRow(e, false, old)); ids.Add(id); }
        }
        Rows = rows;
    }
    Row MakeRow(Entry e, bool known, Dictionary<string, Row> old) {
        // The same Row object is kept for the same program, so a row held by the window never goes stale.
        Row o, r;
        bool same = old.TryGetValue(e.Id, out o) && o.E.Repo == e.Repo;
        if (old.TryGetValue(e.Id, out o)) r = o; else r = new Row();
        if (!same) { r.Tag = null; r.Latest = null; r.NoRelease = false; }
        r.E = e; r.Known = known;
        r.Installed = m.RegGet(Key(e.Id), "DisplayVersion");
        r.Boot = r.Installed != null && m.RegGet(RunKey, Prefix + e.Id) != null;
        return r;
    }
    Entry FromRegistry(string id) {
        string k = Key(id), name = m.RegGet(k, "DisplayName"), exe = m.RegGet(k, "OfficeExe");
        if (name == null) return null;
        Entry e = new Entry(); e.No = 999; e.Id = id; e.Name = name; e.Exe = exe ?? ""; e.Repo = m.RegGet(k, "OfficeRepo") ?? "";
        e.Department = "No longer in the catalog."; e.Forget = m.RegGet(k, "OfficeForget") ?? "";
        return e;
    }
    public Row Find(string id) { foreach (Row r in Rows) if (string.Equals(r.E.Id, id, StringComparison.OrdinalIgnoreCase)) return r; return null; }

    // The only place the menu goes online: the catalog, then where each program's latest release is.
    public string Check() {
        string text = net.GetText(Manifest.Url);
        List<Entry> es = Manifest.Parse(text);
        if (es.Count == 0) throw new NetException("The catalog came back blank. Doris has filed a complaint.");
        entries = es;
        try { m.Write(CachePath, Encoding.UTF8.GetBytes(text)); } catch (Exception) { }
        Refresh();
        int news = 0;
        foreach (Row r in Rows) {
            if (!r.Known) continue;
            r.Tag = Release.TagFromLocation(net.Location(Release.LatestUrl(r.E.Repo)), r.E.Repo);
            r.Latest = Release.Version(r.Tag); r.NoRelease = r.Tag == null;
            if (r.CanInstall) news++;
        }
        Checked = true;
        return news == 0 ? "The catalog has been checked. Nothing new has been issued. As expected."
            : "The catalog has been checked. " + news + (news == 1 ? " program is" : " programs are") + " awaiting your signature.";
    }

    // Install or update. Nothing is written until the download matches its published SHA-256.
    public string Install(Row r) {
        if (!r.Known || r.Tag == null) return "Please press Check the catalog first. Doris cannot issue what she has not seen.";
        string exe = ExePath(r.E);
        if (m.Locked(exe)) return Running(r.E.Name);
        string want = Release.HashFromFile(net.GetBytes(Release.AssetUrl(r.E.Repo, r.Tag, r.E.Exe + ".sha256")));
        if (want == null) return r.E.Name + " " + r.Latest + " has no readable SHA-256 file. Nothing was installed.";
        byte[] data = net.GetBytes(Release.AssetUrl(r.E.Repo, r.Tag, r.E.Exe));
        if (Release.Sha256(data) != want) return "The download of " + r.E.Name + " did not match its SHA-256. Nothing was installed.";
        string tmp = exe + ".new";
        m.Write(tmp, data);
        try { m.Move(tmp, exe); }
        catch (Exception) { try { m.Delete(tmp); } catch (Exception) { } return Running(r.E.Name); }
        bool update = r.Installed != null;
        CopySelf();
        string k = Key(r.E.Id);
        m.RegSet(k, "DisplayName", r.E.Name);
        m.RegSet(k, "DisplayVersion", r.Latest);
        m.RegSet(k, "Publisher", "Rev. J. Money");
        m.RegSet(k, "InstallLocation", Dir(r.E.Id));
        m.RegSet(k, "DisplayIcon", exe);
        m.RegSet(k, "UninstallString", "\"" + SelfInstalled + "\" /uninstall " + r.E.Id);
        m.RegSet(k, "URLInfoAbout", "https://github.com/" + r.E.Repo);
        m.RegSet(k, "NoModify", 1);
        m.RegSet(k, "NoRepair", 1);
        m.RegSet(k, "EstimatedSize", data.Length / 1024 + 1);
        m.RegSet(k, "OfficeExe", r.E.Exe);
        m.RegSet(k, "OfficeRepo", r.E.Repo);
        m.RegSet(k, "OfficeForget", r.E.Forget);
        m.Shortcut(LinkPath(r.E.Name), exe, r.E.Department);
        if (r.Boot) m.RegSet(RunKey, Prefix + r.E.Id, "\"" + exe + "\"");
        Refresh();
        return update ? r.E.Name + " has been updated to " + r.Latest + ". The old one has been shredded."
            : r.E.Name + " " + r.Latest + " has been issued. You will find it in the Start Menu, under " + MenuFolder + ".";
    }

    // The Front Desk keeps a copy of itself next to the programs, so Add or Remove Programs can call it.
    void CopySelf() {
        string to = SelfInstalled, from = m.SelfPath;
        if (string.IsNullOrEmpty(from) || string.Equals(Path.GetFullPath(from), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) return;
        try {
            if (m.Locked(to)) return;
            m.Write(to, m.Read(from));
            m.Shortcut(Path.Combine(MenuDir, SelfLink), to, "Install, update and remove Office programs.");
        } catch (Exception) { }
    }

    static string Running(string name) {
        return name + " is still at its desk. Please close it from its own menu first, then try again. (Ctrl+Alt+Q also works, but it sends the Front Desk home too.)";
    }

    public void SetBoot(Row r, bool on) {
        if (on && r.Installed == null) return;
        if (on) m.RegSet(RunKey, Prefix + r.E.Id, "\"" + ExePath(r.E) + "\"");
        else m.RegDelete(RunKey, Prefix + r.E.Id);
        r.Boot = on;
    }

    public string Forget(Row r) {
        return r.E.Forget == "" ? "Its own saved records stay where they are."
            : "Its own saved records stay where they are. To shred them first, run it once with " + r.E.Forget + ".";
    }

    // Removes the program folder, its shortcut, its start-at-boot entry and its Add or Remove Programs entry.
    // Files go first: if they cannot, nothing else is touched, so the record survives for another try.
    public string Uninstall(string id) {
        if (!Manifest.SafeId(id)) return "Doris does not recognise that form number.";
        Row r = Find(id);
        string k = Key(id), name = m.RegGet(k, "DisplayName"), exeName = m.RegGet(k, "OfficeExe");
        if (name == null && (r == null || !m.Exists(ExePath(r.E)))) return "There is no record of that program being installed.";
        if (name == null) name = r.E.Name;
        if (exeName == null && r != null) exeName = r.E.Exe;
        if (!string.IsNullOrEmpty(exeName) && m.Locked(Path.Combine(Dir(id), exeName))) return Running(name);
        try { m.DeleteDir(Dir(id)); }
        catch (Exception) { return Running(name); }
        Attempt(delegate { m.Delete(LinkPath(name)); });
        Attempt(delegate { m.RegDelete(RunKey, Prefix + id); });
        Attempt(delegate { m.RegDeleteKey(k); });
        bool last = true;
        foreach (string s in m.RegSubKeys(UninstallKey)) if (s.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) last = false;
        if (last) CloseOffice();
        Refresh();
        return name + " has left the building." + (last ? " The Office is now empty. Doris has turned off the lights." : "");
    }
    static void Attempt(Action a) { try { a(); } catch (Exception) { } }

    // The last program is gone: remove the Start Menu folder, the cached catalog and the Front Desk's own copy.
    void CloseOffice() {
        Attempt(delegate { m.DeleteDir(MenuDir); });
        Attempt(delegate { m.Delete(CachePath); });
        bool runningCopy = !string.IsNullOrEmpty(m.SelfPath)
            && string.Equals(Path.GetFullPath(m.SelfPath), Path.GetFullPath(SelfInstalled), StringComparison.OrdinalIgnoreCase);
        if (runningCopy) Attempt(delegate { m.DeleteSelfLater(SelfInstalled, m.Root); });
        else Attempt(delegate { m.Delete(SelfInstalled); m.DeleteDir(m.Root); });
    }
}
