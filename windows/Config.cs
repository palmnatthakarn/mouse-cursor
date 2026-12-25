// ค่าที่ผู้ใช้ตั้งไว้ และหน้าตั้งค่าที่เปิดในเครื่องนี้เท่านั้น
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace TinyCursor {
  sealed class Config {
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TinyCursor");
    static readonly string FileName = Path.Combine(Dir, "settings.json");
    Dictionary<string, object> state = new Dictionary<string, object>();
    public volatile Look Look = new Look(null);
    double scale = 1, volume = .5; public double Scale { get { return Volatile.Read(ref scale); } } public double Volume { get { return Volatile.Read(ref volume); } }
    public volatile bool HideFull = true, HideCapture = true, Paused;
    // Windows 10 รุ่น 2004 ขึ้นไป รุ่นเก่ากว่านั้นจะเห็นเป็นกรอบดำแทน จึงไม่ใช้
    public static readonly bool CanHideCapture = Build() >= 19041;
    static int Build() { int n; return int.TryParse(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "") as string, out n) ? n : 0; }

    public Config() { try { if (File.Exists(FileName)) Apply(File.ReadAllText(FileName, Encoding.UTF8)); } catch (Exception e) { Program.Log(e); } }
    static double Num(Dictionary<string, object> o, string k, double d, double a, double b) { object v; try { return o.TryGetValue(k, out v) && v != null ? Math.Max(a, Math.Min(b, Convert.ToDouble(v))) : d; } catch { return d; } }
    void Apply(string json) {
      var o = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); if (o == null) return; object v;
      Look = new Look(o.TryGetValue("look", out v) ? v as Dictionary<string, object> : null);
      Volatile.Write(ref scale, Num(o, "scale", 1, .7, 2)); Volatile.Write(ref volume, Num(o, "volume", .5, 0, 1)); if (o.TryGetValue("hideFull", out v) && v is bool) HideFull = (bool)v; if (o.TryGetValue("hideCapture", out v) && v is bool) HideCapture = (bool)v;
      state = o;
    }
    public void Save(string json) { lock (this) { Apply(json); Directory.CreateDirectory(Dir); File.WriteAllText(FileName, json, new UTF8Encoding(false)); } }

    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool AutoStart {
      get { using (var k = Registry.CurrentUser.OpenSubKey(RUN)) return k != null && k.GetValue("TinyCursor") != null; }
      set { using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (value) k.SetValue("TinyCursor", "\"" + Program.Exe + "\" --run"); else k.DeleteValue("TinyCursor", false); }
    }
    public string Boot() {
      lock (this) return "<script>window.TINY_APP=" + new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "state", state }, { "autoStart", AutoStart }, { "hideFull", HideFull }, { "hideCapture", HideCapture && CanHideCapture }, { "canHideCapture", CanHideCapture }, { "paused", Paused }, { "version", Program.Version } }).Replace("<", "\\u003c") + "</script>";
    }
  }

  // เว็บเล็กๆ ที่ฟังเฉพาะ 127.0.0.1 และต้องมีรหัสสุ่มใน URL
  sealed class Server {
    readonly TcpListener tcp = new TcpListener(IPAddress.Loopback, 0); readonly Config cfg; readonly Action<string> command; readonly string token, host;
    public string Url { get { return "http://" + host + "/" + token + "/"; } }
    public Server(Config cfg, Action<string> command) {
      this.cfg = cfg; this.command = command; var b = new byte[16]; using (var r = new RNGCryptoServiceProvider()) r.GetBytes(b); token = BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
      tcp.Start(); host = "127.0.0.1:" + ((IPEndPoint)tcp.LocalEndpoint).Port;
      new Thread(() => { while (true) { TcpClient c; try { c = tcp.AcceptTcpClient(); } catch { return; } ThreadPool.QueueUserWorkItem(_ => { using (c) try { Serve(c); } catch { } }); } }) { IsBackground = true }.Start();
    }
    void Serve(TcpClient c) {
      c.ReceiveTimeout = c.SendTimeout = 5000; var s = c.GetStream(); var head = new StringBuilder(); int ch;
      while (head.Length < 16384 && (ch = s.ReadByte()) >= 0) { head.Append((char)ch); if (ch == 10 && head.ToString(Math.Max(0, head.Length - 4), Math.Min(4, head.Length)) == "\r\n\r\n") break; }
      var lines = head.ToString().Split(new[] { "\r\n" }, StringSplitOptions.None); var first = lines[0].Split(' '); if (first.Length < 2) return;
      string h = "", tiny = ""; int len = 0;
      foreach (var l in lines) { int i = l.IndexOf(':'); if (i < 0) continue; string k = l.Substring(0, i).ToLowerInvariant(), v = l.Substring(i + 1).Trim(); if (k == "host") h = v; else if (k == "x-tiny") tiny = v; else if (k == "content-length") int.TryParse(v, out len); }
      string path = first[1].Split('?')[0], root = "/" + token + "/";
      if (h != host || !path.StartsWith(root, StringComparison.Ordinal) || len < 0 || len > 65536) { Send(s, 403, "text/plain", new byte[0]); return; }
      path = path.Substring(root.Length);
      if (first[0] == "POST") {
        if (tiny != "1") { Send(s, 403, "text/plain", new byte[0]); return; }
        var b = new byte[len]; int n = 0, r; while (n < len && (r = s.Read(b, n, len - n)) > 0) n += r; string body = Encoding.UTF8.GetString(b, 0, n);
        try { if (path == "state") cfg.Save(body); else if (path == "cmd") command(body); else { Send(s, 404, "text/plain", new byte[0]); return; } } catch (Exception e) { Program.Log(e); Send(s, 500, "text/plain", new byte[0]); return; }
        Send(s, 200, "application/json", Encoding.UTF8.GetBytes("{}")); return;
      }
      if (path == "") Send(s, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Program.Resource("index.html")).Replace("<script src=\"cat-cursor.js\" data-manual>", cfg.Boot() + "<script src=\"cat-cursor.js\" data-manual>")));
      else if (path == "ping") Send(s, 200, "text/plain", new byte[0]);
      else if (path == "cat-cursor.js") Send(s, 200, "text/javascript; charset=utf-8", Program.Resource("cat-cursor.js"));
      else Send(s, 404, "text/plain", new byte[0]);
    }
    static void Send(Stream s, int code, string type, byte[] b) {
      var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + code + " OK\r\nContent-Type: " + type + "\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n"); s.Write(h, 0, h.Length); s.Write(b, 0, b.Length); s.Flush();
    }
  }
}
