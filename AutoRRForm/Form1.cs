namespace AutoRRForm;

using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Text.Json;
using System.Threading.Tasks;

public partial class Form1 : Form
{
    // SEMÁFORO: Controla que solo 1 hilo acceda a la sección crítica (interacción con la ventana).
    private SemaphoreSlim _windowLock = new SemaphoreSlim(1, 1);

    // Diccionario para rastrear los hilos de los personajes activos:
    // La clave es el nombre del personaje (string).
    // El valor es una tupla o par que contiene: (el objeto Thread, la instancia de AppExecution)
    private Dictionary<string, (Thread thread, AppExecution executor)> _activeThreads =
        new Dictionary<string, (Thread thread, AppExecution executor)>();

    // Lista de todos los personajes cargados
    private List<CharacterData> _allCharacters;
    private Dictionary<CharacterData, Label> _statusLabels = new Dictionary<CharacterData, Label>();
    private System.Windows.Forms.Timer _statusTimer;

    public Form1()
    {
        InitializeComponent();
        this.Text = "Automatizador de Personajes";

        InitializeControls();

        LoadCharacters();
    }

    private void InitializeControls()
    {
        // Panel simple para botones y etiquetas (usaremos posiciones absolutas)
        Panel characterPanel = new Panel
        {
            Name = "characterPanel", // Cambiamos el nombre
            Dock = DockStyle.Top,
            Height = 100, // Altura suficiente para botón + etiqueta
            AutoScroll = true,
        };
        this.Controls.Add(characterPanel);

        // RichTextBox para el Log (debajo del Panel)
        RichTextBox logBox = new RichTextBox
        {
            Name = "logBox",
            Dock = DockStyle.Fill,
            ReadOnly = true
        };
        this.Controls.Add(logBox);

        // Asegurar que el logBox esté debajo del characterPanel
        logBox.BringToFront();
        characterPanel.SendToBack();
    }

    // --- CARGA Y CONFIGURACIÓN DEL JSON ---
    private void LoadCharacters()
    {
        string jsonPath = "Characters.json"; // Busca en la carpeta del .exe

        if (!File.Exists(jsonPath))
        {
            LogMessage($"Error: Archivo '{jsonPath}' no encontrado. Asegúrate de que esté junto al .exe.", Color.Red);
            _allCharacters = new List<CharacterData>();
            return;
        }

        try
        {
            string jsonString = File.ReadAllText(jsonPath);
            // Usamos System.Text.Json para .NET Core/.NET 5+, pero funciona bien en .NET Framework también con el paquete
            _allCharacters = JsonSerializer.Deserialize<List<CharacterData>>(jsonString);
            CreateCharacterButtons();
            LogMessage($"✅ {_allCharacters.Count} personajes cargados desde JSON.", Color.DarkGreen);
        }
        catch (Exception ex)
        {
            LogMessage($"Error al leer o parsear JSON: {ex.Message}", Color.Red);
            _allCharacters = new List<CharacterData>();
        }
    }

    // --- CREACIÓN DINÁMICA DE BOTONES ---
    private void CreateCharacterButtons()
    {
        Panel characterPanel = (Panel)this.Controls.Find("characterPanel", true).FirstOrDefault();
        if (characterPanel == null) return;

        int xOffset = 10;
        int yButton = 10;
        int buttonWidth = 120;
        int buttonHeight = 40;
        int spacing = 10;

        foreach (var character in _allCharacters)
        {
            // 1. Crear Botón
            Button btn = new Button
            {
                Text = character.Name,
                Tag = character,
                Location = new Point(xOffset, yButton),
                Width = buttonWidth,
                Height = buttonHeight,
                BackColor = Color.LightGray
            };
            btn.Click += CharacterButton_Click;
            characterPanel.Controls.Add(btn);

            // 2. Crear Etiqueta de Estado (Level y RR)
            Label lblStatus = new Label
            {
                Text = "Buscando ventana...",
                Location = new Point(xOffset, yButton + buttonHeight + 5), // 5px debajo del botón
                AutoSize = true,
                ForeColor = Color.Gray,
                Font = new Font(this.Font.FontFamily, 8F)
            };
            characterPanel.Controls.Add(lblStatus);

            // 3. Almacenar el mapeo para la actualización periódica
            _statusLabels.Add(character, lblStatus);

            // Ajustar el offset para el siguiente personaje
            xOffset += buttonWidth + spacing;
        }

        // Iniciar el Timer de estado justo después de crear la UI
        SetupStatusTimer();
    }
    private void SetupStatusTimer()
    {
        if (_statusTimer != null) return;

        _statusTimer = new System.Windows.Forms.Timer();
        _statusTimer.Interval = 2000; // 2 segundos para actualizar el estado
        _statusTimer.Tick += StatusTimer_Tick;
        _statusTimer.Start();
    }

