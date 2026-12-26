using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Boton
{
    public RectangleF R;
    public string Texto, Sub;
    public bool Elegido, Principal;
    public float Brillo;          // animación al pasar el ratón
    public Action Click;
}

// Ventana "liquid glass" que comparten el programa y el instalador
class Cristal : Form
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, int w, int l);

    protected List<Boton> botones = new List<Boton>();
    protected float k = 1, t;
    Timer anim = new Timer();
    Point raton;

    public static void Preparar()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
    }

    protected void Montar(string titulo, int ancho, int alto)
    {
        Text = titulo;
        using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size((int)(ancho * k), (int)(alto * k));
        using (GraphicsPath p = Redondo(new RectangleF(0, 0, Width, Height), 28 * k)) Region = new Region(p);
        DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        Nuevo(ancho - 76, 14, 28, 28, "–").Click = delegate { WindowState = FormWindowState.Minimized; };
        Nuevo(ancho - 42, 14, 28, 28, "×").Click = delegate { Close(); };

        Opacity = 0;
        anim.Interval = 33;
        anim.Tick += delegate
        {
            if (WindowState == FormWindowState.Minimized) return;
            t += 0.033f;
            if (Opacity < 1) Opacity += 0.08;
            foreach (Boton b in botones)
                b.Brillo += ((b.R.Contains(raton) ? 1f : 0f) - b.Brillo) * 0.25f;
            Invalidate();
        };
        anim.Start();
    }

    protected Boton Nuevo(float x, float y, float w, float h, string texto)
    {
        Boton b = new Boton();
        b.R = new RectangleF(x, y, w, h);
        b.Texto = texto;
        botones.Add(b);
        return b;
    }

    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.Style |= 0x20000; return c; }
    }

    protected static GraphicsPath Redondo(RectangleF r, float radio)
    {
        float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected void Vidrio(Graphics g, RectangleF r, float radio, int alfa)
    {
        using (GraphicsPath p = Redondo(r, radio))
        using (LinearGradientBrush f = new LinearGradientBrush(r, Color.FromArgb(alfa + 25, 255, 255, 255), Color.FromArgb(alfa / 2, 255, 255, 255), 70f))
        using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(170, 255, 255, 255), Color.FromArgb(25, 255, 255, 255), 55f))
        using (Pen borde = new Pen(b, 1.3f))
        {
            g.FillPath(f, p);
            g.DrawPath(borde, p);
        }
    }

    protected void Texto(Graphics g, string s, float px, bool negrita, RectangleF r, int alfa)
    {
        using (Font f = new Font("Segoe UI", px, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
        using (SolidBrush b = new SolidBrush(Color.FromArgb(alfa, 255, 255, 255)))
        using (StringFormat sf = new StringFormat())
        {
            sf.Alignment = sf.LineAlignment = StringAlignment.Center;
            g.DrawString(s, f, b, r, sf);
        }
    }

    void Burbuja(Graphics g, float x, float y, float radio, Color c)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(x - radio, y - radio, radio * 2, radio * 2);
            using (PathGradientBrush b = new PathGradientBrush(p))
            {
                b.CenterColor = c;
                b.SurroundColors = new Color[] { Color.FromArgb(0, c) };
                g.FillPath(b, p);
            }
        }
    }

    protected virtual void Dibujar(Graphics g, float w, float h) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(k, k);
        float w = ClientSize.Width / k, h = ClientSize.Height / k;
        g.Clear(Color.FromArgb(14, 12, 34));
        Burbuja(g, w * .2f + (float)Math.Sin(t * .7) * 60, h * .22f + (float)Math.Cos(t * .9) * 40, 220, Color.FromArgb(230, 124, 40, 255));
        Burbuja(g, w * .85f + (float)Math.Cos(t * .5) * 50, h * .55f + (float)Math.Sin(t * .8) * 70, 230, Color.FromArgb(220, 20, 170, 235));
        Burbuja(g, w * .3f + (float)Math.Sin(t * .6 + 2) * 90, h * .9f, 200, Color.FromArgb(190, 255, 70, 160));
        Vidrio(g, new RectangleF(1, 1, w - 3, h - 3), 27, 8);
        Dibujar(g, w, h);
        foreach (Boton b in botones)
        {
            RectangleF r = b.R;
            r.Inflate(b.Brillo * 2, b.Brillo * 2);
            Vidrio(g, r, b.Principal ? r.Height / 2 : 14, (b.Elegido ? 110 : b.Principal ? 70 : 25) + (int)(b.Brillo * 40));
            if (b.Sub == null) Texto(g, b.Texto, b.Principal ? 17 : 15, true, r, 255);
            else
            {
                Texto(g, b.Texto, 14, true, new RectangleF(r.X, r.Y + 6, r.Width, 22), 255);
                Texto(g, b.Sub, 11, false, new RectangleF(r.X, r.Y + 28, r.Width, 18), 190);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        raton = new Point((int)(e.X / k), (int)(e.Y / k));
        Cursor = botones.Exists(delegate(Boton b) { return b.R.Contains(raton); }) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseLeave(EventArgs e) { raton = new Point(-99, -99); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        PointF m = new PointF(e.X / k, e.Y / k);
        Boton b = botones.Find(delegate(Boton x) { return x.R.Contains(m); });
        if (b != null) { if (b.Click != null) b.Click(); }
        else { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }   // arrastrar
    }
}
