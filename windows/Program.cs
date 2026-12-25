// จุดเริ่ม ไอคอนถาด และการเปิดหน้าตั้งค่า
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ตัวจิ๋วตามเมาส์")]
[assembly: AssemblyProduct("ตัวจิ๋วตามเมาส์")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace TinyCursor {
  static class Program {
    public const string Name = "ตัวจิ๋วตามเมาส์", SettingsTitle = "ตั้งค่าตัวจิ๋ว", Version = "1.1.0", LOCK = "Local\\TinyCursor";
    public static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    public static byte[] Resource(string n) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n)) { if (s == null) return null; var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); } }
    public static void Log(Exception e) { try { Directory.CreateDirectory(Config.Dir); var f = Path.Combine(Config.Dir, "error.log"); if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f); File.AppendAllText(f, DateTime.Now + " " + e + "\r\n"); } catch { } }

    [STAThread] static int Main(string[] args) {
      Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      AppDomain.CurrentDomain.UnhandledException += (o, e) => Log(e.ExceptionObject as Exception ?? new Exception("unknown"));
      try {
        if (args.Contains("--uninstall")) return Setup.Uninstall(args.Contains("/S"));
        if (args.Contains("/S")) return Setup.Silent();
        if (args.Contains("--run") || string.Equals(Path.GetDirectoryName(Exe), Setup.Dir, StringComparison.OrdinalIgnoreCase)) { Run(args.Contains("--run")); return 0; }
        using (var f = new Setup()) { Application.Run(f); if (f.TryNow) Run(false); } return 0;
      } catch (Exception e) { Log(e); MessageBox.Show("เปิดโปรแกรมไม่สำเร็จ\n" + e.Message, Name); return 1; }
    }

    static EventWaitHandle Signal(string n) { return new EventWaitHandle(false, EventResetMode.AutoReset, LOCK + "." + n); }

    static void Run(bool quiet) {
      bool first; using (var mutex = new Mutex(true, LOCK, out first)) {
        if (!first) { if (!quiet) using (var s = Signal("Settings")) s.Set(); return; } // เปิดซ้ำ = เรียกหน้าตั้งค่า
        bool fresh = !File.Exists(Path.Combine(Config.Dir, "settings.json"));
        var cfg = new Config(); var ui = new Control(); ui.CreateControl(); var handle = ui.Handle; var pet = new Overlay(cfg); Server server = null; Action quit = null;
        Action manual = () => { try { Directory.CreateDirectory(Config.Dir); var f = Path.Combine(Config.Dir, "คู่มือการใช้งาน.pdf"); try { File.WriteAllBytes(f, Resource("manual.pdf")); } catch (IOException) { } Process.Start(f); } catch (Exception e) { Log(e); } };
        var tray = new NotifyIcon { Text = Name, Icon = new Icon(new MemoryStream(Resource("icon")), SystemInformation.SmallIconSize), Visible = true };
        Action settings = () => {
          var w = server == null ? IntPtr.Zero : Win.FindWindow(null, SettingsTitle); if (w != IntPtr.Zero) { if (Win.IsIconic(w)) Win.ShowWindow(w, 9); Win.SetForegroundWindow(w); return; }
          if (server == null) server = new Server(cfg, json => { var o = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); bool on = o.ContainsKey("on") && true.Equals(o["on"]); ui.BeginInvoke((Action)(() => { switch (o["name"] as string) { case "autoStart": Config.AutoStart = on; break; case "pause": cfg.Paused = on; break; case "manual": manual(); break; case "quit": quit(); break; } })); });
          try {
            var edge = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe", "", null) as string;
            if (edge != null && File.Exists(edge)) Process.Start(edge, "--app=" + server.Url + " --window-size=440,900"); else Process.Start(server.Url);
          } catch (Exception e) { Log(e); Process.Start(server.Url); }
        };
        var pause = new ToolStripMenuItem("พักไว้ก่อน", null, (o, e) => cfg.Paused = !cfg.Paused); var auto = new ToolStripMenuItem("เปิดเองเมื่อเปิดเครื่อง", null, (o, e) => Config.AutoStart = !Config.AutoStart);
        var menu = new ContextMenuStrip(); menu.Items.AddRange(new ToolStripItem[] { new ToolStripMenuItem("ตั้งค่า", null, (o, e) => settings()) { Font = new Font(menu.Font, FontStyle.Bold) }, new ToolStripMenuItem("ทักทาย", null, (o, e) => pet.Order("meow")), pause, auto, new ToolStripSeparator(), new ToolStripMenuItem("คู่มือการใช้งาน", null, (o, e) => manual()), new ToolStripMenuItem("ปิดโปรแกรม", null, (o, e) => quit()) });
        menu.Opening += (o, e) => { pause.Checked = cfg.Paused; auto.Checked = Config.AutoStart; }; tray.ContextMenuStrip = menu; tray.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) settings(); };
        quit = () => { tray.Visible = false; pet.Stop(); Application.ExitThread(); };
        var sSet = Signal("Settings"); var sQuit = Signal("Quit"); sQuit.Reset();
        new Thread(() => { while (true) { int i = WaitHandle.WaitAny(new WaitHandle[] { sSet, sQuit }); ui.BeginInvoke(i == 0 ? settings : quit); if (i == 1) return; } }) { IsBackground = true }.Start();
        if (fresh) { tray.ShowBalloonTip(6000, Name, "ลองขยับเมาส์ดู คลิกไอคอนนี้เพื่อเลือกหรือแต่งตัวสัตว์", ToolTipIcon.None); }
        Application.Run(); tray.Dispose(); GC.KeepAlive(mutex);
      }
    }
    public static bool StopRunning() {
      using (var s = Signal("Quit")) for (int i = 0; i < 40; i++) { bool first; using (new Mutex(false, LOCK, out first)) if (first) { s.Reset(); return true; } s.Set(); Thread.Sleep(150); }
      return false;
    }
  }
}
