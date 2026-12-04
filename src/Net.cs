using System;
using System.IO;
using System.Net;

public class NetException : Exception { public NetException(string m) : base(m) { } }

// The only network the Office has. Used only after a click. Tests use a fake.
public interface INet {
    string GetText(string url);
    byte[] GetBytes(string url);
    // Where the address redirects to, without going there. Null when it does not redirect.
    string Location(string url);
}

public static class Hosts {
    static readonly string[] Ok = { "github.com", "raw.githubusercontent.com", "objects.githubusercontent.com", "release-assets.githubusercontent.com" };
    public static bool Allowed(string url) {
        Uri u;
        if (url == null || !Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        if (u.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(u.UserInfo) || !u.IsDefaultPort) return false;
        return Array.IndexOf(Ok, u.Host.ToLowerInvariant()) >= 0;
    }
}

public class RealNet : INet {
    public const int MaxBytes = 64 * 1024 * 1024, MaxHops = 5;
    static RealNet() {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch (Exception) { }
    }
    public string GetText(string url) { return System.Text.Encoding.UTF8.GetString(GetBytes(url)); }
    public byte[] GetBytes(string url) { string loc; return Fetch(url, true, out loc); }
    public string Location(string url) { string loc; Fetch(url, false, out loc); return loc; }

    // Redirects are followed by hand so every hop is checked against the GitHub list before it is contacted.
    static byte[] Fetch(string url, bool follow, out string location) {
        location = null;
        for (int hop = 0; hop <= MaxHops; hop++) {
            if (!Hosts.Allowed(url)) throw new NetException("Doris refuses to visit " + Describe(url) + ". The Front Desk only talks to GitHub.");
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.AllowAutoRedirect = false; req.UserAgent = "OfficeFrontDesk"; req.Timeout = 30000; req.ReadWriteTimeout = 60000;
            HttpWebResponse r;
            try { r = (HttpWebResponse)req.GetResponse(); }
            catch (WebException e) {
                r = e.Response as HttpWebResponse;
                if (r == null) throw new NetException("GitHub could not be reached (" + e.Status + "). Is this PC online?");
            }
            using (r) {
                int code = (int)r.StatusCode;
                if (code >= 300 && code < 400) {
                    string loc = r.Headers["Location"];
                    if (string.IsNullOrEmpty(loc)) throw new NetException("GitHub sent a redirect with no address.");
                    string next = new Uri(new Uri(url), loc).AbsoluteUri;
                    if (!follow) { location = next; return null; }
                    url = next; continue;
                }
                if (!follow) return null;
                if (code != 200) throw new NetException("GitHub answered " + code + " for " + Describe(url) + ".");
                using (Stream s = r.GetResponseStream()) using (MemoryStream ms = new MemoryStream()) {
                    byte[] buf = new byte[65536]; int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) {
                        ms.Write(buf, 0, n);
                        if (ms.Length > MaxBytes) throw new NetException("That download is far too large for an Office program.");
                    }
                    return ms.ToArray();
                }
            }
        }
        throw new NetException("GitHub redirected too many times.");
    }
    static string Describe(string url) { Uri u; return Uri.TryCreate(url, UriKind.Absolute, out u) ? u.Scheme + "://" + u.Host : "that address"; }
}
