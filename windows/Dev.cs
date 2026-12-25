// ใช้ตอนสร้างโปรแกรมเท่านั้น: วาดภาพเทียบกับเวอร์ชันเว็บ และทำไอคอน
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TinyCursor {
  static class Dev {
    static byte[] Png(BitmapSource b) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); } }
    [STAThread] static int Main(string[] a) {
      if (a[0] == "icon") {
        int[] sizes = { 256, 64, 48, 40, 32, 24, 20, 16 }; var imgs = new List<byte[]>();
        foreach (int s in sizes) imgs.Add(Png(Pet.Portrait(new Look(null), s, -36, -69, 76, 76)));
        using (var w = new BinaryWriter(File.Create(a[1]))) {
          w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int at = 6 + 16 * sizes.Length;
          for (int i = 0; i < sizes.Length; i++) { byte s = (byte)(sizes[i] % 256); w.Write(s); w.Write(s); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(imgs[i].Length); w.Write(at); at += imgs[i].Length; }
          foreach (var b in imgs) w.Write(b);
        }
        return 0;
      }
      // sheet <looks.json> <out.png>
      var list = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(a[1])); var dv = new DrawingVisual(); const int W = 126, H = 165, COLS = 8;
      string[] acts = { "left", "both", "meow", "purr", "dizzy", "sleep", "copy", "paste" }; int rows = (list.Count + COLS - 1) / COLS;
      using (var dc = dv.RenderOpen()) {
        dc.DrawRectangle(new SolidColorBrush(Look.Hex("#f3b9c8")), null, new Rect(0, 0, W * COLS, H * (rows + 1) + 60));
        for (int i = 0; i < list.Count; i++) dc.DrawImage(Pet.Portrait(new Look(list[i]), W), new Rect(i % COLS * W, i / COLS * H, W, H));
        for (int i = 0; i < acts.Length; i++) {
          string act = acts[i]; double time = act == "dizzy" ? 1.8 : act == "sleep" ? 2 : act == "left" || act == "both" ? .16 : .45;
          var b = Pet.Portrait(new Look(list[i * 2]), W, -52, -120, 104, 136, p => { p.Play(act); for (double q = 0; q < time; q += .01) p.Step(.01); });
          dc.DrawImage(b, new Rect(i * W, rows * H + 20, W, b.PixelHeight));
        }
      }
      var r = new RenderTargetBitmap(W * COLS, H * (rows + 1) + 60, 96, 96, PixelFormats.Pbgra32); r.Render(dv); File.WriteAllBytes(a[2], Png(r)); return 0;
    }
  }
}
