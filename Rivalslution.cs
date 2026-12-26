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
    Boton principal;
    Size elegida;
    bool activo, estirado;
    string estado = "Elige una resolución y activa.";

    static DEVMODE NuevoModo()
    {
        DEVMODE m = new DEVMODE();
        m.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
        return m;
    }

    App()
    {
        Montar("Rivalslution", 420, 500);
        Rectangle nat = Screen.PrimaryScreen.Bounds;
        List<Size> hay = new List<Size>();
        DEVMODE m = NuevoModo();
        for (int i = 0; EnumDisplaySettings(null, i, ref m); i++)
            hay.Add(new Size(m.dmPelsWidth, m.dmPelsHeight));

        int[,] pref = { {1440,1080}, {1280,960}, {960,720}, {1280,1024}, {1024,768}, {800,600}, {1680,1050}, {1280,720} };
        int n = 0;
        for (int i = 0; i < pref.GetLength(0) && n < 6; i++)
        {
            Size r = new Size(pref[i,0], pref[i,1]);
            if (!hay.Contains(r)) continue;
            Boton b = Nuevo(30 + (n % 2) * 185, 130 + (n / 2) * 66, 175, 54, r.Width + " × " + r.Height);
            int extra = (int)Math.Round(((double)nat.Width / nat.Height * r.Height / r.Width - 1) * 100);
            b.Sub = extra > 1 ? "+" + extra + "% de ancho" : "no ensancha";
            b.Click = delegate
            {
                if (activo) { estado = "Desactiva antes de cambiar."; return; }
                foreach (Boton o in botones) o.Elegido = false;
                b.Elegido = true;
                elegida = r;
            };
            if (n == 0) { b.Elegido = true; elegida = r; }
            n++;
        }

        principal = Nuevo(60, 350, 300, 54, "ACTIVAR");
        principal.Principal = true;
        principal.Click = delegate
        {
            if (elegida.IsEmpty) { estado = "No hay resoluciones disponibles."; return; }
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

    protected override void Dibujar(Graphics g, float w, float h)
    {
        Texto(g, "Rivalslution", 30, true, new RectangleF(0, 48, w, 42), 255);
        Texto(g, "Resolución estirada para Rivals", 13, false, new RectangleF(0, 90, w, 22), 180);
        Vidrio(g, new RectangleF(30, 420, w - 60, 46), 18, 18);
        float pulso = activo ? (float)(Math.Sin(t * 4) + 1) / 2 : 0;
        using (SolidBrush b = new SolidBrush(activo ? Color.FromArgb(90, 255, 160) : Color.Gray))
            g.FillEllipse(b, 42 - pulso * 2, 438 - pulso * 2, 10 + pulso * 4, 10 + pulso * 4);
        Texto(g, estado, 12, false, new RectangleF(58, 420, w - 92, 46), 230);
        Texto(g, "Emergencia: Ctrl + Alt + R", 11, false, new RectangleF(0, 472, w, 20), 130);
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
