// การเคลื่อนไหวและการวาดตัวสัตว์ (ย้ายมาจาก cat-cursor.js ตัวเลขชุดเดียวกัน)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TinyCursor {
  struct V3 { public double x, y, z; public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; } }
  struct Pt { public double x, y, d; }

  // สปริงหน่วงพอดี ไม่แกว่งแม้เฟรมตก
  struct Spring {
    public double x, v;
    public void To(double target, double w, double dt) { double c = x - target, e = Math.Exp(-w * dt), t = (v + w * c) * dt; v = (v - w * t) * e; x = target + (c + t) * e; }
  }

  sealed class Pet {
    public const double SIZE = 280, AX = 140, AY = 190;
    const double TAU = Math.PI * 2, PI = Math.PI, SIN = .42, COS = .907, HEAD = 21, GAP = 54, SIT_AFTER = 2.5, SLEEP_AFTER = 8;
    // ลำดับช่องของท่า
    const int cx = 0, cz = 1, rx = 2, rz = 3, hx = 4, hy = 5, hz = 6, hp = 7, hr = 8, hw = 9, fl = 10, fr = 13, bl = 16, br = 19, ta = 22, tc = 23, ts = 24, eye = 25, mouth = 26, N = 27;
    static readonly double[] STAND = { 5, 15, -8, 15, 8, 0, 37, 0, 0, 0, 8, -6, 5, 8, 6, 5, -10, -6.5, 5, -10, 6.5, 5, 1.05, .2, .25, 1, 0 };
    static double[] Pose(params double[] kv) { var p = (double[])STAND.Clone(); for (int i = 0; i < kv.Length; i += 2) p[(int)kv[i]] = kv[i + 1]; return p; }
    static readonly double[] SIT = Pose(cx, 3, cz, 16, rx, -4, rz, 13, hx, 6, hz, 38, fl, 11, fl + 1, -5, fr, 11, fr + 1, 5, bl, 5, bl + 1, -12, br, 5, br + 1, 12, ta, .1, tc, .16, ts, .35);
    static readonly double[] SLEEP = Pose(cx, 2, cz, 11, rx, -9, rz, 12, hx, 9, hy, 3, hz, 22, hr, .16, hp, .15, fl, 12, fl + 1, -12, fl + 2, 4, fr, 14, fr + 1, 12, fr + 2, 4, bl, -7, bl + 1, -11, bl + 2, 4, br, -7, br + 1, 11, br + 2, 4, ta, -.12, tc, 0, ts, .9, eye, 0);
    static readonly double[] CROUCH = Pose(cx, 4, cz, 11, rx, -11, rz, 18, hx, 11, hz, 25, fl, 27, fl + 1, -9, fr, 27, fr + 1, 9, ta, 1.3, ts, .6);
    static readonly double[] BALL = Pose(cx, 1, cz, 17, rx, -4, rz, 16, hx, 3, hz, 20, hp, .6, fl, 14, fl + 1, -8, fl + 2, 6, fr, 14, fr + 1, 8, fr + 2, 6, bl, 2, bl + 1, -9, bl + 2, 4, br, 2, br + 1, 9, br + 2, 4, ta, -.9, tc, -.35, ts, 0);
    static readonly double[] FLOP = Pose(hx, 12, hz, 32, fl, 16, fl + 2, 8, fr, 16, fr + 2, 8, bl, -17, bl + 2, 7, br, -17, br + 2, 7, ta, .2, ts, .3);

    static readonly Dictionary<string, double> DUR = new Dictionary<string, double> { { "left", .4 }, { "right", .4 }, { "both", .6 }, { "meow", 1.3 }, { "purr", 2.2 }, { "dizzy", 3.4 }, { "copy", 1.1 }, { "cut", 1.1 }, { "paste", .9 }, { "catch", 1 }, { "sleep", 1e9 } };
    static readonly Dictionary<string, string> WORDS = new Dictionary<string, string> { { "copy", "ก๊อปแล้ว!" }, { "cut", "ตัดแล้ว!" }, { "paste", "วางแล้ว!" }, { "catch", "งับ!" } };
    static bool Hold(string a) { return a == "meow" || a == "purr" || a == "dizzy" || a == "sleep"; }

    public Look C;
    public double Scale = 1; // ขนาดที่ผู้ใช้ตั้ง x DPI ของจอ
    public Spring X, Y;
    public double MX, MY;
    public bool Drag, Load, Dnd;
    public Action<string> OnPlay;
    readonly Random rnd = new Random();
    readonly Spring[] b = new Spring[N];
    readonly double[] p = new double[N];
    Spring dir, gait, run, roll, flip, pl, pr, up, hold, lag;
    double aim = .5, front = .95, walk, speed, t, idle, flipTo, wheel, wdir = 1, blink = 3, lift, fly, squash;
    bool sit = true, settled = true; string act; double at; Point? down, nap;
    // เขย่า
    double? lx; double sx, extX, extT; readonly List<double[]> rev = new List<double[]>();

    public Pet(Look c, double x, double y) { C = c; X.x = x; Y.x = y + 24; MX = x + 60; MY = y; extX = x; dir.x = .5; for (int i = 0; i < N; i++) p[i] = b[i].x = SIT[i]; }
    public string Act { get { return act; } }
    public bool Resting { get { return sit && speed < 2 && (act == null || act == "sleep") && !Load && wheel <= 0; } }

    /* ---------- สิ่งที่ผู้ใช้ทำ ---------- */
    public void Move(double x, double y) {
      if (x == MX && y == MY) return;
      MX = x; MY = y;
      if (nap != null) { if (Len(x - nap.Value.X, y - nap.Value.Y) < 40 * Math.Max(1, Scale)) return; nap = null; act = null; }
      idle = Math.Min(idle, sit ? SIT_AFTER : 0);
      if (down != null && Len(x - down.Value.X, y - down.Value.Y) > 8) Drag = true;
      Shake(x);
    }
    void Shake(double x) {
      double now = t * 1000;
      if (lx == null) { lx = extX = x; extT = now; return; }
      double d = Math.Sign(x - lx.Value), k = Math.Max(.5, Scale);
      if (d != 0 && sx != 0 && d != sx) {
        double amp = Math.Abs(lx.Value - extX) / k;
        if (amp > 28) rev.Add(new[] { now, amp / Math.Max(8, now - extT) });
        extX = lx.Value; extT = now;
      }
      if (d != 0) sx = d;
      lx = x; rev.RemoveAll(r => now - r[0] >= 1000);
      if (rev.Count >= 5 && !Drag && !Dnd && !Hold(act)) { double v = rev.Average(r => r[1]); rev.Clear(); Play(v > 1.7 ? "dizzy" : "purr"); }
    }
    public void Press(string which) { down = new Point(MX, MY); if (!Hold(act)) Play(which); }
    public void Release() { down = null; Drag = false; }
    public void Wheel(int d) { nap = null; idle = 0; wheel = .3; wdir = d; if (act == "sleep") act = null; }
    public void Carry(bool on) { if (on == Dnd) return; Dnd = on; if (on) { act = null; nap = null; } }
    public void Play(string name) {
      if (!DUR.ContainsKey(name)) return;
      act = name; at = 0; idle = Math.Min(idle, sit ? SIT_AFTER : 0); nap = name == "sleep" ? new Point(MX, MY) : (Point?)null;
      if (OnPlay != null) OnPlay(name);
    }

    /* ---------- การเคลื่อนไหว ---------- */
    static double Clamp(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }
    static double Ease(double k, double dt) { return 1 - Math.Exp(-k * dt); }
    static double Turn(double a, double b) { return Math.Atan2(Math.Sin(b - a), Math.Cos(b - a)); }
    static double Len(double x, double y) { return Math.Sqrt(x * x + y * y); }
    static double Smooth(double a, double b, double v) { double q = Clamp((v - a) / (b - a), 0, 1); return q * q * (3 - 2 * q); }
    static double B(bool v) { return v ? 1 : 0; }

    public void Step(double dt) { dt = Math.Min(.1, Math.Max(0, dt)); int n = (int)Math.Ceiling(dt * 120); for (int i = 0; i < n; i++) Update(dt / n); }
    void Update(double dt) {
      t += dt; idle += dt; wheel = Math.Max(0, wheel - dt);
      if (act != null) { at += dt; if (at > DUR[act]) act = null; }
      double k = Scale, gap = GAP * k, dx = MX - X.x, dy = MY - (Y.x - 24 * k), dist = Len(dx, dy); if (dist == 0) dist = 1; double err = dist - gap;
      if (act == null && !Load && !Dnd && idle > SLEEP_AFTER) Play("sleep");
      bool held = Hold(act), two = act == "both" || act == "paste" || act == "catch", paw = act == "left" || act == "right" || two;
      if (sit ? err > 34 * k || Drag : (Load || idle > SIT_AFTER) && err < 12 * k && speed < 30) sit = !sit;

      const double W = 9.5, reach = 2400 * 2 / W; double pull = 0;
      if (!held && !sit) pull = err > 0 ? Math.Min(err, reach * k) : dist < gap * .45 ? dist - gap * .45 : 0;
      X.To(X.x + dx / dist * pull, W, dt); Y.To(Y.x + dy / dist * pull, W, dt);
      speed = Len(X.v, Y.v); double v = speed / k;
      gait.To(Smooth(10, 90, v), 16, dt); run.To(Smooth(260, 900, v), 10, dt);
      if (v > 30) idle = Math.Min(idle, .3);
      walk += (X.v * Math.Cos(dir.x) + Y.v * Math.Sin(dir.x) < -.3 * speed ? -1 : 1) * 23 * (1 - Math.Exp(-v / 230)) * dt;

      double look = Math.Atan2(dy, dx); bool settle = held || sit && !paw;
      if (settle && !settled) front = Math.Cos(dir.x) >= 0 ? .95 : 2.2;
      settled = settle;
      if (settle) aim = front; else if (dist > 24 * k && (gait.x > .25 || Math.Abs(Turn(aim, look)) > .8)) aim = look;
      double a = aim; if (paw && Math.Sin(a) < .65) a = Math.Cos(a) >= 0 ? .7 : PI - .7;
      if (act == "dizzy" && at < .9) { dir.v += (15 - dir.v) * Ease(9, dt); dir.x += dir.v * dt; }
      else dir.To(dir.x + Turn(dir.x, a), paw ? 22 : settle ? 8 : 13, dt);

      if (wheel > 0 && !held) {
        flip.v += (wdir * 11 - flip.v) * Ease(10, dt); flip.x += flip.v * dt;
        flipTo = (wdir > 0 ? Math.Ceiling(flip.x / TAU) : Math.Floor(flip.x / TAU)) * TAU;
      } else { flip.To(flipTo, 9, dt); if (Math.Abs(flip.x - flipTo) < .002 && Math.Abs(flip.v) < .02) flip.x = flipTo = flip.v = 0; }
      bool ball = !held && (wheel > 0 || Math.Abs(flip.x - flipTo) > .9);
      roll.To(act == "dizzy" && at > .9 && at < 2.9 ? 1.35 : 0, 11, dt);

      double[] T;
      if (ball) T = (double[])BALL.Clone();
      else if (act == "sleep") T = (double[])SLEEP.Clone();
      else if (act == "dizzy") { T = (double[])(at >= .9 && at < 2.9 ? FLOP : STAND).Clone(); if (at < .9) T[ts] = .6; }
      else if (act == "meow") { T = (double[])SIT.Clone(); bool on = at < .9; T[mouth] = B(on); T[hp] = -.25; T[eye] = B(!on); }
      else if (act == "purr") { T = (double[])SIT.Clone(); T[eye] = 0; T[hr] = Math.Sin(t * 4) * .18; }
      else if (Dnd) { T = (double[])STAND.Clone(); T[hp] = -.12; }
      else if (act == "copy" || act == "cut") { T = (double[])(sit ? SIT : STAND).Clone(); T[eye] = 0; }
      else T = (double[])(Drag ? CROUCH : sit ? SIT : STAND).Clone();
      if (!held && !ball && dist > 24 * k) {
        double u = Math.Sin(look), low = -1 + 1.62 * Smooth(-.97, -.55, u), q = u < low ? (Math.Cos(look) >= 0 ? Math.Asin(low) : PI - Math.Asin(low)) : look, h = Turn(dir.x, q);
        T[hw] = Math.Abs(h) > 2.6 ? 0 : Clamp(h, -1.05, 1.05);
      }
      blink -= dt; if (blink < .13) T[eye] = 0; if (blink < 0) blink = 2 + rnd.NextDouble() * 3;
      for (int i = 0; i < N; i++) b[i].To(T[i], i >= eye ? 45 : ball ? 22 : 14, dt);

      bool hit = paw && at < DUR[act] * .5;
      pl.To(B(hit && act != "right"), 26, dt); pr.To(B(hit && act != "left"), 26, dt); up.To(B(hit && two), 20, dt);
      hold.To(B(Dnd || (act == "copy" || act == "cut") && at < .85), 20, dt);
      twin.To(B(act == "copy" && at > .2 && at < .85), 16, dt);
      lag.To(Clamp(dir.v * .13, -1.1, 1.1), 9, dt);
    }
    Spring twin;

    void Foot(int n, double ph, double A, double Z) { p[n] += Math.Cos(ph) * A; p[n + 2] += Smooth(-.15, 1, -Math.Sin(ph)) * Z; }
    void Slap(int n, double q) { p[n] += (30 - p[n]) * q; p[n + 1] *= 1 + 1.3 * q; p[n + 2] += (25 - p[n + 2]) * q; }
    void Layer() {
      double m = gait.x * (1 - Smooth(0, .9, Math.Abs(flip.x - flipTo))), r = run.x, w = walk;
      for (int i = 0; i < N; i++) p[i] = b[i].x;
      double A = (7 + r * 6) * m, Z = (5 + r * 4) * m; bool hop = C.Kind == "rabbit", bird = C.Kind == "bird"; double off = hop ? .25 : PI + (.5 - PI) * r;
      fly = bird ? Smooth(.15, .7, r) * m : 0;
      lift = hop ? Math.Max(0, Math.Sin(w + .6)) * (7 + r * 6) * m : fly * (15 + Math.Sin(t * 9) * 2.5);
      Foot(fl, w, A, Z); Foot(fr, w + off, A, Z); Foot(bl, w + PI, A, Z); Foot(br, w + PI + off, A, Z);
      double bob = (Math.Sin(w * 2) * (1 - r) + Math.Sin(w) * 2 * r) * m;
      p[cz] += bob; p[rz] -= bob * .6; p[hz] += bob * .6; p[hx] += r * 5 * m; p[hz] -= r * 6 * m; p[ta] -= r * .6 * m;
      squash = hop ? Math.Sin(w + .6) * 2 * m : bob;
      if (bird) { p[bl] -= fly * 9; p[br] -= fly * 9; }
      double breath = Math.Sin(t * 2.2) * .55 * (1 - m); p[cz] += breath; p[rz] += breath * .5; p[hz] += breath * .8;
      Slap(fl, pl.x); Slap(fr, pr.x);
      double q = Math.Max(pl.x, pr.x), u = up.x; p[cz] += 5 * q + 7 * u; p[hz] += 3 * q + 9 * u; p[hx] -= 6 * u; p[cx] -= 5 * u;
    }

    /* ---------- 3D เล็กๆ: x = หน้า, y = ขวา, z = บน ---------- */
    V3 Spin(V3 v) {
      double x = v.x, y = v.y, z = v.z, c = Math.Cos(flip.x), s = Math.Sin(flip.x), q;
      q = x * c + z * s; z = z * c - x * s; x = q;
      c = Math.Cos(roll.x); s = Math.Sin(roll.x); q = y * c - z * s; z = y * s + z * c; y = q;
      c = Math.Cos(dir.x); s = Math.Sin(dir.x); return new V3(x * c - y * s, x * s + y * c, z);
    }
    static Pt Flat(V3 v) { return new Pt { x = v.x, y = v.y * SIN - v.z * COS, d = v.y * COS + v.z * SIN }; }
    Pt Proj(double x, double y, double z) { var v = Spin(new V3(x, y, z - 17)); v.z += 17 - roll.x * 3 + lift; return Flat(v); }
    V3 HeadVec(V3 v) {
      double x = v.x, y = v.y, z = v.z, c = Math.Cos(p[hr]), s = Math.Sin(p[hr]), q;
      q = y * c - z * s; z = y * s + z * c; y = q;
      c = Math.Cos(p[hp]); s = Math.Sin(p[hp]); q = x * c + z * s; z = z * c - x * s; x = q;
      c = Math.Cos(p[hw]); s = Math.Sin(p[hw]); return new V3(x * c - y * s, x * s + y * c, z);
    }
    Pt OnHead(double x, double y, double z) { var v = HeadVec(new V3(x, y, z)); return Proj(p[hx] + v.x, p[hy] + v.y, p[hz] + v.z); }

    /* ---------- วาด ---------- */
    sealed class Part { public Pt a, b; public double ra, rb, line, d, pad; public Color color; public bool head, collar, body, inner; public Action fn; }
    List<Part> parts; Canvas g;
    static readonly Color EDGE = Look.Hex("#fffdf9"), PAPER = Look.Hex("#fffdf8"), PINK = Look.Hex("#f7a8ad"), PAD = Look.Hex("#f58f9c"), GOLD = Look.Hex("#ffd65c"), WHITE = Colors.White, DARK = Look.Hex("#2b2733"), MOUTH = Look.Hex("#8e2f3c"), TONGUE = Look.Hex("#ff9aa2");
    Part Add(Pt a, double ra, Pt b, double rb, Color c, double bias = 0, double line = 0) { var m = new Part { a = a, ra = ra, b = b, rb = rb, color = c, line = line, d = (a.d + b.d) / 2 + bias }; parts.Add(m); return m; }

    void LimbPath(Pt a, double ra, Pt b, double rb, double grow) {
      ra += grow; rb += grow; double d = Len(b.x - a.x, b.y - a.y);
      if (d <= Math.Abs(ra - rb) + .01) { var m = ra > rb ? a : b; g.Circle(m.x, m.y, Math.Max(ra, rb)); return; }
      double q = Math.Atan2(b.y - a.y, b.x - a.x), f = Math.Acos((ra - rb) / d);
      g.MoveTo(a.x + Math.Cos(q + f) * ra, a.y + Math.Sin(q + f) * ra); g.Arc(a.x, a.y, ra, q + f, q + TAU - f); g.Arc(b.x, b.y, rb, q - f, q + f); g.Close();
    }
    void Limb(Part m, double grow, Color c) { g.Begin(); LimbPath(m.a, m.ra, m.b, m.rb, grow); g.Fill(c); }

    static readonly Brush GROUND = Ground();
    static Brush Ground() {
      var br = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(0, 0), GradientOrigin = new Point(0, 0), RadiusX = 34, RadiusY = 34 };
      br.GradientStops.Add(new GradientStop(Look.A(.32, 45, 30, 55), 4 / 34.0)); br.GradientStops.Add(new GradientStop(Look.A(0, 45, 30, 55), 1)); br.Freeze(); return br;
    }

    // วาดลงพื้นที่ SIZE x SIZE หน่วย ขยาย px เท่า
    public void Draw(DrawingContext dc, double px) {
      g = new Canvas(dc); parts = new List<Part>(); Layer(); string K = C.Kind;
      g.Save(); g.Transform(px, 0, 0, px, (AX + (act == "purr" ? Math.Sin(t * 38) * .5 : 0)) * px, AY * px);
      double far = 1 - Clamp(lift / 45, 0, .5);
      g.Save(); g.Translate(5, 1); g.Scale(far, SIN * far); g.Rotate(dir.x); g.Scale(1, .75); g.Ellipse(0, 0, 34, 34); g.Fill(GROUND); g.Restore();
      double jelly = squash * .03 + Math.Sin(t * 2.2) * .012 * (1 - gait.x); g.Scale(1 - jelly, 1 + jelly);

      Pt chest = Proj(p[cx], 0, p[cz]), rump = Proj(p[rx], 0, p[rz]), head = Proj(p[hx], p[hy], p[hz]); double front = Flat(Spin(HeadVec(new V3(1, 0, 0)))).d;
      var body = Add(chest, 11, rump, 12.5, C.Fur, 0, 1); body.body = true;
      if (K == "bird") BirdLimbs(); else Legs();
      TailParts(); EarParts(front);
      double cy = K == "cat" ? 9.5 : K == "dog" ? 8.5 : K == "rabbit" ? 9 : 6.5, cr = K == "cat" || K == "dog" ? 14 : 14.5;
      var blob = new List<KeyValuePair<Pt, double>> { new KeyValuePair<Pt, double>(head, HEAD), new KeyValuePair<Pt, double>(OnHead(2.5, -cy, -5.5), cr), new KeyValuePair<Pt, double>(OnHead(2.5, cy, -5.5), cr) };
      if (K == "dog") blob.Add(new KeyValuePair<Pt, double>(OnHead(13, 0, -8.5), 7.8));
      double top = head.d + 1; parts.Add(new Part { d = top, head = true });
      if (K == "bird") {
        double open = p[mouth] * 4, d = OnHead(20, 0, -5).d - head.d > -5 ? top + .5 : head.d - 3;
        if (open > .5) Add(OnHead(17, 0, -8), 3.2, OnHead(23.5, 0, -9 - open), 1.4, Look.Mix(C.Paw, MOUTH, .35), 0, .8).d = d - .01;
        Add(OnHead(17.5, 0, -5), 4.6, OnHead(26, 0, -6.5 + open * .3), 1.3, C.Paw, 0, .8).d = d;
      }
      if (C.Hat != "none") { var h = C.Hat == "crown" ? OnHead(0, 0, 20) : OnHead(6, 9, 18.5); parts.Add(new Part { d = top + 60, fn = () => HatOn(h) }); }
      if (hold.x > .03) {
        var q = OnHead(20, 0, -13); parts.Add(new Part { d = front > -.15 ? top + 50 : head.d - 4, fn = () => {
          if (twin.x > .03) Sheet(q.x + 9 * twin.x, q.y + 3 - 3 * twin.x, .28 * twin.x, hold.x);
          Sheet(q.x - 3 * twin.x, q.y + 3, -.1 + lag.x * .3 - .1 * twin.x, hold.x);
        } });
      }
      parts.Add(new Part { collar = true, d = Math.Max(body.d, top) - .01 });
      parts = parts.OrderBy(m => m.d).ToList(); // เรียงแบบคงลำดับเดิมเมื่อเท่ากัน

      Action<double> headPath = grow => { foreach (var c in blob) g.Circle(c.Key.x, c.Key.y, c.Value + grow); };
      foreach (double s in new[] { 5.0, 4.3, 3.6 }) { g.Begin(); headPath(s); LimbPath(chest, 11, rump, 12.5, s); g.Fill(Look.A(.09, 70, 45, 70)); } // เงาขอบจาง
      foreach (var m in parts) if (m.head) { g.Begin(); headPath(3); g.Fill(EDGE); } else if (!m.collar && m.fn == null && !m.inner) Limb(m, 3, EDGE);

      foreach (var m in parts) {
        if (m.fn != null) { m.fn(); continue; }
        if (m.collar) { CollarOn(); continue; }
        if (m.head) {
          g.Begin(); headPath(.9); g.Fill(C.Line); g.Begin(); headPath(0); g.Fill(C.Fur);
          g.Save(); g.Clip(); Face(front); g.Restore();
          if (K == "dog") Snout(front);
          continue;
        }
        if (m.line > 0) Limb(m, .9 * m.line, C.Line);
        Limb(m, 0, m.color);
        if (m.body && C.Spots.Count > 0) {
          g.Save(); g.Clip();
          foreach (var s in C.Spots) {
            double x = s.Chest ? p[cx] : p[rx], z = s.Chest ? p[cz] : p[rz], r = s.Chest ? 11 : 12.5; var c = s;
            if (C.Wrap) Cap(false, Proj(x, 0, z), r, s); else Sticker(false, v => Proj(x + v.x, v.y, z + v.z), r, s.Az, s.El, () => g.Oval(0, 0, c.W, c.H, c.C));
          }
          g.Restore();
        }
        if (m.pad > .3) {
          var e = m.b; double al = Smooth(.3, .7, m.pad);
          Sticker(false, v => { var f = Flat(Spin(v)); return new Pt { x = e.x + f.x, y = e.y + f.y }; }, 5, 0, .15, () => {
            g.Alpha = al; g.Oval(0, 1.6, 2.6, 2, PAD); for (int i = -1; i < 2; i++) g.Oval(i * 2.7, -1.6 - (i != 0 ? 0 : 1), 1.1, 1.3, PAD); g.Alpha = 1;
          });
        }
      }
      Effects(head); g.Restore();
    }

    void Legs() {
      foreach (int n in new[] { fl, fr, bl, br }) {
        bool f = n < bl; double s = n == fl || n == bl ? -1 : 1, q = n == fl ? pl.x : n == fr ? pr.x : 0; var foot = Proj(p[n], p[n + 1], p[n + 2]);
        Add(Proj(p[f ? cx : rx], s * 6, p[f ? cz : rz] - 4), 5.6, foot, 5, (n == bl ? C.LegBL : n == fr ? C.LegFR : null) ?? C.Fur, 0, 1);
        Add(foot, 5.1, Proj(p[n] + 1.2, p[n + 1], p[n + 2]), 5.3 + q * 1.4, C.Paw, .1).pad = q;
      }
    }
    void BirdLimbs() {
      for (int s = -1; s < 2; s += 2) {
        int n = s < 0 ? bl : br; double q = s < 0 ? pl.x : pr.x, x = p[n] + 8, y = p[n + 1] * .75, z = p[n + 2] - 2.5; var ankle = Proj(x, y, z);
        Add(Proj(p[rx] + 5, s * 5, p[rz] - 8), 1.9, ankle, 1.9, C.Paw, -.5);
        for (int j = -1; j < 2; j++) Add(ankle, 1.9, Proj(x + 5, y + j * 3.4, z), 1.7, C.Paw, .1);
        double f = fly * (.55 + .45 * Math.Sin(t * 24)); Func<double, double, double, double> mid = (a, b2, c) => a + (b2 - a) * f + (c - a - (b2 - a) * f) * q;
        Add(Proj(p[cx] - 2, s * 9.5, p[cz] + 4), 6.2, Proj(mid(p[cx] - 13, p[cx] - 9, p[cx] + 17), s * mid(14, 30, 22), mid(p[cz] - 4, p[cz] + 13, p[cz] + 12)), 3.6, C.Ear[s < 0 ? 0 : 1], 1, 1);
      }
    }
    void TailParts() {
      if (C.Kind == "rabbit") { var r0 = Proj(p[rx] - 11, lag.x, p[rz] + 1); Add(r0, 6.2, r0, 6.2, C.Tail[0], 0, 1); return; }
      if (C.Kind == "bird") { for (int j = -1; j < 2; j++) Add(Proj(p[rx] - 8, j * 2, p[rz] + 1), 3.6, Proj(p[rx] - 21, j * 6 + lag.x * 3, p[rz] + 6 + (j != 0 ? 0 : 1.5) + squash), 3.2, C.Ear[0], j != 0 ? 0 : .3, .8); return; }
      bool dog = C.Kind == "dog", happy = act == "purr" || act == "meow"; double x = p[rx] - 9, y = 0, z = p[rz] + 4, a = p[ta] + (dog && p[ta] > 0 ? .35 : 0); var prev = Proj(x, y, z);
      for (int i = 0; i < (dog ? 6 : 8); i++) {
        double sway = dog ? Math.Sin(t * (happy ? 20 : 9) - i * .3) * (p[eye] < .5 && !happy ? .05 : .55) : Math.Sin(t * 2.6 - i * .5) * p[ts] + (p[ta] < .3 && p[eye] < .5 ? .25 : 0);
        x -= Math.Cos(a) * 4.3; y += sway * 3 + lag.x * i * .65; z = Math.Max(4 - 40 * Math.Abs(Math.Sin(flip.x)), z + Math.Sin(a) * 4.3);
        var nx = Proj(x, y, z); double r = dog ? 5 - Math.Abs(i - 2.5) * .3 : 4 + i * .13; Add(prev, r, nx, r, C.Tail[i % C.Tail.Length]); prev = nx; a += dog ? .3 : p[tc];
      }
    }
    void EarParts(double front) {
      string type = C.Ears; double tw = Math.Sin(t * 1.1) > .985 ? Math.Sin(t * 45) * 1.6 : 0, o = Smooth(0, .35, front);
      Action<Pt, double, Pt, double, double> inner = (a, ra, b2, rb, bias) => { if (front > 0) Add(a, ra * o, b2, rb * o, PINK, bias).inner = true; };
      if (type == "none") return;
      if (type == "tuft") {
        foreach (var q in new[] { new V3(-4.5, 26, 2.2), new V3(4.5, 26.5, 2.2), new V3(0, 29, 2.6) }) Add(OnHead(0, q.x * .4, 18), 3.4, OnHead(-3 - run.x * 4, q.x + lag.x, q.y), q.z, C.Ear[0], -1, .7); return;
      }
      for (int s = -1; s < 2; s += 2) {
        var c = C.Ear[s < 0 ? 0 : 1]; double w = s > 0 ? tw : 0, lg = lag.x * 2.5, back = run.x * 9;
        if (type == "pointy") {
          Add(OnHead(0, s * 11, 14), 8.2, OnHead(-1, s * 15.5 + w, 26), 3, c, -1, .5);
          inner(OnHead(4.5, s * 11.8, 15.5), 4.5, OnHead(2.4, s * 14.8 + w, 22.5), 1.8, -.6);
        } else if (type == "round") {
          var a = OnHead(-1, s * 14.5, 17 + w * .5); Add(a, 8, a, 8, c, -1, .5); var q = OnHead(4, s * 14.5, 17); inner(q, 4.6, q, 4.6, -.6);
        } else if (type == "long") {
          Pt a = OnHead(-1, s * 8, 16), q = OnHead(-3 - back * .4, s * 10.5 + w + lg * .4, 31), e = OnHead(-5 - back, s * 12.5 + w * 2 + lg, 44 - back * .5);
          Add(a, 5.4, q, 6.3, c, -1, .5); Add(q, 6.3, e, 4.2, c, -.9); var f = OnHead(2.6 - back * .4, s * 10.5 + w + lg * .4, 30);
          inner(OnHead(3.5, s * 8.4, 18), 2.4, f, 3.6, -.5); inner(f, 3.6, OnHead(-.5 - back, s * 12.3 + w * 2 + lg, 41 - back * .5), 2, -.5);
        } else {
          bool lop = type == "lop"; Add(OnHead(-2, s * 14, lop ? 15 : 14), 6, OnHead(-back * .4, s * (lop ? 23 : 22.5) + lg * .6, (lop ? -10 : -3) - squash * 1.5 + run.x * 7), lop ? 7.4 : 7, c, 3, .9);
        }
      }
    }
    void Sheet(double x, double y, double tilt, double s) {
      g.Save(); g.Translate(x, y); g.Rotate(tilt + Math.Sin(walk) * .1 * gait.x); g.Scale(s, s);
      g.Begin(); g.MoveTo(-8.5, -4); g.LineTo(4, -4); g.LineTo(8.5, .5); g.LineTo(8.5, 17); g.LineTo(-8.5, 17); g.Close(); g.Stroke(EDGE, 4.6); g.Stroke(Look.Hex("#8d8494"), 1.6); g.Fill(WHITE);
      g.Begin(); g.MoveTo(4, -4); g.LineTo(4, .5); g.LineTo(8.5, .5); g.Close(); g.Fill(Look.Hex("#d9d3e0"));
      g.Begin(); g.MoveTo(-5, 4.5); g.LineTo(5, 4.5); g.MoveTo(-5, 8.5); g.LineTo(5, 8.5); g.MoveTo(-5, 12.5); g.LineTo(1, 12.5); g.Stroke(C.Collar, 1.5); g.Restore();
    }
    void HatOn(Pt o) {
      var c = C.Collar; g.Save(); g.Translate(o.x, o.y);
      if (C.Hat == "bow") {
        g.Rotate(.25); g.Begin(); foreach (int s in new[] { -1, 1 }) { g.MoveTo(0, 0); g.QuadTo(s * 5, -8, s * 11, -6); g.QuadTo(s * 13, 0, s * 11, 6); g.QuadTo(s * 5, 7, 0, 0); } g.Stroke(EDGE, 4.5); g.Fill(c);
        g.Oval(0, 0, 3.2, 3.4, Look.Mix(c, Look.Hex("#3a2a35"), .22)); g.Oval(-7, -2, 2, 1.2, Look.A(.55, 255, 255, 255));
      } else if (C.Hat == "flower") {
        g.Begin(); for (int i = 0; i < 5; i++) { double a = i / 5.0 * TAU - PI / 2; g.Circle(Math.Cos(a) * 4.6, Math.Sin(a) * 4.6, 4); } g.Stroke(EDGE, 4.5); g.Fill(c); g.Oval(0, 0, 3, 3, GOLD);
      } else {
        g.Begin(); g.MoveTo(-10, 3); g.LineTo(-11, -9); g.LineTo(-5, -4); g.LineTo(0, -12); g.LineTo(5, -4); g.LineTo(11, -9); g.LineTo(10, 3); g.QuadTo(0, 6.5, -10, 3); g.Stroke(EDGE, 4.5); g.Fill(Look.Hex("#ffcf4d"));
        g.Oval(-5.5, .6, 1.6, 1.6, c); g.Oval(0, 1.6, 1.6, 1.6, c); g.Oval(5.5, .6, 1.6, 1.6, c);
      }
      g.Restore();
    }
    void CollarOn() {
      double x = p[cx] + (p[hx] - p[cx]) * .3, z = p[cz] + 6, r = 10.5; g.Begin();
      for (int i = 0; i < 20; i++) { double a = i / 20.0 * TAU; var v = Proj(x + Math.Cos(a) * r, Math.Sin(a) * r, z - Math.Cos(a) * 3); g.LineTo(v.x, v.y); }
      g.Close(); g.Stroke(C.Collar, 3.6); g.Fill(C.Collar); double f = Spin(new V3(1, 0, 0)).y;
      if (f > -.5) { var o = Proj(x + r + 2, 0, z - 6); double q = 3.9 * Smooth(-.5, -.1, f); g.Oval(o.x, o.y, q, q, GOLD); g.Stroke(Look.Hex("#b27a1c"), .9); g.Oval(o.x, o.y + q * .35, q * .28, q * .28, Look.Hex("#7d5210")); g.Oval(o.x - q * .35, o.y - q * .4, q * .28, q * .2, WHITE); }
    }
    V3 Local(bool onHead, double x, double y, double z) { var v = new V3(x, y, z); return onHead ? HeadVec(v) : v; }
    void Sticker(bool onHead, Func<V3, Pt> place, double R, double az, double el, Action fn) {
      double ca = Math.Cos(az), sa = Math.Sin(az), ce = Math.Cos(el), se = Math.Sin(el);
      if (Flat(Spin(Local(onHead, ca * ce, sa * ce, se))).d < .04) return;
      Pt u = Flat(Spin(Local(onHead, sa, -ca, 0))), v = Flat(Spin(Local(onHead, ca * se, sa * se, -ce))), o = place(new V3(ca * ce * R, sa * ce * R, se * R));
      g.Save(); g.Transform(u.x, u.y, v.x, v.y, o.x, o.y); fn(); g.Restore();
    }
    void Cap(bool onHead, Pt o, double R, Mark m) {
      double ca = Math.Cos(m.Az), sa = Math.Sin(m.Az), ce = Math.Cos(m.El), se = Math.Sin(m.El); bool seen = false; g.Begin();
      for (int i = 0; i < 40; i++) {
        double a = i / 40.0 * TAU, c = Math.Cos(a), s = Math.Sin(a), q = 1 / Len(c * R / m.W, s * R / m.H), k = Math.Cos(q), n = Math.Sin(q);
        var v = Flat(Spin(Local(onHead, ca * ce * k + (sa * c - ca * se * s) * n, sa * ce * k + (-ca * c - sa * se * s) * n, se * k + ce * s * n)));
        double l = Len(v.x, v.y), e = v.d > 0 ? R : R * 1.5 / (l == 0 ? 1 : l); seen |= v.d > 0; g.LineTo(o.x + v.x * e, o.y + v.y * e);
      }
      if (seen) { g.Close(); g.Fill(m.C); }
    }
    void Smile(double y, double w) { g.Begin(); g.Arc(-w, y, w, .1, PI - .2); g.MoveTo(w * 1.98, y + .2 * w); g.Arc(w, y, w, .2, PI - .1); g.Stroke(C.Lip ?? C.Ink, 1.25); }
    void Snout(double front) {
      double show = Smooth(-.05, .2, front); if (show == 0) return; double open = p[mouth]; bool happy = act == "purr" || run.x > .4;
      Action<double, Action> put = (el, fn) => Sticker(true, v => OnHead(13 + v.x, v.y, -8.5 + v.z), 7.6, 0, el, () => { g.Alpha = show; fn(); g.Alpha = 1; });
      put(-.25, () => {
        if (open > .1) { g.Oval(0, 1, 3.7, 3.5 * open, MOUTH); g.Oval(0, 2.4, 2.4, 1.7 * open, TONGUE); }
        else { if (happy) g.Oval(0, 2.8, 2.2, 2.8, Look.Hex("#ff8f9b")); Smile(-.2, 2.1); }
      });
      put(.42, () => { g.Oval(0, 0, 3.1, 2.2, Look.Hex("#3a2a35")); g.Oval(-.9, -.8, .95, .5, Look.A(.7, 255, 255, 255)); });
    }
    void Face(double front) {
      string K = C.Kind; Color ink = C.Ink; Action<double, double, Action> put = (az, el, fn) => Sticker(true, v => OnHead(v.x, v.y, v.z), HEAD, az, el, fn);
      foreach (var k in C.Marks) { var m = k; if (C.Wrap) Cap(true, OnHead(0, 0, 0), HEAD, m); else put(m.Az, m.El, () => g.Oval(0, 0, m.W, m.H, m.C)); }
      if (K == "dog") {
        var c = C.Pattern == "mask" ? C.Marks[1].C : C.Pattern == "cheek" ? C.Marks[0].C : C.Muzzle ?? Look.Mix(C.Fur, WHITE, C.Glow ? .16 : .5); var o = OnHead(13, 0, -8.5); double w = Smooth(-.1, .35, front);
        put(0, -.42, () => g.Oval(0, 0, 9.5 * w, 7.5 * w, c)); g.Oval(o.x, o.y, 7.9 * w, 7.9 * w, c);
      } else if (C.Muzzle != null) put(0, -.42, () => g.Oval(0, 0, 9.5, 7.5, C.Muzzle.Value));
      foreach (int s in new[] { -1, 1 }) put(s * .86, -.36, () => { g.Alpha = act == "purr" ? .95 : .62; g.Oval(0, 0, 4.2, 2.6, C.Blush); g.Alpha = 1; });
      foreach (int q in new[] { -1, 1 }) { int s = q; put(s * (K == "dog" ? .56 : .5), K == "dog" ? .06 : -.07, () => {
        int side = s < 0 ? 0 : 1; Color? rim = C.Eyes == null ? null : C.Eyes[side]; Color lid = C.Lid ?? rim ?? ink;
        if (act == "dizzy") { g.Begin(); for (int i = 0; i < 22; i++) { double r = i * .23, a = i * .62 + t * 6 * s; g.LineTo(Math.Cos(a) * r, Math.Sin(a) * r); } g.Stroke(lid, 1.5); }
        else if (p[eye] < .35) { g.Begin(); if (act == "sleep") g.Arc(0, -1.5, 4.4, .3, PI - .3); else g.Arc(0, 2.4, 4.4, PI + .3, TAU - .3); g.Stroke(lid, 2); }
        else {
          double e = p[eye]; Color tint = C.Eye[side]; if (rim != null && !C.Glow) g.Oval(0, 0, 6.7, 7.7 * e, rim.Value);
          if (C.Glow) { g.Oval(0, 0, 5.9, 6.9 * e, tint); g.Oval(0, 0, 4.1, 5.7 * e, ink); }
          else { g.Oval(0, 0, 5.7, 6.7 * e, ink); g.Save(); g.Clip(); g.Oval(0, 4.4 * e, 5.2, 5 * e, tint); g.Oval(0, .6 * e, 3.1, 4.2 * e, ink); g.Restore(); }
          g.Oval(1.6, -2.7 * e, 2.1, 2.2 * e, WHITE); g.Oval(-1.9, 2.4 * e, 1.1, 1.1 * e, WHITE);
        }
      }); }
      if (K == "cat" || K == "rabbit") {
        put(0, -.36, () => {
          if (p[mouth] > .1) { g.Oval(0, 4, 3.6, 4 * p[mouth], MOUTH); g.Oval(0, 5.6, 2.4, 1.9 * p[mouth], TONGUE); } else Smile(1.2, 2);
          if (K == "rabbit") { g.Begin(); g.MoveTo(-1.5, 2.2); g.LineTo(1.5, 2.2); g.LineTo(1.5, 4.9); g.LineTo(-1.5, 4.9); g.Close(); g.Fill(WHITE); g.Stroke(C.Line, .7); }
          g.Oval(0, -.6 + (K == "rabbit" ? Math.Sin(t * 11) * .25 : 0), 2, 1.4, C.Nose);
        });
        foreach (int q in new[] { -1, 1 }) { int s = q; put(s * 1.12, -.3, () => { g.Begin(); foreach (int i in new[] { -1, 1 }) { g.MoveTo(-s, i * 1.9); g.LineTo(-s * 7, i * 3); } g.Stroke(C.Whisker, .9); }); }
      }
    }
    void Effects(Pt h) {
      if (act == "sleep" && at > .6) for (int i = 0; i < 3; i++) { double u = (at * .4 + i / 3.0) % 1; g.Alpha = Math.Sin(u * PI); g.Say("z", h.x + 17 + u * 16 + Math.Sin(u * 7) * 2, h.y - 22 - u * 34, 9 + u * 8, Look.Hex("#4a4560"), PAPER); }
      if (act == "purr") for (int i = 0; i < 3; i++) { double u = (at * .7 + i / 3.0) % 1; g.Alpha = Math.Sin(u * PI); Heart(h.x + (i - 1) * 17, h.y - 30 - u * 24, 4 + u * 3); }
      g.Alpha = 1;
      if (act == "dizzy" && at > .9) for (int i = 0; i < 4; i++) { double u = at * 4 + i * TAU / 4; Star(h.x + Math.Cos(u) * 25, h.y - 24 + Math.Sin(u) * 6, 4.5); }
      string words = null; if (act == "meow") words = C.Say; else if (act != null) WORDS.TryGetValue(act, out words);
      if (words != null) {
        double s = Math.Max(.001, Math.Min(1, at * 9) * Math.Min(1, Math.Max(0, (DUR[act] - at) * 9)));
        g.Save(); g.Translate(h.x, h.y - 56 - C.Top); g.Scale(s, s);
        g.Begin(); g.MoveTo(-5, 11); g.LineTo(1, 21); g.LineTo(7, 11); g.Close(); g.Fill(PAPER); g.Stroke(DARK, 2);
        g.Ellipse(0, 0, 36, 14); g.Fill(PAPER); g.Stroke(DARK, 2);
        g.Begin(); g.MoveTo(-4, 9); g.LineTo(6, 9); g.LineTo(6, 13); g.LineTo(-4, 13); g.Close(); g.Fill(PAPER);
        g.Say(words, 0, 1, words.Length > 7 ? 12.5 : 14, DARK, PAPER); g.Restore();
      } else if (Load) for (int i = 0; i < 8; i++) {
        double u = i / 8.0 * TAU, on = ((t * 1.2 - i / 8.0) % 1 + 1) % 1, x = h.x + Math.Cos(u) * 9, y = h.y - 47 - C.Top + Math.Sin(u) * 9;
        g.Oval(x, y, 3.4, 3.4, PAPER); g.Alpha = 1 - on * .8; g.Oval(x, y, 2.3, 2.3, C.Collar); g.Alpha = 1;
      }
    }
    void Heart(double x, double y, double r) {
      g.Begin(); g.MoveTo(x, y + r); g.CurveTo(x - r * 2, y - r * .3, x - r, y - r * 1.5, x, y - r * .4); g.CurveTo(x + r, y - r * 1.5, x + r * 2, y - r * .3, x, y + r); g.Stroke(PAPER, 2.5); g.Fill(Look.Hex("#e4576b"));
    }
    void Star(double x, double y, double r) {
      g.Begin(); for (int i = 0; i < 10; i++) { double a = i * PI / 5 - PI / 2, q = i % 2 == 1 ? r * .45 : r; g.LineTo(x + Math.Cos(a) * q, y + Math.Sin(a) * q); } g.Close(); g.Stroke(PAPER, 2.5); g.Fill(Look.Hex("#f2b632"));
    }

    // ภาพนิ่ง กรอบ 84 x 110 หน่วยเหมือนในหน้าตั้งค่า
    public static BitmapSource Portrait(Look c, double w, double x0 = -42, double y0 = -96, double vw = 84, double vh = 110, Action<Pet> with = null) {
      var pet = new Pet(c, 0, 0); pet.dir.x = .95; if (with != null) with(pet);
      double k = w / vw; var v = new DrawingVisual();
      using (var dc = v.RenderOpen()) { dc.PushTransform(new TranslateTransform(-(AX + x0) * k, -(AY + y0) * k)); pet.Draw(dc, k); dc.Pop(); }
      var r = new RenderTargetBitmap((int)Math.Round(w), (int)Math.Round(vh * k), 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
  }
}
