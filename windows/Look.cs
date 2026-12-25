// ค่าแต่งตัว -> ชุดสีและลาย (คู่กับ make() ใน cat-cursor.js)
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace TinyCursor {
  sealed class Mark { public bool Chest; public double Az, El, W, H; public Color C; }

  sealed class Look {
    public string Kind, Pattern, Ears, Hat, Say;
    public Color Fur, Paw, Collar, Line, Ink, Blush, Nose, Whisker;
    public Color? Lid, Lip, Muzzle;
    public Color[] Ear, Eye, Tail; public Color?[] Eyes;
    public Color? LegBL, LegFR;
    public bool Glow, Wrap; public double Top;
    public readonly List<Mark> Marks = new List<Mark>(), Spots = new List<Mark>();

    public static readonly Dictionary<string, object> Default = new Dictionary<string, object> {
      { "kind", "cat" }, { "fur", "#fffaf1" }, { "pattern", "patch" }, { "mark", "#f7ab62" }, { "mark2", "#5b4d58" }, { "eye", "#8fcf6d" }, { "collar", "#ef5b62" } };
    static readonly string[] KINDS = { "cat", "dog", "rabbit", "bird" }, KIND_EARS = { "pointy", "floppy", "long", "tuft" }, SAYS = { "เหมียว!", "โฮ่ง!", "ฟุดฟิด!", "จิ๊บๆ!" };
    static readonly string[] EARS = { "pointy", "floppy", "round", "long", "lop", "tuft", "none" }, HATS = { "none", "bow", "flower", "crown" };
    static readonly string[] PATTERNS = { "plain", "patch", "stripe", "spot", "mask", "cheek", "saddle" };

    public static Color Hex(string h) { int n = Convert.ToInt32(h.Substring(1), 16); return Color.FromRgb((byte)(n >> 16), (byte)(n >> 8), (byte)n); }
    public static Color A(double a, int r, int g, int b) { return Color.FromArgb((byte)Math.Round(a * 255), (byte)r, (byte)g, (byte)b); }
    static byte Mid(byte a, byte b, double t) { return (byte)Math.Floor(a + (b - a) * t + .5); }
    public static Color Mix(Color a, Color b, double t) { return Color.FromRgb(Mid(a.R, b.R, t), Mid(a.G, b.G, t), Mid(a.B, b.B, t)); }
    static double Light(Color c) { return (c.R * .3 + c.G * .59 + c.B * .11) / 255; }

    static string Str(IDictionary<string, object> o, string k) { object v; return o.TryGetValue(k, out v) ? v as string : null; }
    static Color Pick(IDictionary<string, object> o, string k, Color d) { var v = Str(o, k); return v != null && Regex.IsMatch(v, "\\A#[0-9a-fA-F]{6}\\z") ? Hex(v) : d; }
    static string One(IDictionary<string, object> o, string k, string[] list, string d) { var v = Str(o, k); return Array.IndexOf(list, v) < 0 ? d : v; }

    void M(double az, double el, double w, double h, Color c) { Marks.Add(new Mark { Az = az, El = el, W = w, H = h, C = c }); }
    void P(char on, double az, double el, double w, double h, Color c) { Spots.Add(new Mark { Chest = on == 'c', Az = az, El = el, W = w, H = h, C = c }); }

    public Look(IDictionary<string, object> o) {
      if (o == null) o = Default;
      const double PI = Math.PI;
      Color white = Hex("#ffffff"), orange = Hex("#f7ab62"); int[] both = { -1, 1 };
      Kind = One(o, "kind", KINDS, "cat"); int ki = Array.IndexOf(KINDS, Kind); bool bird = Kind == "bird", dog = Kind == "dog";
      Fur = Pick(o, "fur", Hex("#fffaf1")); Pattern = One(o, "pattern", PATTERNS, "plain");
      Color m = Pick(o, "mark", orange), m2 = Pick(o, "mark2", Pattern == "patch" || Pattern == "saddle" ? (Light(m) < .4 ? orange : Hex("#5b4d58")) : m);
      bool dark = Light(Fur) < .35, masked = Pattern == "mask" && !bird, darkMask = Light(m) < .5; Glow = dark;
      Color eye = Pick(o, "eye", Hex("#8fcf6d"));
      Eye = new[] { eye, string.IsNullOrEmpty(Str(o, "eye2")) ? eye : Pick(o, "eye2", eye) };
      Paw = Pick(o, "paw", masked ? m : bird ? Hex("#ff9d4a") : Fur);
      Ears = One(o, "ears", EARS, KIND_EARS[ki]); Hat = One(o, "hat", HATS, "none"); Say = SAYS[ki];
      if (!string.IsNullOrEmpty(Str(o, "ear"))) { var e = Pick(o, "ear", Fur); Ear = new[] { e, e }; }
      else Ear = Pattern == "patch" ? new[] { m, m2 } : masked ? new[] { m, m } : new[] { Fur, Fur };
      Collar = Pick(o, "collar", Hex("#ef5b62"));
      var ln = Mix(Fur, Hex("#5a2540"), .62); Line = dark ? A(.55, 150, 138, 176) : A(.36, ln.R, ln.G, ln.B);
      Ink = Hex(dark ? "#1d1924" : "#3a2a35"); if (dark) Lid = Hex("#ffe3a1"); Blush = Pick(o, "blush", Hex(dark ? "#ff8297" : "#ff9fa8"));
      Nose = dark ? Hex("#f2939f") : Mix(Mix(Fur, Hex("#f07f8c"), .8), Hex("#e8707c"), .3);
      if (dark || Pattern == "mask" && darkMask) Lip = Hex("#fbeee0");
      Whisker = dark ? A(.5, 235, 225, 245) : A(.4, 90, 60, 70);
      if (Paw != Fur && Pattern != "mask" && Pattern != "cheek" && !bird) Muzzle = Paw;
      Wrap = Pattern == "patch" || Pattern == "saddle";
      if (Pattern == "patch" && dog) {
        M(-1.02, .36, 15, 17, m); M(1.04, .4, 14.5, 16.5, m2); M(-2.5, .3, 15, 15, m); M(2.6, .05, 9, 10, m2);
        P('r', PI, 1.15, 13, 12, m2); P('r', -1.75, .3, 12, 12, m2); P('c', 1.55, .35, 11, 11, m); P('r', 1.9, .1, 6, 6, m);
        LegBL = m2; LegFR = m;
        Eyes = new[] { Light(m) < .42 ? Mix(m, Fur, .7) : (Color?)null, Light(m2) < .42 ? Mix(m2, Fur, .7) : (Color?)null };
      } else if (Pattern == "patch") {
        M(-.95, .85, 13, 12, m); M(1, .9, 12, 12, m2); M(2.7, .3, 13, 14, m);
        P('c', -1.5, .5, 8, 7, m); P('r', 1.5, .5, 9, 8, m2); P('r', -2, .8, 8, 7, m2); P('c', 1.4, .7, 5, 5, m);
      } else if (Pattern == "stripe") {
        M(0, .95, 1.7, 5, m); M(PI, .6, 2, 7, m);
        foreach (int s in both) { M(s * .34, .92, 1.5, 4, m); M(s * 1.5, .1, 5, 1.6, m); M(s * 1.5, -.2, 4, 1.5, m); M(s * 2.7, .6, 1.7, 5, m); }
        foreach (int s in both) { P('c', s * 1.5, .5, 1.7, 7, m); P('r', s * 1.5, .5, 1.7, 8, m); P('r', s * 2.17, .5, 1.6, 7, m); }
      } else if (Pattern == "spot") {
        M(.25, .95, 2.6, 2.6, m); M(-.5, .8, 1.9, 1.9, m); M(PI, .3, 3, 3, m);
        foreach (int s in both) { M(s * 1.5, .5, 2.8, 2.8, m); M(s * 2.2, 0, 2.6, 2.6, m); }
        foreach (int s in both) { P('c', s * 1.3, .5, 2.4, 2.4, m); P('r', s * 1.6, .7, 3, 3, m); P('r', s * 2.2, .1, 2.4, 2.4, m); }
      } else if (Pattern == "mask") { M(0, -.3, 15, 10.5, Mix(m, Fur, .45)); M(0, -.36, 11, 8, Mix(m, Fur, .15)); }
      else if (Pattern == "cheek") {
        M(0, -.55, 13, 8, m); foreach (int s in both) { M(s * .62, -.5, 10, 8, m); M(s * .4, .42, 2.8, 1.8, m); }
        P('c', 0, -.1, 9, 10, m);
      } else if (Pattern == "saddle") {
        foreach (int s in both) M(s * .95, .42, 12, 15, m); M(PI, .3, 18, 17, m);
        P('r', PI, 1.2, 12, 13, m2); P('c', PI, 1.3, 9, 11, m2);
      }
      Color f = Fur;
      Tail = Pattern == "patch" && dog ? new[] { m2, m2, m2, m2, f, f } : Pattern == "patch" ? new[] { m2, m2, m2, m, m, m, f, f } : Pattern == "stripe" ? new[] { f, m } : masked ? new[] { m }
        : Pattern == "saddle" ? new[] { m2, m2, m2, m2, f, f, f, f } : Pattern == "cheek" && dog ? new[] { f, f, f, f, m, m } : new[] { Kind == "rabbit" ? Mix(f, white, .55) : Ear[0] };
      Top = Ears == "long" ? 17 : Hat == "crown" ? 9 : 0;
    }
  }
}
