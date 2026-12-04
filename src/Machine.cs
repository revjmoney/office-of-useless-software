using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

// Every file, registry and shortcut change the Front Desk makes. Registry is HKCU only. Tests use a fake.
public interface IMachine {
    string Root { get; }          // %LOCALAPPDATA%\Programs\OfficeOfUselessSoftware
    string StartMenu { get; }     // %APPDATA%\Microsoft\Windows\Start Menu\Programs
    string SelfPath { get; }      // the Front Desk exe that is running
    bool Exists(string path);
    byte[] Read(string path);
    void Write(string path, byte[] data);
    void Move(string from, string to);        // replaces the target
    void Delete(string path);                  // no error if missing
    void DeleteDir(string path);               // recursive, no error if missing
    bool Locked(string path);                  // exists and cannot be opened for writing (a running program)
    string RegGet(string key, string name);
    void RegSet(string key, string name, object value);   // int is a DWORD, anything else a string
    void RegDelete(string key, string name);
    void RegDeleteKey(string key);
    List<string> RegSubKeys(string key);
    void Shortcut(string lnk, string target, string description);
    void DeleteSelfLater(string exe, string dir);         // after this process exits
}

public class RealMachine : IMachine {
    readonly string root, menu, self, regBase;
    // root, menu and regBase can point somewhere harmless for the integration check.
    public RealMachine(string root, string menu, string regBase) {
        this.root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "OfficeOfUselessSoftware");
        this.menu = menu ?? Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        this.regBase = regBase ?? "";
        self = Assembly.GetEntryAssembly() != null ? Assembly.GetEntryAssembly().Location : "";
    }
    public string Root { get { return root; } }
    public string StartMenu { get { return menu; } }
    public string SelfPath { get { return self; } }
    public bool Exists(string p) { return File.Exists(p); }
    public byte[] Read(string p) { return File.ReadAllBytes(p); }
    public void Write(string p, byte[] d) { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllBytes(p, d); }
    public void Move(string from, string to) {
        if (File.Exists(to)) File.Delete(to);
        File.Move(from, to);
    }
    public void Delete(string p) { if (File.Exists(p)) File.Delete(p); }
    public void DeleteDir(string p) { if (Directory.Exists(p)) Directory.Delete(p, true); }
    public bool Locked(string p) {
        if (!File.Exists(p)) return false;
        try { using (new FileStream(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } return false; }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return true; }
    }
    public string RegGet(string key, string name) {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(regBase + key)) {
            object v = k == null ? null : k.GetValue(name);
            return v == null ? null : v.ToString();
        }
    }
    public void RegSet(string key, string name, object value) {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(regBase + key)) {
            if (value is int) k.SetValue(name, value, RegistryValueKind.DWord);
            else k.SetValue(name, value.ToString(), RegistryValueKind.String);
        }
    }
    public void RegDelete(string key, string name) {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(regBase + key, true)) { if (k != null) k.DeleteValue(name, false); }
    }
    public void RegDeleteKey(string key) { Registry.CurrentUser.DeleteSubKeyTree(regBase + key, false); }
    public List<string> RegSubKeys(string key) {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(regBase + key)) {
            return k == null ? new List<string>() : new List<string>(k.GetSubKeyNames());
        }
    }
    // A .lnk through Windows' own WScript.Shell, late bound so nothing extra is referenced.
    public void Shortcut(string lnk, string target, string description) {
        Directory.CreateDirectory(Path.GetDirectoryName(lnk));
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        object sh = Activator.CreateInstance(t), l = null;
        try {
            l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
            Type lt = l.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { target });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Path.GetDirectoryName(target) });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, l, new object[] { description });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
        } finally {
            if (l != null) Marshal.FinalReleaseComObject(l);
            Marshal.FinalReleaseComObject(sh);
        }
    }
    // A running exe cannot delete itself, so a hidden cmd waits two seconds, then removes it and its (now empty) folder.
    public void DeleteSelfLater(string exe, string dir) {
        ProcessStartInfo p = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + exe + "\" & rmdir \"" + dir + "\"");
        p.CreateNoWindow = true; p.UseShellExecute = false; p.WindowStyle = ProcessWindowStyle.Hidden;
        Process.Start(p).Dispose();
    }
}
