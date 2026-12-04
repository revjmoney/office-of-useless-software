using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// The shared Office quit key. Tests use a fake.
public interface IOffice : IDisposable {
    bool RegisterQuit(IntPtr h);
    void UnregisterQuit(IntPtr h);
    bool OfficeHolds();
    void HoldOffice();
    void BroadcastLeave();
    int LeaveMessage { get; }
}

public class RealOffice : IOffice {
    public const string OfficeMutex = "Local\\OfficeOfUselessSoftware.QuitKey", OfficeLeave = "OfficeOfUselessSoftware.Leave";
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    Mutex office; readonly int leave;
    public RealOffice() { leave = RegisterWindowMessage(OfficeLeave); }
    public bool RegisterQuit(IntPtr h) { return RegisterHotKey(h, 95, 0x4003, 0x51); }
    public void UnregisterQuit(IntPtr h) { UnregisterHotKey(h, 95); }
    public bool OfficeHolds() { Mutex x; if (Mutex.TryOpenExisting(OfficeMutex, out x)) { x.Dispose(); return true; } return false; }
    public void HoldOffice() { if (office == null) office = new Mutex(false, OfficeMutex); }
    public void BroadcastLeave() { PostMessage((IntPtr)0xFFFF, leave, IntPtr.Zero, IntPtr.Zero); }
    public int LeaveMessage { get { return leave; } }
    public void Dispose() { if (office != null) { office.Dispose(); office = null; } }
}

// The window: one row per program, a Check button, and Doris.
public class DeskForm : Form {
    public readonly Desk Desk; readonly IOffice office;
    public bool Holder, Busy, Sync;   // Sync: tests run the work inline
    public string Said = "";
    readonly float k;
    readonly Panel list = new Panel();
    readonly Label doris = new Label();
    public readonly Button CheckButton = new Button(), CloseButton = new Button();
    readonly System.Windows.Forms.Timer retry = new System.Windows.Forms.Timer();
    public readonly List<RowControls> RowViews = new List<RowControls>();

    public class RowControls { public Row Row; public Label Installed, Latest; public CheckBox Boot; public Button Act, Remove; }

    static readonly Color Paper = Color.FromArgb(192, 192, 192), Navy = Color.FromArgb(0, 0, 128);
    const int W = 720;

