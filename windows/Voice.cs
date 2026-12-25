// เสียงร้องและเสียงคราง สังเคราะห์สด ไม่มีไฟล์เสียง
using System;
using System.IO;
using System.Media;
using System.Threading;

namespace TinyCursor {
  static class Voice {
    const int R = 44100;
    public static void Play(string act, string kind, double vol) {
      if (vol <= 0 || act != "meow" && act != "purr") return;
      ThreadPool.QueueUserWorkItem(_ => { try { using (var m = new MemoryStream(Wav(act == "purr" ? Purr() : kind == "cat" ? Meow() : Call(kind), vol))) using (var p = new SoundPlayer(m)) p.PlaySync(); } catch (Exception e) { Program.Log(e); } });
    }
    static double Line(double t, params double[] kv) { for (int i = 2; i < kv.Length; i += 2) if (t < kv[i]) return kv[i - 1] + (kv[i + 1] - kv[i - 1]) * Math.Max(0, (t - kv[i - 2]) / (kv[i] - kv[i - 2])); return kv[kv.Length - 1]; }
    static double Saw(double ph) { return 2 * (ph - Math.Floor(ph + .5)); }
    static double[] Meow() {
      var o = new double[(int)(R * .75)]; double ph = 0, x1 = 0, x2 = 0, y1 = 0, y2 = 0;
      for (int i = 0; i < o.Length; i++) {
        double t = i / (double)R; ph += Line(t, 0, 480, .18, 760, .7, 430) / R; double x = Saw(ph), w = 2 * Math.PI * Line(t, 0, 700, .25, 2100, .7, 800) / R, al = Math.Sin(w) / 6, a0 = 1 + al;
        double y = (al * x - al * x2 + 2 * Math.Cos(w) * y1 - (1 - al) * y2) / a0; x2 = x1; x1 = x; y2 = y1; y1 = y; o[i] = y * Line(t, 0, 0, .1, .5, .72, 0);
      }
      return o;
    }
    static double[] Purr() {
      var o = new double[(int)(R * 2.2)]; double y1 = 0, y2 = 0, k = 1 - Math.Exp(-2 * Math.PI * 320 / R);
      for (int i = 0; i < o.Length; i++) { double t = i / (double)R; y1 += (Saw(27 * t) - y1) * k; y2 += (y1 - y2) * k; o[i] = y2 * Line(t, 0, 0, .3, .6, 2.1, 0); }
      return o;
    }
    static double[] Call(string kind) {
      double[][] notes = kind == "dog" ? new[] { new[] { 0, .13, 520, 210, .35 }, new[] { .24, .16, 560, 200, .4 } } : kind == "rabbit" ? new[] { new[] { 0, .07, 900, 1300, .3 }, new[] { .12, .07, 1000, 1400, .3 }, new[] { .24, .09, 950, 1500, .3 } }
        : new[] { new[] { 0, .09, 2300, 3500, .3 }, new[] { .14, .09, 2500, 3700, .3 }, new[] { .3, .13, 3500, 2500, .3 } };
      var o = new double[(int)(R * .5)]; double k = 1 - Math.Exp(-2 * Math.PI * 1400 / R);
      foreach (var n in notes) { double ph = 0, y = 0; for (int i = 0, s = (int)(n[0] * R); i < n[1] * R && s + i < o.Length; i++) {
        double t = i / (double)R; ph += n[2] * Math.Pow(n[3] / n[2], t / n[1]) / R; double x = kind == "dog" ? (y += (Saw(ph) - y) * k) : kind == "rabbit" ? 2 * Math.Abs(Saw(ph)) - 1 : Math.Sin(2 * Math.PI * ph);
        o[s + i] += x * Line(t, 0, 0, Math.Min(.02, n[1] / 3), n[4], n[1], 0); } }
      return o;
    }
    static byte[] Wav(double[] s, double vol) {
      using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) {
        int n = s.Length * 2; w.Write(0x46464952); w.Write(36 + n); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(R); w.Write(R * 2); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(n);
        foreach (double v in s) w.Write((short)(Math.Max(-1, Math.Min(1, v * vol)) * 32000)); w.Flush(); return m.ToArray();
      }
    }
  }
}
