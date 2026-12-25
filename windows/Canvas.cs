// ผืนผ้าใบแบบเดียวกับ canvas 2D ของเว็บ วาดลง WPF DrawingContext
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace TinyCursor {
  sealed class Canvas {
    sealed class Fig { public Point Start; public bool Closed; public readonly List<Point[]> Segs = new List<Point[]>(); }
    const double TAU = Math.PI * 2;
    readonly DrawingContext dc;
    readonly Stack<KeyValuePair<int, double>> saves = new Stack<KeyValuePair<int, double>>();
    readonly List<Fig> figs = new List<Fig>();
    int pushes; Fig fig; Point cur; Geometry path;
    public double Alpha = 1;

    public Canvas(DrawingContext dc) { this.dc = dc; }

    public void Save() { saves.Push(new KeyValuePair<int, double>(pushes, Alpha)); pushes = 0; }
    public void Restore() { while (pushes-- > 0) dc.Pop(); var s = saves.Pop(); pushes = s.Key; Alpha = s.Value; }
    public void Transform(double a, double b, double c, double d, double e, double f) {
      var t = new MatrixTransform(a, b, c, d, e, f); t.Freeze(); dc.PushTransform(t); pushes++;
    }
    public void Translate(double x, double y) { Transform(1, 0, 0, 1, x, y); }
    public void Scale(double x, double y) { Transform(x, 0, 0, y, 0, 0); }
    public void Rotate(double a) { double c = Math.Cos(a), s = Math.Sin(a); Transform(c, s, -s, c, 0, 0); }

    public void Begin() { figs.Clear(); fig = null; path = null; }
    public void MoveTo(double x, double y) { cur = new Point(x, y); fig = new Fig { Start = cur }; figs.Add(fig); path = null; }
    public void LineTo(double x, double y) {
      if (fig == null) { MoveTo(x, y); return; }
      cur = new Point(x, y); fig.Segs.Add(new[] { cur }); path = null;
    }
    public void CurveTo(double a, double b, double c, double d, double x, double y) { cur = new Point(x, y); fig.Segs.Add(new[] { new Point(a, b), new Point(c, d), cur }); path = null; }
    public void QuadTo(double a, double b, double x, double y) {
      double sx = cur.X, sy = cur.Y;
      CurveTo(sx + (a - sx) * 2 / 3, sy + (b - sy) * 2 / 3, x + (a - x) * 2 / 3, y + (b - y) * 2 / 3, x, y);
    }
    public void Arc(double x, double y, double r, double a0, double a1) {
      if (a1 - a0 >= TAU) a1 = a0 + TAU; else while (a1 < a0) a1 += TAU;
      LineTo(x + Math.Cos(a0) * r, y + Math.Sin(a0) * r);
      int n = Math.Max(1, (int)Math.Ceiling((a1 - a0) / (Math.PI / 2) - 1e-9)); double d = (a1 - a0) / n, k = 4.0 / 3 * Math.Tan(d / 4) * r;
      for (int i = 0; i < n; i++) {
        double p = a0 + d * i, q = p + d, cp = Math.Cos(p), sp = Math.Sin(p), cq = Math.Cos(q), sq = Math.Sin(q);
        CurveTo(x + cp * r - sp * k, y + sp * r + cp * k, x + cq * r + sq * k, y + sq * r - cq * k, x + cq * r, y + sq * r);
      }
    }
    public void Close() { if (fig != null) { fig.Closed = true; cur = fig.Start; fig = null; } }
    public void Circle(double x, double y, double r) { MoveTo(x + r, y); Arc(x, y, r, 0, TAU); }
    public void Ellipse(double x, double y, double a, double b) { Begin(); path = new EllipseGeometry(new Point(x, y), a, b); path.Freeze(); }

    Geometry Path() {
      if (path != null) return path;
      var g = new StreamGeometry { FillRule = FillRule.Nonzero };
      using (var c = g.Open()) foreach (var f in figs) {
        c.BeginFigure(f.Start, true, f.Closed);
        foreach (var s in f.Segs) if (s.Length == 1) c.LineTo(s[0], true, true); else c.BezierTo(s[0], s[1], s[2], true, true);
      }
      g.Freeze(); return path = g;
    }
    public void Clip() { dc.PushClip(Path()); pushes++; }
    public void Fill(Color c) { dc.DrawGeometry(Brush(c), null, Path()); }
    public void Fill(Brush b) { dc.DrawGeometry(b, null, Path()); }
    public void Stroke(Color c, double w) { dc.DrawGeometry(null, Pen(c, w), Path()); }
    public void Oval(double x, double y, double a, double b, Color c) { Ellipse(x, y, Math.Max(0, a), Math.Max(0, b)); Fill(c); }

    static readonly Typeface Face = new Typeface(new FontFamily("Leelawadee UI, Tahoma"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    readonly static Dictionary<string, Geometry> words = new Dictionary<string, Geometry>();
    // ตัวหนังสือมีขอบขาว จัดกึ่งกลาง (เก็บเส้นขอบไว้ที่ขนาด 20 แล้วย่อขยาย)
    public void Say(string s, double x, double y, double size, Color c, Color edge) {
      Geometry g;
      lock (words) if (!words.TryGetValue(s, out g)) {
#pragma warning disable 618
        g = new FormattedText(s, CultureInfo.GetCultureInfo("th-TH"), FlowDirection.LeftToRight, Face, 20, Brushes.Black).BuildGeometry(new Point(0, 0));
#pragma warning restore 618
        g.Freeze(); words[s] = g;
      }
      var b = g.Bounds; double k = size / 20;
      Save(); Transform(k, 0, 0, k, x - (b.X + b.Width / 2) * k, y - (b.Y + b.Height / 2) * k);
      dc.DrawGeometry(null, Pen(edge, 4 / k), g); dc.DrawGeometry(Brush(c), null, g); Restore();
    }

    [ThreadStatic] static Dictionary<uint, SolidColorBrush> brushes;
    SolidColorBrush Brush(Color c) {
      byte a = (byte)Math.Round(Math.Max(0, Math.Min(1, Alpha)) * c.A);
      uint key = (uint)(a << 24 | c.R << 16 | c.G << 8 | c.B); SolidColorBrush b;
      if (brushes == null || brushes.Count > 800) brushes = new Dictionary<uint, SolidColorBrush>();
      if (!brushes.TryGetValue(key, out b)) { b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze(); brushes[key] = b; }
      return b;
    }
    Pen Pen(Color c, double w) {
      var p = new Pen(Brush(c), w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
      p.Freeze(); return p;
    }
  }
}
