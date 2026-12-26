using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class App : Cristal
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency,
            dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2,
            dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string d, int i, ref DEVMODE m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string d, ref DEVMODE m, IntPtr h, int f, IntPtr p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW")] static extern int Restaurar(string d, IntPtr m, IntPtr h, int f, IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);

    const int CDS_TEST = 2, CDS_FULLSCREEN = 4;

    Timer reloj = new Timer();
    Boton principal, cAncho, cAlto, foco;
    List<Size> puestas = new List<Size>();
    Size elegida;
    bool activo, estirado, pendiente;    // pendiente: custom escrita sin pulsar USAR
    string estado = "Elige una resolución y activa.";

    static DEVMODE NuevoModo()
    {
        DEVMODE m = new DEVMODE();
        m.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
        return m;
    }

    App()
    {
        Montar("Rivalslution", 420, 540);
        Actualizador.Buscar("matex4082-cpu/Rivalslution", "Rivalslution_Portable.exe", "1.4", delegate(string s) { noticia = s; });
        vista = new RectangleF(28, 122, 364, 198);
        List<Size> hay = new List<Size>();
        DEVMODE m = NuevoModo();
        for (int i = 0; EnumDisplaySettings(null, i, ref m); i++)
        {
            Size r = new Size(m.dmPelsWidth, m.dmPelsHeight);
            if (r.Width >= 800 && r.Height >= 600 && !hay.Contains(r)) hay.Add(r);
        }
        Size guardada = Size.Empty;
        using (var reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Rivalslution"))
            if (reg != null) guardada = new Size((int)reg.GetValue("Ancho", 0), (int)reg.GetValue("Alto", 0));
        if (guardada.Width > 0 && guardada.Height > 0 && !hay.Contains(guardada)) hay.Add(guardada);
        Size propia = Size.Empty;           // la última custom, aunque luego elijas otra
        using (var reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Rivalslution"))
            if (reg != null) propia = new Size((int)reg.GetValue("CustomAncho", 0), (int)reg.GetValue("CustomAlto", 0));
        if (propia.Width > 0 && propia.Height > 0 && !hay.Contains(propia)) hay.Add(propia);
        // primero las que más ensanchan
        hay.Sort(delegate(Size x, Size y)
        {
            int c = ((double)x.Width / x.Height).CompareTo((double)y.Width / y.Height);
            return c != 0 ? c : y.Width.CompareTo(x.Width);
        });
        foreach (Size r in hay) Anadir(r);
        foreach (Size p in new Size[] { new Size(1440, 1080), new Size(1280, 960), new Size(960, 720) })
            if (guardada.Width > 0 && guardada.Height > 0) { Elegir(guardada); break; }
            else
            if (hay.Contains(p)) { Elegir(p); break; }
        if (elegida.IsEmpty && hay.Count > 0) Elegir(hay[0]);

        cAncho = Nuevo(30, 334, 120, 42, "Ancho");
        cAlto = Nuevo(176, 334, 120, 42, "Alto");
        if (propia.Width > 0) { cAncho.Texto = propia.Width.ToString(); cAlto.Texto = propia.Height.ToString(); }
        cAncho.Click = delegate { Enfocar(cAncho); };
        cAlto.Click = delegate { Enfocar(cAlto); };
        Nuevo(310, 334, 80, 42, "USAR").Click = Personalizada;

        principal = Nuevo(60, 390, 300, 54, "ACTIVAR");
        principal.Principal = true;
        principal.Click = delegate
        {
            if (elegida.IsEmpty) { estado = "No hay resoluciones disponibles."; return; }
            if (!activo && pendiente)
            {
                Personalizada();
                if (pendiente) return;       // no se pudo usar: el aviso ya lo explica
            }
            activo = !activo;
            principal.Texto = activo ? "DESACTIVAR" : "ACTIVAR";
            if (activo) estado = "Esperando a Roblox. Pulsa F11 en el juego.";
            else { Normal(); estado = "Desactivado."; }
        };

        reloj.Interval = 700;
        reloj.Tick += Vigilar;
        reloj.Start();
        FormClosed += delegate { Normal(); };
    }

    void Anadir(Size r)
    {
        int n = puestas.Count;
        puestas.Add(r);
        Boton b = Nuevo(30 + (n % 2) * 182, 125 + (n / 2) * 66, 176, 54, r.Width + " × " + r.Height);
        b.Lista = true;
        Rectangle nat = Screen.PrimaryScreen.Bounds;
        int extra = (int)Math.Round(((double)nat.Width / nat.Height * r.Height / r.Width - 1) * 100);
        b.Sub = extra > 1 ? "+" + extra + "% de ancho" : "no ensancha";
        b.Click = delegate { pendiente = false; Elegir(r); };
        maximo = Math.Max(0, (puestas.Count + 1) / 2 * 66 - 6 - vista.Height);
    }

    void Elegir(Size r)
    {
        if (activo) { estado = "Desactiva antes de cambiar."; return; }
        elegida = r;
        using (var reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Rivalslution"))
        {
            reg.SetValue("Ancho", r.Width);
            reg.SetValue("Alto", r.Height);
        }
        int i = puestas.IndexOf(r);
        foreach (Boton o in botones) if (o.Lista) o.Elegido = o.Texto == r.Width + " × " + r.Height;
        destino = Math.Max(0, Math.Min(maximo, i / 2 * 66 - 66));
        estado = "Elegida: " + r.Width + " × " + r.Height;
    }

    void Enfocar(Boton b)
    {
        foco = b;
        cAncho.Elegido = b == cAncho;
        cAlto.Elegido = b == cAlto;
        int n;
        if (!int.TryParse(b.Texto, out n)) b.Texto = "";
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (e.KeyChar == (char)13) { Personalizada(); return; }
        if (foco == null) return;
        int n;
        if (!int.TryParse(foco.Texto, out n)) foco.Texto = "";
        pendiente = true;
        if (char.IsDigit(e.KeyChar) && foco.Texto.Length < 4) foco.Texto += e.KeyChar;
        else if (e.KeyChar == (char)8 && foco.Texto.Length > 0) foco.Texto = foco.Texto.Substring(0, foco.Texto.Length - 1);
    }

    void Personalizada()
    {
        if (activo) { estado = "Desactiva antes de cambiar."; return; }
        int an, al;
        if (!int.TryParse(cAncho.Texto, out an) || !int.TryParse(cAlto.Texto, out al) || an < 640 || al < 480)
        {
            estado = "Escribe ancho y alto (mínimo 640 × 480).";
            return;
        }
        DEVMODE m = NuevoModo();
        m.dmPelsWidth = an;
        m.dmPelsHeight = al;
        m.dmFields = 0x80000 | 0x100000;
        if (ChangeDisplaySettingsEx(null, ref m, IntPtr.Zero, CDS_TEST, IntPtr.Zero) != 0)
        {
            estado = "Windows no la admite. Créala antes en el panel de Intel.";
            return;
        }
        Size r = new Size(an, al);
        if (!puestas.Contains(r)) Anadir(r);
        Elegir(r);
        pendiente = false;
        using (var reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Rivalslution"))
        {
            reg.SetValue("CustomAncho", an);
            reg.SetValue("CustomAlto", al);
        }
    }

    protected override void Dibujar(Graphics g, float w, float h)
    {
        Texto(g, "Rivalslution", 30, true, new RectangleF(0, 48, w, 42), 255);
        Texto(g, "Resolución estirada para Rivals", 13, false, new RectangleF(0, 90, w, 22), 180);
        Vidrio(g, new RectangleF(30, 458, w - 60, 46), 18, 18);
        float pulso = activo ? (float)(Math.Sin(t * 4) + 1) / 2 : 0;
        using (SolidBrush b = new SolidBrush(activo ? Color.FromArgb(90, 255, 160) : Color.Gray))
            g.FillEllipse(b, 42 - pulso * 2, 476 - pulso * 2, 10 + pulso * 4, 10 + pulso * 4);
        Texto(g, estado, 12, false, new RectangleF(58, 458, w - 92, 46), 230);
        Texto(g, "×", 16, true, new RectangleF(150, 334, 26, 42), 200);
        Texto(g, "Emergencia: Ctrl + Alt + R", 11, false, new RectangleF(0, 510, w, 20), 130);
    }

    bool RobloxDelante()
    {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        try
        {
            using (Process p = Process.GetProcessById((int)pid))
                return p.ProcessName.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    void Vigilar(object s, EventArgs e)
    {
        if (!activo) return;
        bool delante = RobloxDelante();
        if (delante && !estirado) Estirar();
        else if (!delante && estirado) { Normal(); estado = "Esperando a Roblox."; }
    }

    void Estirar()
    {
        DEVMODE m = NuevoModo();
        m.dmPelsWidth = elegida.Width;
        m.dmPelsHeight = elegida.Height;
        m.dmDisplayFixedOutput = 1;                 // 1 = estirar, sin barras
        m.dmFields = 0x80000 | 0x100000 | 0x20000000;

        bool forzado = ChangeDisplaySettingsEx(null, ref m, IntPtr.Zero, CDS_TEST, IntPtr.Zero) == 0;
        if (!forzado) m.dmFields = 0x80000 | 0x100000;

        if (ChangeDisplaySettingsEx(null, ref m, IntPtr.Zero, CDS_FULLSCREEN, IntPtr.Zero) == 0)
        {
            estirado = true;
            estado = forzado ? "Estirado activo." : "Activo. Si ves barras negras, pon el escalado de Intel en pantalla completa.";
        }
        else
        {
            activo = false;
            principal.Texto = "ACTIVAR";
            estado = "Windows rechazó esa resolución. Elige otra.";
        }
    }

    void Normal()
    {
        if (!estirado) return;
        Restaurar(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
        estirado = false;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterHotKey(Handle, 1, 1 | 2, (uint)Keys.R);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312)   // atajo de emergencia
        {
            if (activo) principal.Click();

            Restaurar(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            estirado = false;
        }
        base.WndProc(ref m);
    }

    [STAThread]
    static void Main()
    {
        Preparar();
        Application.Run(new App());
    }
}