    private void StatusTimer_Tick(object sender, EventArgs e)
    {
        // Usamos Task.Run para no bloquear el hilo de la UI al buscar ventanas (que puede ser lento)
        Task.Run(() =>
        {
            foreach (var character in _allCharacters)
            {
                UpdateCharacterStatus(character);
            }
        });
    }

    // --- FUNCIÓN DE ACTUALIZACIÓN CLAVE ---
    private void UpdateCharacterStatus(CharacterData character)
    {
        // Las operaciones de búsqueda (BuscarVentanaYTitulo) se realizan fuera de la UI thread (en el Task.Run)
        var resultado = BuscarVentanaYTitulo(character.WindowPart);
        string titulo = resultado.titulo;

        // Actualizar la UI (Label) DEBE hacerse en el hilo de la UI
        if (this.InvokeRequired)
        {
            this.Invoke(new Action(() => UpdateStatusLabel(character, resultado.hWnd, titulo)));
            return;
        }

        UpdateStatusLabel(character, resultado.hWnd, titulo);
    }

    private void UpdateStatusLabel(CharacterData character, IntPtr hWnd, string titulo)
    {
        if (!_statusLabels.TryGetValue(character, out Label statusLabel)) return;

        if (hWnd != IntPtr.Zero)
        {
            int level = ExtraerLevel(titulo);
            int resets = ExtraerResets(titulo);

            if (level != -1 && resets != -1)
            {
                statusLabel.Text = $"LVL: {level} | RR: {resets}";

                // Resaltar si está listo para resetear (Nivel 400)
                if (level >= 400)
                {
                    statusLabel.ForeColor = Color.Green;
                    statusLabel.Font = new Font(statusLabel.Font, FontStyle.Bold);
                }
                else
                {
                    statusLabel.ForeColor = Color.Black;
                    statusLabel.Font = new Font(statusLabel.Font, FontStyle.Regular);
                }
            }
            else
            {
                statusLabel.Text = "Ventana OK (Error Formato)";
                statusLabel.ForeColor = Color.Red;
            }
        }
        else
        {
            // Ventana no encontrada
            statusLabel.Text = "Ventana no encontrada";
            statusLabel.ForeColor = Color.Gray;
            statusLabel.Font = new Font(statusLabel.Font, FontStyle.Regular);
        }
    }

    // --- MANEJO DE EVENTOS DE BOTONES ---
    private void CharacterButton_Click(object sender, EventArgs e)
    {
        Button btn = (Button)sender;
        CharacterData character = (CharacterData)btn.Tag;

        if (_activeThreads.ContainsKey(character.Name))
        {
            // Detener / Desactivar
            RequestStop(btn, character);
        }
        else
        {
            // Iniciar / Activar (Inicia inmediatamente un hilo)
            StartExecutionThread(character);
            // Cambiar estilo para reflejar "Activo" (buscando)
            btn.BackColor = Color.Orange;
            LogMessage($"Personaje '{character.Name}' iniciado en paralelo. Buscando ventana...", Color.Blue);
        }
    }

    private void RequestStop(Button btn, CharacterData character)
    {
        // Intentamos obtener el par (hilo, ejecutor)
        if (_activeThreads.TryGetValue(character.Name, out var threadData))
        {
            // 1. Indicar al objeto de ejecución que detenga el ciclo
            threadData.executor.RequestStop(); // ¡Accedemos directamente al ejecutor!

            // 2. Cambiar estilo a "Inactivo"
            btn.BackColor = Color.LightGray;
            btn.Enabled = false; // Deshabilitar temporalmente mientras se detiene
            LogMessage($"Solicitada la detención de '{character.Name}'. Esperando finalización...", Color.DarkRed);
        }
    }

    // --- GESTIÓN DE SECUENCIALIDAD ---
    private void StartExecutionThread(CharacterData character)
    {
        // Pasar el semáforo al ejecutor.
        AppExecution appExecutor = new AppExecution(character, _windowLock);
        appExecutor.OnLogMessage += LogMessage;

        Thread executionThread = new Thread(() =>
        {
            try
            {
                appExecutor.ExecuteCycle();
            }
            finally
            {
                ThreadCleanup(character.Name);
            }
        });

        executionThread.IsBackground = true;
        executionThread.Name = character.Name;

        lock (_activeThreads)
        {
            _activeThreads.Add(character.Name, (executionThread, appExecutor));
        }

        // Actualizar el botón a color "Ejecutando" (Naranja=Buscando, Verde Oscuro=Tomó el lock)
        UpdateCharacterButton(character.Name, Color.Orange, true);

        executionThread.Start();
    }

