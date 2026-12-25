// ติดตั้งและถอนการติดตั้ง เฉพาะบัญชีผู้ใช้ปัจจุบัน ไม่ต้องใช้สิทธิ์ผู้ดูแล
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace TinyCursor {
  sealed class Setup : Form {
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "TinyCursor");
    static readonly string Target = Path.Combine(Dir, "TinyCursor.exe");
    const string KEY = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TinyCursor";
    static string Lnk(Environment.SpecialFolder f) { return Path.Combine(Environment.GetFolderPath(f), Program.Name + ".lnk"); }
    public bool TryNow;

    static void Link(string at) {
      Directory.CreateDirectory(Path.GetDirectoryName(at)); var l = (IShellLinkW)new ShellLink(); l.SetPath(Target); l.SetWorkingDirectory(Dir); l.SetIconLocation(Target, 0); l.SetDescription("สัตว์ตัวจิ๋ววิ่งตามเมาส์"); ((IPersistFile)l).Save(at, true);
    }
    static void Install(bool desktop, bool auto) {
      if (!Program.StopRunning()) throw new Exception("ปิดโปรแกรมตัวเดิมไม่ได้ ลองคลิกขวาที่ไอคอนข้างนาฬิกาแล้วเลือกปิดโปรแกรม จากนั้นติดตั้งใหม่");
      Directory.CreateDirectory(Dir); File.WriteAllBytes(Target, File.ReadAllBytes(Program.Exe));
      Link(Lnk(Environment.SpecialFolder.Programs)); if (desktop) Link(Lnk(Environment.SpecialFolder.DesktopDirectory)); else File.Delete(Lnk(Environment.SpecialFolder.DesktopDirectory));
      using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) if (auto) k.SetValue("TinyCursor", "\"" + Target + "\" --run"); else k.DeleteValue("TinyCursor", false);
      using (var k = Registry.CurrentUser.CreateSubKey(KEY)) {
        k.SetValue("DisplayName", Program.Name); k.SetValue("DisplayVersion", Program.Version); k.SetValue("DisplayIcon", Target); k.SetValue("InstallLocation", Dir); k.SetValue("UninstallString", "\"" + Target + "\" --uninstall"); k.SetValue("QuietUninstallString", "\"" + Target + "\" --uninstall /S");
        k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); k.SetValue("EstimatedSize", (int)(new FileInfo(Target).Length / 1024));
      }
    }
    public static int Silent() { Install(false, false); return 0; }
    static void Remove(bool data) {
      if (!Program.StopRunning()) throw new Exception("ปิดโปรแกรมที่เปิดอยู่ไม่ได้ ลองปิดจากไอคอนข้างนาฬิกาก่อน");
      File.Delete(Lnk(Environment.SpecialFolder.Programs)); File.Delete(Lnk(Environment.SpecialFolder.DesktopDirectory));
      using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) k.DeleteValue("TinyCursor", false); Registry.CurrentUser.DeleteSubKeyTree(KEY, false);
      if (data && Directory.Exists(Config.Dir)) { foreach (var n in new[] { "settings.json", "error.log", "คู่มือการใช้งาน.pdf" }) try { File.Delete(Path.Combine(Config.Dir, n)); } catch (IOException) { } try { Directory.Delete(Config.Dir); } catch (IOException) { } }
      // ไฟล์โปรแกรมลบตัวเองไม่ได้ขณะเปิดอยู่ ให้ cmd ลบหลังปิด 2 วินาที
      if (File.Exists(Target)) Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /q \"" + Target + "\" & rmdir \"" + Dir + "\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
    public static int Uninstall(bool quiet) { if (quiet) { Remove(false); return 0; } using (var f = new Setup(true)) Application.Run(f); return 0; }

    readonly float k; readonly Color ink = Color.FromArgb(58, 33, 64), sheet = Color.FromArgb(243, 185, 200);
    T At<T>(T c, int x, int y, int w, int h) where T : Control { c.SetBounds((int)(x * k), (int)(y * k), (int)(w * k), (int)(h * k)); Controls.Add(c); return c; }
    Button Btn(string t, bool main) { var b = new Button { Text = t, FlatStyle = FlatStyle.Flat, BackColor = main ? ink : Color.White, ForeColor = main ? Color.White : ink, Font = new Font(Font, FontStyle.Bold), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b; }
    static Bitmap Pic(Look l, int w) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Pet.Portrait(l, w))); var m = new MemoryStream(); e.Save(m); return new Bitmap(m); }
    static Look Friend(string kind, string fur, string pattern, string mark, string ear, string collar, string ears) { return new Look(new System.Collections.Generic.Dictionary<string, object> { { "kind", kind }, { "fur", fur }, { "pattern", pattern }, { "mark", mark }, { "ear", ear }, { "collar", collar }, { "ears", ears }, { "paw", pattern == "cheek" && kind == "dog" ? "#fff6e8" : kind == "bird" ? "#ffb04a" : fur }, { "eye", kind == "rabbit" ? "#f27f92" : "#a8642c" } }); }

    public Setup() : this(false) { }
    Setup(bool remove) {
      using (var g = CreateGraphics()) k = g.DpiX / 96f;
      Text = remove ? "ถอนการติดตั้ง" + Program.Name : "ติดตั้ง" + Program.Name; Font = new Font("Leelawadee UI", 11f); BackColor = sheet; ForeColor = ink; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None;
      Icon = new Icon(new MemoryStream(Program.Resource("icon"))); ClientSize = new Size((int)(480 * k), (int)(420 * k));
      var pals = new[] { Friend("dog", "#f2ac66", "cheek", "#fff6e8", "#e79a50", "#3d9c8f", "pointy"), new Look(null), Friend("rabbit", "#fffcfa", "plain", "#ffffff", "#fffcfa", "#7fb8ea", "long"), Friend("bird", "#8fcdf0", "cheek", "#fffaf1", "#5fa9dc", "#ffc24d", "tuft") };
      for (int i = 0; i < pals.Length; i++) At(new PictureBox { Image = Pic(pals[i], (int)(96 * k)), SizeMode = PictureBoxSizeMode.Zoom }, 32 + i * 104, 14, 96, 126);
      At(new Label { Text = Text, Font = new Font(Font.FontFamily, 18f, FontStyle.Bold) }, 28, 148, 430, 42);
      var msg = At(new Label { Text = remove ? "ตัวจิ๋วจะหยุดวิ่งและถูกลบออกจากเครื่องนี้" : "ให้สัตว์ตัวจิ๋ววิ่งตามเมาส์ได้ทั้งหน้าจอ\nติดตั้งเฉพาะบัญชีของคุณ ไม่ต้องใช้สิทธิ์ผู้ดูแล" }, 30, 192, 430, 54);
      var a = At(new CheckBox { Text = remove ? "ลบตัวที่แต่งไว้และค่าที่ตั้งไว้ด้วย" : "สร้างไอคอนบนเดสก์ท็อป", Checked = !remove }, 32, 250, 420, 32); var b = At(new CheckBox { Text = "เปิดเองเมื่อเปิดเครื่อง", Checked = true, Visible = !remove }, 32, 284, 420, 32);
      var go = At(Btn(remove ? "ถอนการติดตั้ง" : "ติดตั้ง", true), 32, 346, 200, 46); var alt = At(Btn(remove ? "ยกเลิก" : "ลองก่อน ไม่ติดตั้ง", false), 244, 346, 204, 46); AcceptButton = go;
      bool done = false;
      alt.Click += (o, e) => { TryNow = !remove && !done; Close(); };
      go.Click += (o, e) => {
        if (done) { if (!remove) Process.Start(new ProcessStartInfo(Target) { WorkingDirectory = Dir }); Close(); return; }
        go.Enabled = alt.Enabled = false; Cursor = Cursors.WaitCursor; Refresh();
        try { if (remove) Remove(a.Checked); else Install(a.Checked, b.Checked); done = true; a.Visible = b.Visible = false; msg.Text = remove ? "ถอนการติดตั้งแล้ว" : "ติดตั้งแล้ว ตัวจิ๋วอยู่ในเมนู Start ชื่อ \"" + Program.Name + "\"\nตั้งค่าได้จากไอคอนรูปแมวข้างนาฬิกา"; go.Text = remove ? "ปิด" : "เปิดเลย"; alt.Text = "ปิด"; alt.Visible = !remove; }
        catch (Exception x) { Program.Log(x); msg.Text = "ทำไม่สำเร็จ: " + x.Message; }
        go.Enabled = alt.Enabled = true; Cursor = Cursors.Default; go.Focus();
      };
    }
  }
}
