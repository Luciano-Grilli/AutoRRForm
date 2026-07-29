using System.Runtime.InteropServices;
using System.Text;

public class AppExecution
{
    public delegate void LogMessageHandler(string message, System.Drawing.Color color);
    public event LogMessageHandler OnLogMessage;

    #region WinAPI Structures and Constants
    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion U; }
    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    const uint WM_KEYDOWN = 0x0100;
    const uint WM_KEYUP = 0x0101;
    const uint WM_CHAR = 0x0102;
    const int VK_RETURN_POST = 0x0D;
    const ushort VK_LCONTROL = 0xA2;
    const ushort VK_F = 0x46;

    private const byte VK_CONTROL_BYTE = 0x11;
    private const byte VK_F_BYTE = 0x46;
    private const uint KEYEVENTF_KEYUP_UINT = 0x0002;


    [DllImport("user32.dll", SetLastError = true)]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool BlockInput(bool fBlockIt);

    const int SW_RESTORE = 9;
    const int SW_MINIMIZE = 6;
    #endregion

    private Random _random = new Random();
    private CharacterData _character;
    private bool _stopRequested = false;
    private SemaphoreSlim _windowLock;

    public AppExecution(CharacterData character, SemaphoreSlim windowLock)
    {
        _character = character;
        _windowLock = windowLock;
    }

    // Funciones de utilidad y WinAPI
    #region Utility Functions
    private void Log(string message, System.Drawing.Color color)
    {
        OnLogMessage?.Invoke($"[{_character.Name}] {message}", color);
    }

    private int GetRandomDelay(int minMs, int maxMs)
    {
        return _random.Next(minMs, maxMs);
    }

    private void EnviarEnterPostMessage(IntPtr hWnd)
    {
        PostMessage(hWnd, WM_KEYDOWN, (IntPtr)VK_RETURN_POST, IntPtr.Zero);
        PostMessage(hWnd, WM_KEYUP, (IntPtr)VK_RETURN_POST, IntPtr.Zero);
    }

    private void EnviarTextoPostMessage(IntPtr hWnd, string texto)
    {
        foreach (char c in texto)
        {
            PostMessage(hWnd, WM_CHAR, (IntPtr)c, IntPtr.Zero);
            Thread.Sleep(GetRandomDelay(10, 30));
        }
    }

    private void EnviarCtrlFkeybdEvent()
    {
        // 1. CTRL DOWN
        keybd_event(VK_CONTROL_BYTE, 0, 0, UIntPtr.Zero);
        Thread.Sleep(GetRandomDelay(50, 150));
        // 2. F DOWN
        keybd_event(VK_F_BYTE, 0, 0, UIntPtr.Zero);
        Thread.Sleep(GetRandomDelay(50, 150));
        // 3. F UPpara 
        keybd_event(VK_F_BYTE, 0, KEYEVENTF_KEYUP_UINT, UIntPtr.Zero);
        Thread.Sleep(GetRandomDelay(50, 150));
        // 4. CTRL UP
        keybd_event(VK_CONTROL_BYTE, 0, KEYEVENTF_KEYUP_UINT, UIntPtr.Zero);
    }

    private (IntPtr hWnd, string titulo) BuscarVentanaYTitulo(string contiene)
    {
        IntPtr ventanaEncontrada = IntPtr.Zero;
        string titulo = "";
        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                StringBuilder sb = new StringBuilder(256);
                GetWindowText(hWnd, sb, sb.Capacity);
                string t = sb.ToString();
                if (!string.IsNullOrWhiteSpace(t) && t.Contains(contiene, StringComparison.OrdinalIgnoreCase))
                {
                    ventanaEncontrada = hWnd;
                    titulo = t;
                    return false;
                }
            }
            return true;
        }, IntPtr.Zero);
        return (ventanaEncontrada, titulo);
    }

    private int ExtraerMasterLevel(string titulo)
    {
        const string inicio = "Master Level: [";
        const string fin = "]";

        int indiceInicio = titulo.IndexOf(inicio, StringComparison.OrdinalIgnoreCase);

        if (indiceInicio == -1) return -1;

        indiceInicio += inicio.Length;

        int indiceFin = titulo.IndexOf(fin, indiceInicio);

        if (indiceFin == -1) return -1;

        string nivelTexto = titulo.Substring(indiceInicio, indiceFin - indiceInicio).Trim();

        if (int.TryParse(nivelTexto, out int nivel))
        {
            return nivel;
        }

        return -1;
    }

    private int ExtraerLevel(string titulo)
    {
        const string inicio = "Level: [";
        const string fin = "]";

        int indiceInicio = titulo.IndexOf(inicio, StringComparison.OrdinalIgnoreCase);

        if (indiceInicio == -1) return -1;

        indiceInicio += inicio.Length;

        int indiceFin = titulo.IndexOf(fin, indiceInicio);

        if (indiceFin == -1) return -1;

        string nivelTexto = titulo.Substring(indiceInicio, indiceFin - indiceInicio).Trim();

        if (int.TryParse(nivelTexto, out int nivel))
        {
            return nivel;
        }

        return -1;
    }
    #endregion

    // Lógica de bucle principal, adaptada
    public void ExecuteCycle()
    {
        Log($"Iniciando ciclo para '{_character.Name}'.", System.Drawing.Color.Blue);

        int minDelayIncorrectoMs = (int)TimeSpan.FromSeconds(50).TotalMilliseconds;
        int maxDelayIncorrectoMs = (int)TimeSpan.FromMinutes(1.5).TotalMilliseconds;

        int minReintentarMs = (int)TimeSpan.FromSeconds(2).TotalMilliseconds;
        int maxReintentarMs = (int)TimeSpan.FromSeconds(3).TotalMilliseconds;

        while (!_stopRequested)
        {
            var resultado = BuscarVentanaYTitulo(_character.WindowPart);
            string titulo = resultado.titulo;

            if (resultado.hWnd != IntPtr.Zero)
            {
                if (titulo.Contains(_character.ConditionTitlePart, StringComparison.OrdinalIgnoreCase))
                {
                    Log($"Ventana OK (Nivel 400). Intentando adquirir el bloqueo...", System.Drawing.Color.DarkOrange);

                    _windowLock.Wait();

                    try
                    {
                        if (_stopRequested) return;

                        if (BlockInput(true))
                        {
                            Log("🚫 Entrada de Mouse/Teclado Bloqueada.", System.Drawing.Color.DarkRed);
                        }
                        else
                        {
                            Log("⚠️ BlockInput devolvió 0. Entrada ya bloqueada o falló.", System.Drawing.Color.Yellow);
                        }

                        // --- Ejecutar Secuencia de Reset y Validación (3 intentos) ---
                        bool resetExitoso = EjecutarResetConSincronizacion(resultado.hWnd, titulo);

                        int pausaMs;

                        if (resetExitoso)
                        {
                            pausaMs = CalcularPausaLarga(titulo);
                            Log($"Comando EXITOSO. Esperando {TimeSpan.FromMilliseconds(pausaMs).TotalMinutes:F2} minutos en Modo Rendimiento.", System.Drawing.Color.Blue);
                        }
                        else
                        {
                            pausaMs = _random.Next(minReintentarMs, maxReintentarMs);
                            double esperaSegundos = TimeSpan.FromMilliseconds(pausaMs).TotalSeconds;
                            Log($"Comando FALLIDO. Esperando {esperaSegundos:F1} segundos y reintentando el ciclo completo...", System.Drawing.Color.DarkRed);
                        }

                        Thread.Sleep(pausaMs);
                    }
                    finally
                    {
                        BlockInput(false);
                        Log("✅ Entrada de Mouse/Teclado Desbloqueada.", System.Drawing.Color.DarkGreen);

                        _windowLock.Release();
                        Log($"BLOQUEO LIBERADO. Esperando siguiente ciclo.", System.Drawing.Color.DarkOrange);
                    }
                }
                else
                {
                    var cicloDelay = CalcularPausaLarga(titulo);

                    Log($"🔴 Estado Actual: Nivel ya no es 400 Esperando {TimeSpan.FromMilliseconds(cicloDelay).TotalMinutes:F2} minutos en Modo Rendimiento. Esperando para el siguiente ciclo.", System.Drawing.Color.Gray);
                    Thread.Sleep(cicloDelay);
                }
            }
            else
            {
                int cicloDelay = _random.Next(minDelayIncorrectoMs, maxDelayIncorrectoMs);
                Log($"❌ Ventana '{_character.WindowPart}' no encontrada. Reintentando en {TimeSpan.FromMilliseconds(cicloDelay).TotalSeconds:F0} segundos.", System.Drawing.Color.DarkRed);
                Thread.Sleep(cicloDelay);
            }
        }
        Log($"Ciclo para '{_character.Name}' detenido.", System.Drawing.Color.DarkRed);
        BlockInput(false);
    }

    private bool EjecutarResetConSincronizacion(IntPtr hWnd, string tituloInicial)
    {
        ShowWindow(hWnd, SW_RESTORE);
        Thread.Sleep(500);
        SetForegroundWindow(hWnd);
        Thread.Sleep(1000);
        var resetExitoso = false;

        for (int intento = 1; intento <= 4; intento++)
        {
            Log($"--- INICIO INTENTO {intento} ---", System.Drawing.Color.Black);

            switch (intento)
            {
                case 1:
                    // ❗ BLOQUE A: Sincronización (CTRL+F) | (enter) | "/reset" | (enter) | (CTRL+F)
                    Log("⌨️ Bloque A: Enviando CTRL + F para asegurar MODO NORMAL (OFF).", System.Drawing.Color.OrangeRed);
                    EnviarCtrlFkeybdEvent();

                    Thread.Sleep(GetRandomDelay(1000, 1200));
                    EnviarEnterPostMessage(hWnd);
                    Thread.Sleep(GetRandomDelay(1200, 1500));

                    EnviarTextoPostMessage(hWnd, "/reset");
                    Thread.Sleep(GetRandomDelay(1200, 1500));

                    EnviarEnterPostMessage(hWnd);

                    Thread.Sleep(1500);
                    EnviarCtrlFkeybdEvent();
                    resetExitoso = validarIntento(intento);
                    break;

                case 2:
                    Log("⌨️ Bloque B: Ventana en MODO NORMAL.", System.Drawing.Color.OrangeRed);

                    Thread.Sleep(GetRandomDelay(1000, 1200));
                    EnviarEnterPostMessage(hWnd);
                    Thread.Sleep(GetRandomDelay(1200, 1500));

                    EnviarTextoPostMessage(hWnd, "/reset");
                    Thread.Sleep(GetRandomDelay(1200, 1500));

                    EnviarEnterPostMessage(hWnd);

                    Thread.Sleep(1500);
                    EnviarCtrlFkeybdEvent();
                    resetExitoso = validarIntento(intento);
                    break;
                case 3:
                    Log("⚠️ Bloque C: No envia ENTER adicional para chat abierto.", System.Drawing.Color.Red);

                    EnviarTextoPostMessage(hWnd, "/reset");
                    Thread.Sleep(GetRandomDelay(1200, 1500));

                    EnviarEnterPostMessage(hWnd);

                    Thread.Sleep(1500);
                    EnviarCtrlFkeybdEvent();
                    resetExitoso = validarIntento(intento);
                    break;
                case 4:
                    Log("⌨️ ACTIVAR MODO RENDIMIENTO (ON).", System.Drawing.Color.BlueViolet);
                    EnviarCtrlFkeybdEvent();
                    resetExitoso = validarIntento(intento);
                    break;
                default:
                    break;
            }

            if (resetExitoso)
                break;

        }

        Thread.Sleep(1000);

        ShowWindow(hWnd, SW_MINIMIZE);
        BlockInput(false);

        return resetExitoso;
    }

    private bool validarIntento(int intento)
    {
        var resultadoPost = BuscarVentanaYTitulo(_character.WindowPart);

        var resetExitoso = !resultadoPost.titulo.Contains(_character.ConditionTitlePart, StringComparison.OrdinalIgnoreCase);

        if (resetExitoso)
        {
            Log($"✅ Validación Exitosa en Intento {intento}: Nivel reseteado.", System.Drawing.Color.DarkGreen);
        }
        else
        {
            Log($"❌ Validación Fallida en Intento {intento}. El nivel sigue en 400.", System.Drawing.Color.DarkRed);
        }

        return resetExitoso;
    }

    private int CalcularPausaLarga(string titulo)
    {
        int masterLevel = ExtraerMasterLevel(titulo);
        int level = ExtraerLevel(titulo);
        double esperaEnMinutos = 0;
        System.Drawing.Color waitColor;

        if (masterLevel != -1)
        {
            if (masterLevel < 350)
            {
                esperaEnMinutos = 3;
                waitColor = System.Drawing.Color.Orange;
            }
            else
            {
                esperaEnMinutos = 0.5;
                waitColor = System.Drawing.Color.Green;
            }
            Log($"[LV={level}][ML={masterLevel}]. Espera base: {esperaEnMinutos} minuto(s).", waitColor);
        }
        else
        {
            esperaEnMinutos = 5;
            waitColor = System.Drawing.Color.Red;
            Log($"⚠️ No se pudo extraer el Master Level. Usando espera por defecto de {esperaEnMinutos} minutos.", waitColor);
        }

        double factorMin = 0.5;
        double factorMax = 0.8;
        int minMs = (int)TimeSpan.FromMinutes(esperaEnMinutos * factorMin).TotalMilliseconds;
        int maxMs = (int)TimeSpan.FromMinutes(esperaEnMinutos * factorMax).TotalMilliseconds;
        return _random.Next(minMs, maxMs);
    }

    public void RequestStop()
    {
        _stopRequested = true;
    }
}