    private void ThreadCleanup(string characterName)
    {
        // Se ejecuta cuando el hilo de ejecución del personaje termina
        lock (_activeThreads)
        {
            _activeThreads.Remove(characterName);
        }

        UpdateCharacterButton(characterName, Color.LightGray, true); // Vuelve a inactivo y habilita
        LogMessage($"Ejecución para '{characterName}' finalizada/detenida. Cola desbloqueada.", Color.DarkRed);
    }

    // --- ACTUALIZACIÓN DE INTERFAZ (DEBE USAR Invoke) ---
    private void LogMessage(string message, Color color)
    {
        // Asegura que la actualización se haga en el hilo de la UI
        if (this.InvokeRequired)
        {
            this.Invoke(new AppExecution.LogMessageHandler(LogMessage), new object[] { message, color });
            return;
        }

        RichTextBox logBox = (RichTextBox)this.Controls.Find("logBox", true).FirstOrDefault();
        if (logBox == null) return;

        logBox.SelectionStart = logBox.TextLength;
        logBox.SelectionLength = 0;

        logBox.SelectionColor = color;
        logBox.AppendText($"{DateTime.Now:HH:mm:ss} | {message}\n");
        logBox.SelectionColor = logBox.ForeColor; // Reset color

        logBox.ScrollToCaret(); // Scroll al final
    }

    private void UpdateCharacterButton(string characterName, Color color, bool isEnabled)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(new Action(() => UpdateCharacterButton(characterName, color, isEnabled)));
            return;
        }

        FlowLayoutPanel flowPanel = (FlowLayoutPanel)this.Controls.Find("flowPanelCharacters", true).FirstOrDefault();
        if (flowPanel == null) return;

        Button btn = flowPanel.Controls.OfType<Button>()
                            .FirstOrDefault(b => ((CharacterData)b.Tag).Name == characterName);

        if (btn != null)
        {
            btn.BackColor = color;
            btn.Enabled = isEnabled;
        }
    }

    // Al cerrar el formulario, intentar detener todos los hilos
    private void Form1_FormClosing(object sender, FormClosingEventArgs e)
    {
        lock (_activeThreads)
        {
            foreach (var threadPair in _activeThreads.Values)
            {
                threadPair.executor.RequestStop();
            }
        }
    }

    private int ExtraerValorDelTitulo(string titulo, string etiquetaInicio)
    {
        // El formato del título es: ... Master Level: [605] Resets: [122]
        int indiceInicio = titulo.IndexOf(etiquetaInicio, StringComparison.OrdinalIgnoreCase);

        if (indiceInicio == -1) return -1; // Etiqueta no encontrada

        indiceInicio += etiquetaInicio.Length;

        int indiceFin = titulo.IndexOf("]", indiceInicio);

        if (indiceFin == -1) return -1; // Corchete de cierre no encontrado

        string valorTexto = titulo.Substring(indiceInicio, indiceFin - indiceInicio).Trim();

        if (int.TryParse(valorTexto, out int valor))
        {
            return valor;
        }

        return -1;
    }

    private int ExtraerLevel(string titulo)
    {
        return ExtraerValorDelTitulo(titulo, "Level: [");
    }

    private int ExtraerResets(string titulo)
    {
        return ExtraerValorDelTitulo(titulo, "Resets: [");
    }

    // Puedes reutilizar la de Master Level para el log de forma independiente si es necesario:
    private int ExtraerMasterLevel(string titulo)
    {
        return ExtraerValorDelTitulo(titulo, "Master Level: [");
    }

    // --- AGREGAR ESTA SECCIÓN DE WINDOWS API P/INVOKE EN Form1.cs ---
    #region WinAPI Structures and Constants for Window Search
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    // Función para buscar la ventana y obtener su título (Adaptada de AppExecution)
    private (IntPtr hWnd, string titulo) BuscarVentanaYTitulo(string contiene)
    {
        IntPtr ventanaEncontrada = IntPtr.Zero;
        string titulo = "";
        EnumWindows((hWnd, lParam) =>
        {
            if (IsWindowVisible(hWnd))
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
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
    #endregion
    // -----------------------------------------------------------------
}