    public DeskForm(Desk desk, IOffice office) {
        Desk = desk; this.office = office;
        using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
        Text = "The Office of Useless Software: Front Desk";
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Paper; Font = new Font("Tahoma", 8.25f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

        Label banner = new Label();
        banner.Text = "  THE OFFICE OF USELESS SOFTWARE  ·  FRONT DESK  ·  WINDOW 1 OF 1";
        banner.BackColor = Navy; banner.ForeColor = Color.White; banner.Font = new Font("Tahoma", 9f, FontStyle.Bold);
        banner.TextAlign = ContentAlignment.MiddleLeft; banner.SetBounds(0, 0, S(W), S(26));
        Controls.Add(banner);

        string[] heads = { "No.", "Program", "Installed", "Latest", "Boot" };
        int[] hx = { 10, 44, 370, 440, 512 };
        for (int i = 0; i < heads.Length; i++) {
            Label h = new Label(); h.Text = heads[i]; h.Font = new Font("Tahoma", 8.25f, FontStyle.Bold);
            h.SetBounds(S(hx[i]), S(34), S(i == 1 ? 200 : 60), S(16)); Controls.Add(h);
        }
        list.SetBounds(S(4), S(52), S(W - 8), S(60)); list.BorderStyle = BorderStyle.Fixed3D; list.BackColor = Color.FromArgb(212, 208, 200); list.AutoScroll = true;
        Controls.Add(list);

        CheckButton.Text = "Check the catalog"; CheckButton.Click += delegate { Work(Desk.Check); };
        CloseButton.Text = "Close"; CloseButton.Click += delegate { Close(); };
        doris.ForeColor = Color.Black; doris.Font = new Font("Tahoma", 8.25f, FontStyle.Italic);
        Controls.Add(CheckButton); Controls.Add(CloseButton); Controls.Add(doris);
        Say("Take a number. Nothing has gone online. Press Check the catalog when you are ready, and only then.");
        Rebuild();

        retry.Interval = 5000; retry.Tick += delegate { TakeQuitKey(); };
        HandleCreated += delegate { TakeQuitKey(); if (!Holder) retry.Start(); };
        FormClosed += delegate { retry.Stop(); if (Holder) { office.UnregisterQuit(Handle); Holder = false; } office.Dispose(); };
    }
    int S(int v) { return (int)Math.Round(v * k); }

    void Say(string s) { Said = s; doris.Text = "Doris: “" + s + "”"; }

    // The rows, rebuilt after every operation.
    public void Rebuild() {
        list.SuspendLayout();
        foreach (Control c in list.Controls) c.Dispose();
        list.Controls.Clear(); RowViews.Clear();
        int y = 4, rh = 46;
        foreach (Row r in Desk.Rows) {
            RowControls v = new RowControls(); v.Row = r; Row row = r;
            Lbl(r.Known ? r.E.No.ToString() : "-", 6, y, 30, FontStyle.Bold);
            Lbl(r.E.Name, 40, y, 320, FontStyle.Bold);
            Label dept = Lbl(r.E.Department, 40, y + 17, 320, FontStyle.Regular); dept.ForeColor = Color.FromArgb(64, 64, 64); dept.Height = S(26);
            v.Installed = Lbl(r.Installed ?? "–", 366, y, 66, FontStyle.Regular);
            v.Latest = Lbl(!Desk.Checked || !r.Known ? "?" : r.NoRelease ? "none yet" : r.Latest, 436, y, 66, FontStyle.Regular);
            v.Boot = new CheckBox(); v.Boot.Checked = r.Boot; v.Boot.Enabled = r.Installed != null && !Busy;
            v.Boot.SetBounds(S(514), S(y - 2), S(20), S(20)); list.Controls.Add(v.Boot);
            v.Boot.CheckedChanged += delegate { if (row.Boot != v.Boot.Checked) Boot(row, v.Boot.Checked); };
            v.Act = new Button(); v.Act.Text = r.Installed == null ? "Install" : r.Known && Desk.Checked && r.Latest == r.Installed ? "Up to date" : "Update";
            v.Act.Enabled = !Busy && r.CanInstall;
            v.Act.SetBounds(S(544), S(y - 4), S(76), S(24)); list.Controls.Add(v.Act);
            v.Act.Click += delegate { Work(delegate { return Desk.Install(row); }); };
            v.Remove = new Button(); v.Remove.Text = "Uninstall"; v.Remove.Enabled = !Busy && r.Installed != null;
            v.Remove.SetBounds(S(624), S(y - 4), S(76), S(24)); list.Controls.Add(v.Remove);
            v.Remove.Click += delegate { AskUninstall(row); };
            RowViews.Add(v);
            y += rh;
        }
        list.ResumeLayout();
        int listH = Math.Min(y + 4, rh * 7 + 8);
        list.Height = S(listH);
        int by = 52 + listH + 10;
        CheckButton.SetBounds(S(8), S(by), S(130), S(26)); CheckButton.Enabled = !Busy;
        CloseButton.SetBounds(S(W - 88), S(by), S(80), S(26));
        doris.SetBounds(S(146), S(by - 2), S(W - 240), S(34));
        ClientSize = new Size(S(W), S(by + 40));
    }
    Label Lbl(string text, int x, int y, int w, FontStyle st) {
        Label l = new Label(); l.Text = text; l.AutoEllipsis = true; l.SetBounds(S(x), S(y), S(w), S(16));
        if (st != FontStyle.Regular) l.Font = new Font("Tahoma", 8.25f, st);
        list.Controls.Add(l); return l;
    }

    void Boot(Row r, bool on) {
        try { Desk.SetBoot(r, on); Say(on ? r.E.Name + " will report for duty when Windows starts." : r.E.Name + " will no longer report for duty at boot."); }
        catch (Exception e) { Say("The start-at-boot form could not be filed: " + e.Message); BeginInvoke(new Action(Rebuild)); }
    }

    public Func<Row, bool> Confirm;   // tests replace the Yes/No box
    void AskUninstall(Row r) {
        string q = "Uninstall " + r.E.Name + "? Its folder, Start Menu shortcut, start-at-boot entry and Add or Remove Programs entry will be removed. " + Desk.Forget(r);
        bool yes = Confirm != null ? Confirm(r) : MessageBox.Show(this, q, "Front Desk", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        if (yes) { string id = r.E.Id; Work(delegate { return Desk.Uninstall(id); }); }
    }

    // Network and file work happen off the window's thread; one thing at a time.
    public void Work(Func<string> job) {
        if (Busy) return;
        Busy = true; Say("One moment. Doris is stamping."); Rebuild();
        if (Sync) { Done(Run(job)); return; }
        Thread t = new Thread(delegate() {
            string msg = Run(job);
            try { BeginInvoke(new Action(delegate { Done(msg); })); } catch (Exception) { }
        });
        t.IsBackground = true; t.Start();
    }
    static string Run(Func<string> job) {
        try { return job(); }
        catch (NetException e) { return e.Message; }
        catch (Exception e) { return "Something went wrong, and Doris has written it down: " + e.Message; }
    }
    void Done(string msg) { if (IsDisposed) return; Busy = false; Say(msg); Rebuild(); }

    // Ctrl+Alt+Q: the first Office program holds the key; the holder tells every other one to leave.
    void TakeQuitKey() {
        if (Holder || IsDisposed) return;
        if (!office.OfficeHolds() && office.RegisterQuit(Handle)) { office.HoldOffice(); Holder = true; retry.Stop(); }
    }
    public void Quit() { if (Holder) office.BroadcastLeave(); Close(); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == 95) { Quit(); return; }
        if (office != null && office.LeaveMessage != 0 && m.Msg == office.LeaveMessage) { Close(); return; }
        base.WndProc(ref m);
    }
}

static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    public static string Embedded() {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.txt"))
            if (s == null) return ""; else using (StreamReader r = new StreamReader(s)) return r.ReadToEnd();
    }
    [STAThread]
    static int Main(string[] args) {
        try { SetProcessDPIAware(); } catch (Exception) { }
        Application.EnableVisualStyles(); OfficeIcon.UseForWindows();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { MessageBox.Show("The Front Desk has closed early: " + e.Exception.Message, "Front Desk"); Environment.Exit(1); };
        Desk desk = new Desk(new RealNet(), new RealMachine(null, null, null), Embedded());
        if (args.Length >= 2 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) {
            Row r = desk.Find(args[1]);
            string name = r != null ? r.E.Name : args[1];
            string forget = r != null ? " " + desk.Forget(r) : "";
            if (MessageBox.Show("Uninstall " + name + "?" + forget, "Front Desk", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 0;
            MessageBox.Show(desk.Uninstall(args[1]), "Front Desk");
            return 0;
        }
        bool mine;
        using (Mutex one = new Mutex(true, @"Local\OfficeFrontDesk", out mine)) {
            if (!mine) { MessageBox.Show("The Front Desk is already open. Please take a number.", "Front Desk"); return 0; }
            Application.Run(new DeskForm(desk, new RealOffice()));
        }
        return 0;
    }
}
