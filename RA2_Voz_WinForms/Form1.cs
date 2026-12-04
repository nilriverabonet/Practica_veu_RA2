using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Speech.Recognition;
using System.Windows.Forms;

namespace RA2_Voz_WinForms
{
    public partial class Form1 : Form
    {
        // Motor de reconocimiento y cultura
        private SpeechRecognitionEngine _rec;
        private CultureInfo _culture;
        private bool _escuchando = false;

        // Controles de la interfaz creados por código
        private Button btnStart;
        private Button btnStop;
        private Label lblUltimo;
        private Panel pnlColor;
        private TextBox txtLog;

        public Form1()
        {
            InitializeComponent();
            CrearInterfaz();

            Shown += Form1_Shown;
            FormClosing += Form1_FormClosing;
            btnStart.Click += (_, __) => StartRecognition();
            btnStop.Click += (_, __) => StopRecognition();
        }

        private void CrearInterfaz()
        {
            Text = "RA2 - Reconocimiento de voz";
            ClientSize = new Size(520, 420);
            StartPosition = FormStartPosition.CenterScreen;

            btnStart = new Button
            {
                Name = "btnStart",
                Text = "Iniciar voz",
                Location = new Point(20, 20),
                Size = new Size(120, 35)
            };

            btnStop = new Button
            {
                Name = "btnStop",
                Text = "Parar voz",
                Location = new Point(155, 20),
                Size = new Size(120, 35)
            };

            lblUltimo = new Label
            {
                Name = "lblUltimo",
                Text = "Último reconocido: -",
                Location = new Point(20, 70),
                AutoSize = true
            };

            pnlColor = new Panel
            {
                Name = "pnlColor",
                Location = new Point(20, 100),
                Size = new Size(480, 60),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.LightGray,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtLog = new TextBox
            {
                Name = "txtLog",
                Location = new Point(20, 175),
                Size = new Size(480, 225),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            Controls.AddRange(new Control[]
            {
                btnStart,
                btnStop,
                lblUltimo,
                pnlColor,
                txtLog
            });
        }

        private void Form1_Shown(object sender, EventArgs e)
        {
            btnStop.Enabled = false;

            try
            {
                // 1. Comprobar reconocedores instalados
                var reconocedores = SpeechRecognitionEngine.InstalledRecognizers();
                if (reconocedores.Count == 0)
                {
                    Log("No hay reconocedores de voz instalados en Windows.", true);
                    btnStart.Enabled = false;
                    return;
                }

                // Busca primero un reconocedor en español; si no hay, usa el primero disponible
                RecognizerInfo seleccionado = reconocedores[0];
                foreach (var r in reconocedores)
                {
                    if (r.Culture.TwoLetterISOLanguageName.Equals("es", StringComparison.OrdinalIgnoreCase))
                    {
                        seleccionado = r;
                        break;
                    }
                }

                _culture = seleccionado.Culture;
                _rec = new SpeechRecognitionEngine(_culture);

                // 2. Crear gramática de comandos
                var comandos = new Choices(
                    "hola",
                    "limpiar",
                    "salir",
                    "abrir bloc de notas",
                    "color rojo",
                    "color verde",
                    "color azul",
                    "abrir navegador",
                    "cataluña",
                    "españa"
                );

                var gb = new GrammarBuilder
                {
                    Culture = _culture // Evita errores si el idioma de Windows es distinto al del reconocedor
                };
                gb.Append(comandos);

                // 3. Cargar la gramática en el motor y suscribir el evento
                var gramatica = new Grammar(gb);
                _rec.LoadGrammar(gramatica);
                _rec.SpeechRecognized += Rec_SpeechRecognized;

                // 4. Configurar el micrófono como fuente
                _rec.SetInputToDefaultAudioDevice();

                Log($"Reconocedor listo ({_culture.Name}). Pulsa 'Iniciar voz' para empezar.");
            }
            catch (Exception ex)
            {
                Log($"Error al inicializar el reconocedor: {ex.Message}", true);
                btnStart.Enabled = false;
            }
        }

        private void StartRecognition()
        {
            if (_rec == null || _escuchando) return;

            try
            {
                _rec.RecognizeAsync(RecognizeMode.Multiple);
                _escuchando = true;
                btnStart.Enabled = false;
                btnStop.Enabled = true;
                Log("Escuchando comandos...");
            }
            catch (Exception ex)
            {
                Log($"No se pudo iniciar el reconocimiento: {ex.Message}", true);
            }
        }

        private void StopRecognition()
        {
            if (_rec == null || !_escuchando) return;

            _rec.RecognizeAsyncStop();
            _escuchando = false;
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            Log("Reconocimiento detenido.");
        }

        private void Rec_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            string texto = e.Result.Text;
            float confianza = e.Result.Confidence;

            // Filtrar por confianza mínima (60%)
            if (confianza < 0.60f)
            {
                Log($"Descartado por baja confianza: '{texto}' ({confianza:P0})");
                return;
            }

            lblUltimo.Text = $"Último reconocido: {texto}";
            Log($"Comando: '{texto}' | Confianza: {confianza:P0}");

            switch (texto)
            {
                case "hola":
                    MessageBox.Show("¡Hola! Comando de voz reconocido.", "Saludo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    break;

                case "limpiar":
                    txtLog.Clear();
                    break;

                case "abrir bloc de notas":
                    Process.Start("notepad.exe");
                    break;

                case "color rojo":
                    pnlColor.BackColor = Color.Red;
                    break;

                case "color verde":
                    pnlColor.BackColor = Color.Green;
                    break;

                case "color azul":
                    pnlColor.BackColor = Color.Blue;
                    break;

                case "abrir navegador":
                    Process.Start(new ProcessStartInfo("https://es.wikipedia.org")
                    {
                        UseShellExecute = true
                    });
                    break;

                case "cataluña":
                    Process.Start(new ProcessStartInfo("https://www.youtube.com/watch?v=Eyar4LaXg6w")
                    {
                        UseShellExecute = true
                    });
                    break;
                    
                case "españa":
                    Process.Start(new ProcessStartInfo("https://www.youtube.com/watch?v=nW-oL-gh5t8&list=RDnW-oL-gh5t8&start_radio=1")
                    {
                        UseShellExecute = true
                    });
                    break;

                case "salir":
                    Close();
                    break;
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_rec != null)
            {
                if (_escuchando)
                {
                    _rec.RecognizeAsyncCancel();
                    _escuchando = false;
                }
                _rec.Dispose();
                _rec = null;
            }
        }

        private void Log(string msg, bool isError = false)
        {
            string prefijo = isError ? "[ERROR] " : "";
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {prefijo}{msg}{Environment.NewLine}");
        }
    }
}