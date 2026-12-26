using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class App : Form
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
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    const int CDS_TEST = 2, CDS_FULLSCREEN = 4;

    ComboBox lista = new ComboBox();
    Button boton = new Button();
    Label estado = new Label();
    Timer reloj = new Timer();
    bool activo, estirado;

    static DEVMODE Nuevo()
    {
        DEVMODE m = new DEVMODE();
        m.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
        return m;
    }

    App()
    {
        Text = "Rivalslution";
        ClientSize = new Size(360, 210);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;

        Controls.Add(new Label { Text = "Resolución:", Left = 20, Top = 22, Width = 95 });
        lista.SetBounds(120, 19, 220, 28);
        lista.DropDownStyle = ComboBoxStyle.DropDownList;

        // Resoluciones que admite el monitor
        Rectangle nat = Screen.PrimaryScreen.Bounds;
        double aspecto = (double)nat.Width / nat.Height;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        List<string> vistas = new List<string>();
        DEVMODE m = Nuevo();
        for (int i = 0; EnumDisplaySettings(null, i, ref m); i++)
        {
            string r = m.dmPelsWidth + " x " + m.dmPelsHeight;
            int extra = (int)Math.Round((aspecto * m.dmPelsHeight / m.dmPelsWidth - 1) * 100);
            r += extra > 1 ? "   (+" + extra + "% ancho)" : "   (no ensancha)";
            if (m.dmPelsWidth >= 800 && m.dmPelsHeight >= 600 && !vistas.Contains(r)) vistas.Add(r);
        }
        foreach (string r in vistas) lista.Items.Add(r);
        foreach (string p in new string[] { "1440 x 1080 ", "1280 x 960 ", "960 x 720 ", "1024 x 768 " })
        {
            string hallada = vistas.Find(delegate(string v) { return v.StartsWith(p); });
            if (hallada != null) { lista.SelectedItem = hallada; break; }
        }
        if (lista.SelectedIndex < 0 && lista.Items.Count > 0) lista.SelectedIndex = 0;

        boton.SetBounds(20, 65, 320, 45);
        boton.Text = "ACTIVAR";
        boton.FlatStyle = FlatStyle.Flat;
        boton.BackColor = Color.FromArgb(0, 120, 215);
        boton.Click += delegate
        {
            activo = !activo;
            boton.Text = activo ? "DESACTIVAR" : "ACTIVAR";
            lista.Enabled = !activo;
            if (activo) estado.Text = "Esperando a Roblox. Ábrelo y pulsa F11.";
            else { Normal(); estado.Text = "Desactivado."; }
        };

        estado.SetBounds(20, 125, 320, 45);
        estado.Text = "Desactivado.";
        Controls.Add(new Label { Text = "Emergencia: Ctrl + Alt + R", Left = 20, Top = 178, Width = 320, ForeColor = Color.Gray });
        Controls.Add(lista);
        Controls.Add(boton);
        Controls.Add(estado);

        reloj.Interval = 700;
        reloj.Tick += Vigilar;
        reloj.Start();
        FormClosed += delegate { Normal(); };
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
        else if (!delante && estirado) { Normal(); estado.Text = "Esperando a Roblox."; }
    }

    void Estirar()
    {
        string[] p = ((string)lista.SelectedItem).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        DEVMODE m = Nuevo();
        m.dmPelsWidth = int.Parse(p[0]);
        m.dmPelsHeight = int.Parse(p[2]);
        m.dmDisplayFixedOutput = 1;                 // 1 = estirar, sin barras
        m.dmFields = 0x80000 | 0x100000 | 0x20000000;

        bool forzado = ChangeDisplaySettingsEx(null, ref m, IntPtr.Zero, CDS_TEST, IntPtr.Zero) == 0;
        if (!forzado) m.dmFields = 0x80000 | 0x100000;

        if (ChangeDisplaySettingsEx(null, ref m, IntPtr.Zero, CDS_FULLSCREEN, IntPtr.Zero) == 0)
        {
            estirado = true;
            estado.Text = forzado ? "Estirado activo." : "Activo. Si ves barras negras, pon el escalado de Intel en pantalla completa.";
        }
        else
        {
            activo = false;
            boton.Text = "ACTIVAR";
            lista.Enabled = true;
            estado.Text = "Windows rechazó esa resolución. Elige otra.";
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
            if (activo) boton.PerformClick();

            Restaurar(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            estirado = false;
        }
        base.WndProc(ref m);
    }

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.Run(new App());
    }
}
