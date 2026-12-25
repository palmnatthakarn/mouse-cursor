// หน้าต่างโปร่งใสที่คลิกทะลุได้ ลอยเหนือทุกโปรแกรม
using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TinyCursor {
  sealed class Overlay : NativeWindow {
    readonly Config cfg; readonly Thread thread; volatile bool quit; volatile string order;
    Pet pet; Look look; Spring fade; bool shown, noCapture; double cutAt = -9, copyAt = -9, now;
    IntPtr screen, mem, dib, old, bits; int size; RenderTargetBitmap target;

    public Overlay(Config cfg) { this.cfg = cfg; thread = new Thread(Run) { IsBackground = true, Name = "pet" }; thread.SetApartmentState(ApartmentState.STA); thread.Start(); }
    public void Stop() { quit = true; thread.Join(2000); }
    public void Order(string act) { order = act; }

    static bool Down(int key) { return (Win.GetAsyncKeyState(key) & 0x8000) != 0; }

    void Run() {
      try { Loop(); } catch (Exception e) { Program.Log(e); }
    }
    void Loop() {
      // LAYERED | TRANSPARENT | TOOLWINDOW | TOPMOST | NOACTIVATE
      CreateHandle(new CreateParams { Caption = "TinyCursorPet", Style = unchecked((int)0x80000000), ExStyle = 0x80000 | 0x20 | 0x80 | 0x8 | 0x08000000 });
      Win.RegisterRawInputDevices(new[] { new RAWDEV { Page = 1, Usage = 2, Flags = 0x100, Target = Handle } }, 1, System.Runtime.InteropServices.Marshal.SizeOf(typeof(RAWDEV)));
      Win.AddClipboardFormatListener(Handle);
      IntPtr wait = Win.LoadCursor(IntPtr.Zero, (IntPtr)32514), busy = Win.LoadCursor(IntPtr.Zero, (IntPtr)32650);
      screen = Win.GetDC(IntPtr.Zero); mem = Win.CreateCompatibleDC(screen);
      POINT at; Win.GetCursorPos(out at); look = cfg.Look; pet = new Pet(look, at.X - 90, at.Y); pet.OnPlay = n => Voice.Play(n, look.Kind, cfg.Volume); pet.Play("both");
      var v = new DrawingVisual(); var clock = Stopwatch.StartNew(); double last = 0, slow = -9, top = -9, waiting = 0; double dpi = Dpi(at); double painted = -9; bool block = false, vKey = false, xKey = false; MSG m;

      while (!quit) {
        while (Win.PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { Win.TranslateMessage(ref m); Win.DispatchMessage(ref m); }
        now = clock.Elapsed.TotalSeconds; double dt = now - last; last = now;
        POINT q; if (Win.GetCursorPos(out q)) at = q;
        if (now - slow > .15) { // เรื่องที่ไม่ต้องเช็กทุกเฟรม
          if (Config.CanHideCapture && cfg.HideCapture != noCapture) { noCapture = !noCapture; Win.SetWindowDisplayAffinity(Handle, noCapture ? 0x11u : 0u); } // 0x11 = ไม่ติดในภาพแคปและวิดีโออัดจอ
          slow = now; dpi = Dpi(at); int s; block = cfg.Paused || OverSettings(at) || cfg.HideFull && Win.SHQueryUserNotificationState(out s) == 0 && s >= 2 && s <= 4;
          var ci = new CURSORINFO { Size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(CURSORINFO)) };
          waiting = Win.GetCursorInfo(ref ci) && ci.Cursor != IntPtr.Zero && (ci.Cursor == wait || ci.Cursor == busy) ? waiting + 1 : 0; pet.Load = waiting > 2;
        }
        if (look != cfg.Look) pet.C = look = cfg.Look;
        pet.Scale = cfg.Scale * dpi; pet.Move(at.X, at.Y);
        bool held = Down(1) || Down(2) || Down(4);
        if (held && !pet.Dnd && pet.Drag) { var h = Win.FindWindow("SysDragImage", null); if (h != IntPtr.Zero && Win.IsWindowVisible(h)) pet.Carry(true); } // กำลังลากไฟล์
        if (!held) { pet.Release(); if (pet.Dnd) { pet.Carry(false); if (!Down(27)) pet.Play("paste"); } }
        // ดูแค่ว่ากด Ctrl+X / Ctrl+V อยู่ไหม ไม่อ่านปุ่มอื่นและไม่อ่านสิ่งที่ก๊อปปี้
        bool ctrl = Down(17), vk = ctrl && Down(0x56), xk = ctrl && Down(0x58);
        if (vk && !vKey && !block) pet.Play("paste"); if (xk && !xKey) cutAt = now; vKey = vk; xKey = xk;
        string o = order; if (o != null) { order = null; pet.Play(o); }

        fade.To(block ? 0 : 1, 14, Math.Min(.1, dt));
        if (block && fade.x < .02) { if (shown) { Win.ShowWindow(Handle, 0); shown = false; } pet.X.x = at.X - 60 * pet.Scale; pet.Y.x = at.Y + 24 * pet.Scale; pet.X.v = pet.Y.v = 0; last = clock.Elapsed.TotalSeconds; Thread.Sleep(60); continue; }
        pet.Step(dt);
        if (!shown || now - painted > (pet.Resting ? .06 : .0105)) { painted = now; Paint(v); } // นั่งเฉยๆ วาดแค่ราว 15 ครั้งต่อวินาที เพื่อประหยัดเครื่อง
        if (!shown) { Win.ShowWindow(Handle, 8); shown = true; }
        if (now - top > 2) { top = now; Win.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
        double before = clock.Elapsed.TotalSeconds; if (Win.DwmFlush() != 0 || clock.Elapsed.TotalSeconds - before < .001) Thread.Sleep(8);
        if (pet.Resting) Thread.Sleep(12);
      }
      Win.SelectObject(mem, old); Win.DeleteObject(dib); DestroyHandle();
    }

    void Paint(DrawingVisual v) {
      double k = pet.Scale, px = Math.Min(4, k); int n = (int)Math.Ceiling(Pet.SIZE * px);
      if (n != size) {
        if (dib != IntPtr.Zero) { Win.SelectObject(mem, old); Win.DeleteObject(dib); }
        var bi = new BITMAPINFO { Size = 40, Width = n, Height = -n, Planes = 1, Bits = 32 };
        dib = Win.CreateDIBSection(screen, ref bi, 0, out bits, IntPtr.Zero, 0); old = Win.SelectObject(mem, dib); size = n;
        target = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32);
      }
      // วาดเศษพิกเซลลงในภาพ การเคลื่อนที่ช้าๆ จึงไม่กระตุกทีละพิกเซล
      double x = pet.X.x - Pet.AX * px, y = pet.Y.x - Pet.AY * px; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
      using (var dc = v.RenderOpen()) { dc.PushTransform(new TranslateTransform(x - ix, y - iy)); pet.Draw(dc, px); dc.Pop(); }
      target.Clear(); target.Render(v); target.CopyPixels(new System.Windows.Int32Rect(0, 0, n, n), bits, n * n * 4, n * 4);
      var at = new POINT(ix, iy); var sz = new POINT(n, n); var from = new POINT(0, 0);
      var b = new BLEND { Alpha = (byte)Math.Max(0, Math.Min(255, fade.x * 255)), Format = 1 };
      Win.UpdateLayeredWindow(Handle, screen, ref at, ref sz, mem, ref from, 0, ref b, 2);
    }

    static double Dpi(POINT p) { uint x, y; return Win.GetDpiForMonitor(Win.MonitorFromPoint(p, 2), 0, out x, out y) == 0 ? x / 96.0 : 1; }
    static readonly StringBuilder text = new StringBuilder(200);
    static bool OverSettings(POINT p) { text.Length = 0; Win.GetWindowText(Win.GetAncestor(Win.WindowFromPoint(p), 2), text, 200); return text.ToString().Contains(Program.SettingsTitle); }

    protected override void WndProc(ref Message m) {
      if (m.Msg == 0xFF && pet != null) {
        int head = IntPtr.Size == 8 ? 24 : 16, n = 0; Win.GetRawInputData(m.LParam, 0x10000003, null, ref n, head);
        if (n > 0 && n < 512) {
          var d = new byte[n];
          if (Win.GetRawInputData(m.LParam, 0x10000003, d, ref n, head) > 0 && BitConverter.ToInt32(d, 0) == 0 && shown) {
            int f = BitConverter.ToUInt16(d, head + 4); bool swap = Win.GetSystemMetrics(23) != 0; POINT q; if (Win.GetCursorPos(out q)) pet.Move(q.X, q.Y);
            if ((f & 1) != 0) pet.Press(swap ? "right" : "left"); if ((f & 4) != 0) pet.Press(swap ? "left" : "right"); if ((f & 16) != 0) pet.Press("both");
            if ((f & 0x400) != 0) { int w = Math.Sign(BitConverter.ToInt16(d, head + 6)); if (w != 0) pet.Wheel(-w); }
          }
        }
      } else if (m.Msg == 0x31D && pet != null && shown && now - copyAt > .5) { copyAt = now; pet.Play(now - cutAt < .7 ? "cut" : "copy"); }
      base.WndProc(ref m);
    }
  }
}
