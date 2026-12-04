using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// One program in the catalog.
public class Entry {
    public int No; public string Id, Name, Department, Repo, Exe, Forget = "";
}

// catalog.txt: No|Id|Name|Department|Repo|Exe|Forget. Anything that does not look right is skipped.
public static class Manifest {
    public const string Url = "https://raw.githubusercontent.com/revjmoney/office-of-useless-software/main/catalog.txt";
    static readonly Regex IdRx = new Regex("^[A-Za-z0-9]{1,40}$"),
        RepoRx = new Regex("^[A-Za-z0-9_-][A-Za-z0-9._-]*/[A-Za-z0-9_-][A-Za-z0-9._-]*$"),
        ExeRx = new Regex("^[A-Za-z0-9_-][A-Za-z0-9._-]*\\.exe$", RegexOptions.IgnoreCase),
        ForgetRx = new Regex("^/[a-z]{1,20}$");

    public static bool SafeId(string s) { return s != null && IdRx.IsMatch(s); }

    public static List<Entry> Parse(string text) {
        List<Entry> l = new List<Entry>();
        if (string.IsNullOrEmpty(text)) return l;
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in text.TrimStart('﻿').Split('\n')) {
            string t = raw.Trim();
            if (t.Length == 0 || t[0] == '#') continue;
            string[] p = t.Split('|');
            if (p.Length < 6) continue;
            for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();
            int no;
            if (!int.TryParse(p[0], out no) || no < 1) continue;
            if (!SafeId(p[1]) || p[2].Length == 0 || p[2].Length > 80 || p[3].Length > 200) continue;
            if (!RepoRx.IsMatch(p[4]) || p[4].Contains("..") || !ExeRx.IsMatch(p[5])) continue;
            if (!seen.Add(p[1])) continue;
            Entry e = new Entry();
            e.No = no; e.Id = p[1]; e.Name = p[2]; e.Department = p[3]; e.Repo = p[4]; e.Exe = p[5];
            if (p.Length > 6 && ForgetRx.IsMatch(p[6])) e.Forget = p[6];
            l.Add(e);
        }
        l.Sort(delegate(Entry a, Entry b) { return a.No.CompareTo(b.No); });
        return l;
    }
}

// GitHub Release addresses and the SHA-256 check.
public static class Release {
    static readonly Regex TagRx = new Regex("^[A-Za-z0-9._-]{1,40}$"), HashRx = new Regex("^\\s*([0-9a-fA-F]{64})(\\s|$)");

    public static string LatestUrl(string repo) { return "https://github.com/" + repo + "/releases/latest"; }
    public static string AssetUrl(string repo, string tag, string file) { return "https://github.com/" + repo + "/releases/download/" + tag + "/" + file; }

    // github.com/<repo>/releases/latest points at .../releases/tag/<tag>, or at .../releases when there is no release yet.
    public static string TagFromLocation(string location, string repo) {
        if (location == null) return null;
        string prefix = "https://github.com/" + repo + "/releases/tag/";
        if (!location.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        string tag = Uri.UnescapeDataString(location.Substring(prefix.Length));
        if (tag == "." || tag == ".." || !TagRx.IsMatch(tag)) return null;
        return tag;
    }

    public static string Version(string tag) {
        if (tag == null) return null;
        return tag.Length > 1 && (tag[0] == 'v' || tag[0] == 'V') && char.IsDigit(tag[1]) ? tag.Substring(1) : tag;
    }

    // A sha256sum line ("<64 hex>  name"), in ASCII, UTF-8 or UTF-16 (PowerShell 5 likes to write UTF-16).
    public static string HashFromFile(byte[] data) {
        if (data == null || data.Length == 0 || data.Length > 4096) return null;
        string s;
        if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE) s = Encoding.Unicode.GetString(data, 2, data.Length - 2);
        else if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF) s = Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2);
        else s = Encoding.UTF8.GetString(data).TrimStart('﻿');
        Match m = HashRx.Match(s);
        return m.Success ? m.Groups[1].Value.ToLowerInvariant() : null;
    }

    public static string Sha256(byte[] data) {
        using (SHA256 h = SHA256.Create()) {
            StringBuilder sb = new StringBuilder(64);
            foreach (byte b in h.ComputeHash(data)) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
