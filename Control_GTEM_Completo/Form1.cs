using Ivi.Visa;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using static Control_GTEM_Completo.Form1.InstrumentoInfo;

namespace Control_GTEM_Completo
{
    public partial class Form1 : Form
    {
        private readonly SerialPort PuertoCOM = new SerialPort();
        private readonly StringBuilder bufferSerial = new StringBuilder();
        private List<Control[]> ControlTxt;

        public GeneradorRF ModeloGenerador = new GeneradorRF();
        public AnalizadorRF ModeloAnalizador = new AnalizadorRF();
        public Posicionador ControlMotores = new Posicionador();

        private readonly List<PuntoMedicion> listaMediciones = new List<PuntoMedicion>();
        private int contadorPasos = 0;
        private bool barridoEnCurso = false;
        private int barridoId = 0;
        private List<Coordenada> planBarrido = new List<Coordenada>();
        private ConfiguracionBarrido configBarrido = new ConfiguracionBarrido();
        private double frecuenciaBarridoMHz = 0;

        private const int TiempoEstabilizacionMs = 3000;
        private const int MedicionesPorPosicion = 10;
        private const int IntervaloEntreMedicionesMs = 500;
        private const int ReintentosPorMedicion = 2;
        private bool barridoPorTiempo = false;
        private double segundosEspera = 0;

        /// <summary>
        /// Filtros de entrada de teclado para TextBox. Se enlazan al evento KeyPress y
        /// cancelan (e.Handled = true) los caracteres que producirían un número inválido.
        /// </summary>
        public static class RestriccionTeclado
        {
            /// <summary>
            /// Permite escribir números en notación científica (p. ej. 1e9, 2.5e6, 1e-3).
            /// Reglas: un solo '.', solo antes de la 'e'; una sola 'e' precedida por al menos
            /// un dígito; '+' o '-' únicamente inmediatamente después de la 'e'.
            /// </summary>
            public static void NotacionCientifica(object sender, KeyPressEventArgs e)
            {
                if (sender is not TextBox txt) return;
                if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar)) return;

                char tecla = char.ToLowerInvariant(e.KeyChar);
                string texto = txt.Text.ToLowerInvariant();
                bool hayE = texto.Contains('e');

                switch (tecla)
                {
                    case '.':
                        if (texto.Contains('.') || hayE) e.Handled = true;
                        break;

                    case 'e':
                        if (hayE || !texto.Any(char.IsDigit)) e.Handled = true;
                        break;

                    case '-':
                    case '+':
                        int pos = txt.SelectionStart;
                        if (pos == 0 || char.ToLowerInvariant(txt.Text[pos - 1]) != 'e') e.Handled = true;
                        break;

                    default:
                        e.Handled = true;
                        break;
                }
            }

            /// <summary>
            /// Permite números decimales con signo negativo (potencia del generador en dBm).
            /// Un solo '.', un solo '-' y solo en la primera posición del texto.
            /// </summary>
            public static void NotacionDecimalNegativa(object sender, KeyPressEventArgs e)
            {
                if (sender is not TextBox txt) return;

                if (e.KeyChar == '.' && txt.Text.Contains('.'))
                {
                    e.Handled = true;
                    return;
                }

                if (e.KeyChar == '-')
                {
                    if (txt.SelectionStart != 0 || txt.Text.Contains('-')) e.Handled = true;
                    return;
                }

                if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar != '.')
                {
                    e.Handled = true;
                }
            }
        }

        /// <summary>
        /// Constructor del formulario. Inicializa componentes, configura el temporizador de
        /// monitoreo de la conexión (1 s), asigna los filtros de teclado, agrupa los controles
        /// de cada eje (Horizontal, Vertical, Lineal) deshabilitándolos hasta que se active el
        /// movimiento, y prepara el puerto serial y el manejador de cierre.
        /// </summary>
        public Form1()
        {
            InitializeComponent();

            MonitorTimer.Interval = 1000;
            MonitorTimer.Tick += MantenerConectado;

            txtAmp.KeyPress += RestriccionTeclado.NotacionDecimalNegativa;
            txtFrecCent.KeyPress += RestriccionTeclado.NotacionCientifica;
            txtSPAN.KeyPress += RestriccionTeclado.NotacionCientifica;
            txtSeg.KeyPress += RestriccionTeclado.NotacionCientifica;

            ControlTxt = new List<Control[]>
            {
                new Control[]{ txtMovHorInicio, txtMovHorPasos, txtMovHorFinal, txtMovHorInd, bxHorSentido },
                new Control[]{ txtMovVerInicio, txtMovVerPasos, txtMovVerFinal, txtMovVerInd, bxVerSentido },
                new Control[]{ txtMovLinInicio, txtMovLinPasos, txtMovLinFinal, txtMovLinInd, bxLinSentido }
            };
            foreach (Control[] fila in ControlTxt)
            {
                foreach (Control config in fila)
                {
                    config.Enabled = false;
                    if (config is TextBox)
                    {
                        config.KeyPress += RestriccionTeclado.NotacionCientifica;
                    }
                }
            }

            ConfigurarPuertoSerial();
            FormClosing += Form1_FormClosing;
        }

        /// <summary>
        /// Manejador del evento Load (vacío); se conserva porque el diseñador puede tenerlo enlazado.
        /// </summary>
        private void Form1_Load(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// Define los parámetros del UART: 9600 baudios, timeouts de lectura/escritura de 1 s
        /// y terminador de línea '\n' (debe coincidir con el firmware del microcontrolador).
        /// </summary>
        private void ConfigurarPuertoSerial()
        {
            PuertoCOM.BaudRate = 9600;
            PuertoCOM.ReadTimeout = 1000;
            PuertoCOM.WriteTimeout = 1000;
            PuertoCOM.NewLine = "\n";
        }

        /// <summary>
        /// Secuencia de cierre seguro: detiene el monitor, cancela el barrido, envía GTEM_ALTO
        /// al micro, cierra el puerto COM, apaga la salida RF del generador y libera las sesiones VISA.
        /// </summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            MonitorTimer.Stop();
            barridoEnCurso = false;

            try { if (PuertoCOM.IsOpen) PuertoCOM.WriteLine("GTEM_ALTO"); } catch { }
            CerrarPuerto();

            try { if (ModeloGenerador.EstaConectado) ModeloGenerador.ActivarSalida(false); } catch { }
            ModeloGenerador.Dispose();
            ModeloAnalizador.Dispose();
        }

        /// <summary>
        /// Clase base para instrumentos GPIB controlados por VISA/SCPI. Encapsula la sesión
        /// (IMessageBasedSession), la sincronización por lock, la conexión, el envío de comandos,
        /// las consultas con conversión numérica, la lectura de la cola de errores y los límites
        /// de frecuencia. Implementa IDisposable para liberar la sesión.
        /// </summary>
        public class InstrumentoInfo : IDisposable
        {
            protected const int TimeoutMs = 5000;
            protected readonly object _sync = new object();

            public string Direccion { get; set; } = string.Empty;
            public string NombreIDN { get; set; } = string.Empty;
            public double MaxFrec { get; set; }
            public double MinFrec { get; set; }
            public double FrecSelect { get; set; }
            public double MinAmp { get; set; }
            public double MaxAmp { get; set; }

            protected IMessageBasedSession SesionVisa;

            public bool EstaConectado => SesionVisa != null;
            protected string Etiqueta => string.IsNullOrWhiteSpace(NombreIDN) ? Direccion : NombreIDN;

            public override string ToString() => $"{NombreIDN} ({Direccion})";

            /// <summary>
            /// Excepción propia de la capa de instrumentos; conserva el nombre del equipo que la originó.
            /// </summary>
            public class InstrumentoException : Exception
            {
                public string NombreEquipo { get; }
                public InstrumentoException(string nombreEquipo, string mensaje, Exception inner = null)
                    : base(mensaje, inner) => NombreEquipo = nombreEquipo;
            }

            /// <summary>
            /// Libera la sesión VISA (patrón Dispose) y suprime la finalización por el GC.
            /// </summary>
            public void Dispose()
            {
                Desconectar();
                GC.SuppressFinalize(this);
            }

            /// <summary>
            /// Convierte un double a texto con formato de ida y vuelta ("R") y cultura invariante
            /// para que el separador decimal sea siempre '.' en los comandos SCPI.
            /// </summary>
            protected static string Num(double valor) =>
                valor.ToString("R", CultureInfo.InvariantCulture);

            /// <summary>
            /// Lanza InstrumentoException si no existe una sesión VISA abierta.
            /// </summary>
            protected void ValidarConexion()
            {
                if (SesionVisa == null)
                    throw new InstrumentoException(Etiqueta, "El instrumento no está conectado.");
            }

            /// <summary>
            /// Abre una sesión temporal sobre el recurso GPIB, limpia el bus (Clear), envía *IDN?
            /// y devuelve la cadena de identificación. Propaga la excepción si el recurso no responde.
            /// </summary>
            public static string ObtenerIDN(string direccionGpib)
            {
                using var sesion = (IMessageBasedSession)GlobalResourceManager.Open(direccionGpib);
                sesion.TimeoutMilliseconds = 3000;
                try { sesion.Clear(); } catch { }
                sesion.FormattedIO.WriteLine("*IDN?");
                return sesion.FormattedIO.ReadLine().Trim();
            }

            /// <summary>
            /// Abre la sesión VISA de "Direccion" (cierra la anterior si existía), establece el
            /// timeout, ejecuta Clear y *CLS, y verifica la comunicación con *IDN?. Si falla
            /// desconecta y relanza como InstrumentoException. Operación protegida por lock.
            /// </summary>
            public void Conectar()
            {
                lock (_sync)
                {
                    Desconectar();
                    try
                    {
                        var sesion = (IMessageBasedSession)GlobalResourceManager.Open(Direccion);
                        sesion.TimeoutMilliseconds = TimeoutMs;
                        SesionVisa = sesion;

                        try { SesionVisa.Clear(); } catch { }
                        EscribirSCPI("*CLS");

                        string idn = ConsultaSCPI("*IDN?");
                        if (string.IsNullOrWhiteSpace(NombreIDN)) NombreIDN = idn;
                    }
                    catch (Exception ex)
                    {
                        Desconectar();
                        if (ex is InstrumentoException) throw;
                        throw new InstrumentoException(Etiqueta, $"No se pudo abrir {Direccion}: {ex.Message}", ex);
                    }
                }
            }

            /// <summary>
            /// Cierra y descarta la sesión VISA si existe, ignorando errores de cierre.
            /// </summary>
            public void Desconectar()
            {
                lock (_sync)
                {
                    if (SesionVisa != null)
                    {
                        try { SesionVisa.Dispose(); }
                        catch { }
                        finally { SesionVisa = null; }
                    }
                }
            }

            /// <summary>
            /// Envía un comando SCPI sin esperar respuesta (WriteLine). Envuelve los errores de VISA
            /// en InstrumentoException.
            /// </summary>
            protected void EscribirSCPI(string comando)
            {
                lock (_sync)
                {
                    ValidarConexion();
                    try { SesionVisa.FormattedIO.WriteLine(comando); }
                    catch (Exception ex)
                    {
                        throw new InstrumentoException(Etiqueta, $"Error al enviar '{comando}': {ex.Message}", ex);
                    }
                }
            }

            /// <summary>
            /// Envía una consulta SCPI (termina en '?') y devuelve la respuesta como texto sin espacios.
            /// Escritura y lectura se hacen dentro del mismo lock para evitar intercalar tráfico.
            /// </summary>
            protected string ConsultaSCPI(string comando)
            {
                lock (_sync)
                {
                    ValidarConexion();
                    try
                    {
                        SesionVisa.FormattedIO.WriteLine(comando);
                        return SesionVisa.FormattedIO.ReadLine().Trim();
                    }
                    catch (Exception ex)
                    {
                        throw new InstrumentoException(Etiqueta, $"Error en la consulta '{comando}': {ex.Message}", ex);
                    }
                }
            }

            /// <summary>
            /// Ejecuta una consulta SCPI y convierte la respuesta a double (cultura invariante).
            /// Lanza InstrumentoException si la respuesta no es numérica.
            /// </summary>
            protected double ConsultaSCPIDouble(string comando)
            {
                string respuesta = ConsultaSCPI(comando);
                if (!double.TryParse(respuesta, NumberStyles.Float, CultureInfo.InvariantCulture, out double valor))
                    throw new InstrumentoException(Etiqueta, $"Respuesta no numérica a '{comando}': '{respuesta}'");
                return valor;
            }

            /// <summary>
            /// Envía un comando de configuración y consulta inmediatamente la cola de errores del
            /// equipo (:SYST:ERR?). Si el instrumento reporta algún error lanza InstrumentoException
            /// con el detalle, lo que confirma que el comando fue aceptado.
            /// </summary>
            protected void ComandoSCPI(string comando)
            {
                lock (_sync)
                {
                    EscribirSCPI(comando);
                    string errores = LeerErrores();
                    if (errores.Length > 0)
                        throw new InstrumentoException(Etiqueta, $"El equipo rechazó '{comando}': {errores}");
                }
            }

            /// <summary>
            /// Vacía la cola de errores leyendo :SYST:ERR? hasta 10 veces o hasta recibir código 0.
            /// Devuelve los errores concatenados con " | " o cadena vacía si no hay ninguno.
            /// </summary>
            protected string LeerErrores()
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 10; i++)
                {
                    string r = ConsultaSCPI(":SYST:ERR?");
                    if (EsSinError(r)) break;
                    sb.Append(r).Append(" | ");
                }
                return sb.ToString().TrimEnd(' ', '|');
            }

            /// <summary>
            /// Interpreta una respuesta de :SYST:ERR? (formato "código,\"mensaje\""): devuelve true
            /// si el código numérico es 0 (+0,"No error").
            /// </summary>
            private static bool EsSinError(string respuesta)
            {
                string codigo = respuesta.Split(',')[0].Trim();
                return int.TryParse(codigo, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int n) && n == 0;
            }

            /// <summary>
            /// Descarta los errores pendientes en el instrumento sin propagar excepciones.
            /// </summary>
            protected void LimpiarErrores()
            {
                try { LeerErrores(); } catch { }
            }

            /// <summary>
            /// Sincroniza con el instrumento mediante *OPC? (bloquea hasta que termina la operación
            /// en curso). Ajusta temporalmente el timeout de VISA a "timeoutMs" y lo restaura al terminar.
            /// </summary>
            protected void EsperarOPC(int timeoutMs)
            {
                lock (_sync)
                {
                    ValidarConexion();
                    int anterior = SesionVisa.TimeoutMilliseconds;
                    SesionVisa.TimeoutMilliseconds = timeoutMs;
                    try { ConsultaSCPI("*OPC?"); }
                    finally { SesionVisa.TimeoutMilliseconds = anterior; }
                }
            }

            /// <summary>
            /// Consulta un límite del instrumento (p. ej. "...? MIN" / "...? MAX"). Si el equipo no
            /// lo soporta, limpia la cola de errores y devuelve el valor de respaldo.
            /// </summary>
            protected double ConsultaLimite(string comando, double respaldo)
            {
                try { return ConsultaSCPIDouble(comando); }
                catch (InstrumentoException)
                {
                    LimpiarErrores();
                    return respaldo;
                }
            }

            /// <summary>
            /// Lee los límites mínimo y máximo de frecuencia (:FREQ? MIN/MAX). Virtual: el
            /// analizador la sobrescribe para usar la frecuencia central.
            /// </summary>
            public virtual void FrecMaxMin()
            {
                ValidarConexion();
                MinFrec = ConsultaLimite(":FREQ? MIN", 0);
                MaxFrec = ConsultaLimite(":FREQ? MAX", double.MaxValue);
            }

            /// <summary>
            /// Rutina de inicialización posterior a la conexión: valida la sesión y lee los límites
            /// de frecuencia. Las clases derivadas amplían la lectura de límites propios.
            /// </summary>
            public virtual void Inicializar()
            {
                ValidarConexion();
                FrecMaxMin();
            }
        }

        /// <summary>
        /// Analizador de espectro RF (SCPI Agilent/Keysight). Configura frecuencia central, SPAN y
        /// nivel de referencia, y obtiene la amplitud del pico mediante marcador (Peak Search).
        /// </summary>
        public class AnalizadorRF : InstrumentoInfo
        {
            private const int TimeoutBarridoMs = 20000;

            public double SPAN { get; set; }
            private double SPANMin { get; set; }
            private double SPANMax { get; set; }

            /// <summary>
            /// Inicializa el analizador: límites de frecuencia central (vía base), límites de SPAN
            /// y límites del nivel de referencia.
            /// </summary>
            public override void Inicializar()
            {
                base.Inicializar();
                SPANMinMax();
                RefMaxMin();
            }

            /// <summary>
            /// Lee los límites de la frecuencia central (:FREQ:CENT? MIN/MAX).
            /// </summary>
            public override void FrecMaxMin()
            {
                ValidarConexion();
                MinFrec = ConsultaLimite(":FREQ:CENT? MIN", 0);
                MaxFrec = ConsultaLimite(":FREQ:CENT? MAX", double.MaxValue);
            }

            /// <summary>
            /// Lee los límites del SPAN de frecuencia (:FREQ:SPAN? MIN/MAX).
            /// </summary>
            public void SPANMinMax()
            {
                ValidarConexion();
                SPANMin = ConsultaLimite(":FREQ:SPAN? MIN", 0);
                SPANMax = ConsultaLimite(":FREQ:SPAN? MAX", double.MaxValue);
            }

            /// <summary>
            /// Lee los límites del nivel de referencia vertical (:DISP:WIND:TRAC:Y:RLEV? MIN/MAX),
            /// que se almacenan en MinAmp/MaxAmp.
            /// </summary>
            public void RefMaxMin()
            {
                ValidarConexion();
                MinAmp = ConsultaLimite(":DISP:WIND:TRAC:Y:RLEV? MIN", double.MinValue);
                MaxAmp = ConsultaLimite(":DISP:WIND:TRAC:Y:RLEV? MAX", double.MaxValue);
            }

            /// <summary>
            /// Programa frecuencia central (FrecSelect) y SPAN. Si textoSPAN está vacío usa el 10 %
            /// de la frecuencia central, acotado a [SPANMin, SPANMax]; si no, parsea y valida el
            /// rango. Deja el analizador en barrido simple (:INIT:CONT OFF) para disparar medidas
            /// bajo demanda.
            /// </summary>
            public void AnalizadorAjuste(string textoSPAN)
            {
                ValidarConexion();

                if (FrecSelect < MinFrec || FrecSelect > MaxFrec)
                    throw new InstrumentoException(Etiqueta,
                        $"La frecuencia central {FrecSelect} Hz está fuera del rango del analizador ({MinFrec} - {MaxFrec} Hz).");

                double span;
                if (string.IsNullOrWhiteSpace(textoSPAN))
                {
                    span = Math.Clamp(FrecSelect * 0.10, SPANMin, SPANMax);
                }
                else
                {
                    if (!double.TryParse(textoSPAN.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out span))
                        throw new InstrumentoException(Etiqueta, "El SPAN no es un número válido.");

                    if (span < SPANMin || span > SPANMax)
                        throw new InstrumentoException(Etiqueta,
                            $"El SPAN debe estar entre {SPANMin} y {SPANMax} Hz.");
                }
                SPAN = span;

                ComandoSCPI($":FREQ:CENT {Num(FrecSelect)} HZ");
                ComandoSCPI($":FREQ:SPAN {Num(SPAN)} HZ");
                ComandoSCPI(":INIT:CONT OFF");
            }

            /// <summary>
            /// Fija el nivel de referencia (dBm) tras validar que esté dentro de [MinAmp, MaxAmp].
            /// </summary>
            public void FijarNivelReferencia(double dbm)
            {
                ValidarConexion();
                if (dbm < MinAmp || dbm > MaxAmp)
                    throw new InstrumentoException(Etiqueta,
                        $"El nivel de referencia debe estar entre {MinAmp} y {MaxAmp} dBm.");
                ComandoSCPI($":DISP:WIND:TRAC:Y:RLEV {Num(dbm)} DBM");
            }

            /// <summary>
            /// Dispara un barrido (:INIT:IMM), espera su finalización con *OPC? (timeout de 20 s),
            /// activa el marcador 1, lo posiciona en el máximo (:CALC:MARK1:MAX) y devuelve su
            /// amplitud (:CALC:MARK1:Y?) en dBm.
            /// </summary>
            public double ObtenerPeakSearch()
            {
                lock (_sync)
                {
                    ValidarConexion();
                    ComandoSCPI(":INIT:IMM");
                    EsperarOPC(TimeoutBarridoMs);
                    ComandoSCPI(":CALC:MARK1:STAT ON");
                    ComandoSCPI(":CALC:MARK1:MAX");
                    return ConsultaSCPIDouble(":CALC:MARK1:Y?");
                }
            }
        }

        /// <summary>
        /// Generador de señal RF. Permite programar frecuencia y potencia con validación de rango,
        /// verificar la configuración leyéndola de vuelta y controlar la salida RF.
        /// </summary>
        public class GeneradorRF : InstrumentoInfo
        {
            public double PotenciaSelect { get; set; }

            /// <summary>
            /// Inicializa el generador: límites de frecuencia (vía base) y límites de potencia.
            /// </summary>
            public override void Inicializar()
            {
                base.Inicializar();
                AmpMaxMin();
            }

            /// <summary>
            /// Lee los límites de potencia de salida (:POW? MIN/MAX) en dBm.
            /// </summary>
            public void AmpMaxMin()
            {
                ValidarConexion();
                MinAmp = ConsultaLimite(":POW? MIN", double.MinValue);
                MaxAmp = ConsultaLimite(":POW? MAX", double.MaxValue);
            }

            /// <summary>
            /// Programa la frecuencia (Hz) tras validar [MinFrec, MaxFrec] y la guarda en FrecSelect.
            /// </summary>
            public void FijarFrecuencia(double hz)
            {
                ValidarConexion();
                if (hz < MinFrec || hz > MaxFrec)
                    throw new InstrumentoException(Etiqueta,
                        $"La frecuencia {hz} Hz está fuera del rango del generador ({MinFrec} - {MaxFrec} Hz).");

                ComandoSCPI($":FREQ {Num(hz)} HZ");
                FrecSelect = hz;
            }

            /// <summary>
            /// Programa la potencia (dBm) tras validar [MinAmp, MaxAmp] y la guarda en PotenciaSelect.
            /// </summary>
            public void FijarPotencia(double dbm)
            {
                ValidarConexion();
                if (dbm < MinAmp || dbm > MaxAmp)
                    throw new InstrumentoException(Etiqueta,
                        $"La potencia {dbm} dBm está fuera del rango del generador ({MinAmp} - {MaxAmp} dBm).");

                ComandoSCPI($":POW {Num(dbm)} DBM");
                PotenciaSelect = dbm;
            }

            /// <summary>
            /// Devuelve la frecuencia actual del generador en Hz (:FREQ?).
            /// </summary>
            public double LeerFrecuencia() => ConsultaSCPIDouble(":FREQ?");

            /// <summary>
            /// Devuelve la potencia actual del generador en dBm (:POW?).
            /// </summary>
            public double LeerPotencia() => ConsultaSCPIDouble(":POW?");

            /// <summary>
            /// Configura la señal de forma segura: apaga la salida, programa frecuencia y potencia
            /// y verifica leyendo de vuelta (tolerancia: max(1 Hz, 1 ppm) en frecuencia y 0.1 dB
            /// en potencia). Lanza InstrumentoException si el valor leído difiere.
            /// </summary>
            public void ConfigurarSenal(double hz, double dbm)
            {
                lock (_sync)
                {
                    ActivarSalida(false);
                    FijarFrecuencia(hz);
                    FijarPotencia(dbm);

                    double f = LeerFrecuencia();
                    if (Math.Abs(f - hz) > Math.Max(1.0, hz * 1e-6))
                        throw new InstrumentoException(Etiqueta, $"El generador quedó en {f} Hz y se pidió {hz} Hz.");

                    double p = LeerPotencia();
                    if (Math.Abs(p - dbm) > 0.1)
                        throw new InstrumentoException(Etiqueta, $"El generador quedó en {p} dBm y se pidió {dbm} dBm.");
                }
            }

            /// <summary>
            /// Enciende o apaga la salida RF (:OUTP ON / :OUTP OFF).
            /// </summary>
            public void ActivarSalida(bool estado)
            {
                ValidarConexion();
                ComandoSCPI(estado ? ":OUTP ON" : ":OUTP OFF");
            }
        }

        /// <summary>
        /// Modelo del posicionador de tres ejes. Almacena activación, parámetros (inicio, paso, final),
        /// cantidad de pasos y sentido de cada eje; valida la entrada del usuario y construye la
        /// trama GTEM_MOV que se envía al microcontrolador. No muestra cuadros de diálogo: devuelve
        /// el mensaje de error al llamador.
        /// </summary>
        public class Posicionador
        {
            public const int Horizontal = 0;
            public const int Vertical = 1;
            public const int Lineal = 2;

            public bool Conexion { get; set; }
            public int[] Activacion = new int[3];
            public double[,] MotorParametros = new double[3, 3];
            public string Trama { get; private set; } = string.Empty;
            public double[] PasosCantidad = new double[3];
            public int[] Sentido = new int[3];

            /// <summary>
            /// Traduce el texto del ComboBox de sentido a su código numérico del protocolo:
            /// "Antihorario" o "Izquierda" = 1; cualquier otro valor = 0. Ignora mayúsculas,
            /// espacios y puntos finales.
            /// </summary>
            public static int SentidoDesdeTexto(string seleccion)
            {
                string s = (seleccion ?? string.Empty).Trim().TrimEnd('.');
                return (s.Equals("Antihorario", StringComparison.OrdinalIgnoreCase) ||
                        s.Equals("Izquierda", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;
            }

            /// <summary>
            /// Lee y valida los parámetros de cada eje activo: números válidos, rangos máximos
            /// (Horizontal/Vertical: inicio ≤ 180 y final ≤ 360; Lineal: 15 cm), paso &gt; 0,
            /// inicio ≤ final y sentido seleccionado. Calcula la cantidad de pasos como
            /// round((final − inicio) / paso) y construye la trama. Devuelve false y el motivo en
            /// "error" si algo es inválido.
            /// </summary>
            public bool PrepararTrama(TextBox[,] ajuste, ComboBox[] sentidoGiro, out string error)
            {
                error = string.Empty;

                if (Activacion.Sum() == 0)
                {
                    error = "Activa al menos un movimiento (Horizontal, Vertical o Lineal).";
                    return false;
                }

                double[,] limites = {
                    { 180, 360 },
                    { 180, 360 },
                    {  15,   15 }
                };
                string[] nombres = { "Horizontal", "Vertical", "Lineal" };
                string[] campos = { "Inicio", "Pasos", "Final" };

                for (int i = 0; i < 3; i++)
                {
                    if (Activacion[i] == 0)
                    {
                        for (int j = 0; j < 3; j++) MotorParametros[i, j] = 0.0;
                        PasosCantidad[i] = 0;
                        Sentido[i] = 0;
                        continue;
                    }

                    for (int j = 0; j < 3; j++)
                    {
                        string texto = ajuste[i, j].Text.Trim();
                        if (!double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out double valor))
                        {
                            error = $"En el movimiento {nombres[i]}, el campo '{campos[j]}' está vacío o no es un número válido.";
                            return false;
                        }
                        MotorParametros[i, j] = valor;
                    }

                    double inicio = MotorParametros[i, 0];
                    double paso = MotorParametros[i, 1];
                    double final = MotorParametros[i, 2];

                    if (inicio < 0 || inicio > limites[i, 0] || final < 0 || final > limites[i, 1])
                    {
                        error = $"En el movimiento {nombres[i]}, los valores deben estar dentro de los rangos " +
                                $"permitidos (Max Inicio: {limites[i, 0]}, Max Final: {limites[i, 1]}).";
                        return false;
                    }
                    if (paso <= 0)
                    {
                        error = $"En el movimiento {nombres[i]}, los pasos deben ser mayores a 0.";
                        return false;
                    }
                    if (inicio > final)
                    {
                        error = $"En el movimiento {nombres[i]}, la posición inicial no puede ser mayor a la final.";
                        return false;
                    }

                    PasosCantidad[i] = Math.Round((final - inicio) / paso, MidpointRounding.AwayFromZero);

                    string seleccion = sentidoGiro[i].SelectedItem?.ToString()?.Trim() ?? string.Empty;
                    if (seleccion.Length == 0)
                    {
                        error = $"Selecciona el sentido de giro del movimiento {nombres[i]}.";
                        return false;
                    }
                    Sentido[i] = SentidoDesdeTexto(seleccion);
                }

                ConstruirTrama();
                return true;
            }

            /// <summary>
            /// Genera la trama "GTEM_MOV,..." con 15 campos CSV: por cada eje (Horizontal, Vertical,
            /// Lineal) activación, sentido, cantidad de pasos, inicio y paso, en cultura invariante
            /// y terminada en '\n'.
            /// </summary>
            private void ConstruirTrama()
            {
                var sb = new StringBuilder("GTEM_MOV,");
                for (int i = 0; i < 3; i++)
                {
                    sb.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},",
                        Activacion[i], Sentido[i], PasosCantidad[i], MotorParametros[i, 0], MotorParametros[i, 1]));
                }
                Trama = sb.ToString().TrimEnd(',') + "\n";
            }

            /// <summary>
            /// Crea una instantánea (ConfiguracionBarrido) de los parámetros actuales, de modo que
            /// cambios posteriores en la interfaz no afecten el cálculo de posiciones ni el CSV.
            /// Repeticiones equivale a la cantidad de pasos que recibe el microcontrolador.
            /// </summary>
            public ConfiguracionBarrido CrearConfiguracion()
            {
                var cfg = new ConfiguracionBarrido();
                for (int i = 0; i < 3; i++)
                {
                    bool hab = Activacion[i] != 0;
                    cfg.Habilitado[i] = hab;
                    cfg.Inicio[i] = hab ? MotorParametros[i, 0] : 0.0;
                    cfg.Paso[i] = hab ? MotorParametros[i, 1] : 0.0;
                    cfg.Repeticiones[i] = hab ? (int)PasosCantidad[i] : 0;
                }
                return cfg;
            }
        }

        /// <summary>
        /// Parámetros inmutables de un barrido por eje (0 = Horizontal, 1 = Vertical, 2 = Lineal).
        /// </summary>
        public class ConfiguracionBarrido
        {
            public bool[] Habilitado = new bool[3];
            public double[] Inicio = new double[3];
            public double[] Paso = new double[3];
            public int[] Repeticiones = new int[3];

            /// <summary>
            /// Posición física del eje para el índice n: Inicio + Paso × n. Un eje deshabilitado
            /// devuelve 0.
            /// </summary>
            public double Posicion(int eje, int indice) =>
                Habilitado[eje] ? Inicio[eje] + Paso[eje] * indice : 0.0;
        }

        /// <summary>
        /// Terna de índices (n) de los tres ejes asociada a una solicitud GTEM_PASO?.
        /// </summary>
        public class Coordenada
        {
            public int Lineal { get; }
            public int Vertical { get; }
            public int Horizontal { get; }

            public Coordenada(int lineal, int vertical, int horizontal)
            {
                Lineal = lineal;
                Vertical = vertical;
                Horizontal = horizontal;
            }
        }

        /// <summary>
        /// Simulador de la máquina de estados del firmware (manejarGTEM_MOV). Reproduce el orden
        /// de movimientos y de solicitudes de permiso para conocer la coordenada física en cada
        /// GTEM_PASO?. Si cambia la secuencia del ATmega, solo esta clase debe ajustarse.
        /// </summary>
        public static class RecorridoATmega
        {
            public static readonly bool RegresarVertical = false;
            public static readonly bool MedirPosicionFinal = false;

            /// <summary>
            /// Recorre los bucles anidados lineal → vertical → horizontal igual que el firmware y
            /// devuelve la lista ordenada de coordenadas en las que el micro pedirá permiso.
            /// Modela la bandera posMedida (evita pedir dos veces en la misma posición), el
            /// regreso del horizontal al inicio de cada fila, el regreso opcional del vertical y la
            /// medición final opcional. Las cantidades se fuerzan a un mínimo de 1 como en el micro.
            /// </summary>
            public static List<Coordenada> Simular(ConfiguracionBarrido cfg)
            {
                const int H = Posicionador.Horizontal;
                const int V = Posicionador.Vertical;
                const int L = Posicionador.Lineal;

                var plan = new List<Coordenada>();
                int[] idx = new int[3];
                bool posMedida = false;

                void Pedir()
                {
                    if (posMedida) return;
                    plan.Add(new Coordenada(idx[L], idx[V], idx[H]));
                    posMedida = true;
                }

                void Secuencia(int eje)
                {
                    if (!cfg.Habilitado[eje]) return;
                    Pedir();
                    if (cfg.Repeticiones[eje] > 0)
                    {
                        idx[eje]++;
                        posMedida = false;
                    }
                }

                int cantL = Math.Max(cfg.Repeticiones[L], 1);
                int cantV = Math.Max(cfg.Repeticiones[V], 1);
                int cantH = Math.Max(cfg.Repeticiones[H], 1);

                for (int l = 0; l < cantL; l++)
                {
                    Secuencia(L);
                    int vInicioCiclo = idx[V];

                    for (int v = 0; v < cantV; v++)
                    {
                        int hInicioFila = idx[H];

                        for (int h = 0; h < cantH; h++)
                            Secuencia(H);

                        if (cfg.Habilitado[H])
                        {
                            idx[H] = hInicioFila;
                            posMedida = true;
                        }

                        Secuencia(V);
                    }

                    if (RegresarVertical && cfg.Habilitado[V])
                    {
                        idx[V] = vInicioCiclo;
                        posMedida = true;
                    }
                }

                if (MedirPosicionFinal) Pedir();

                return plan;
            }
        }

        /// <summary>
        /// Registro de una posición medida: índices y posición física de cada eje (cm / grados),
        /// frecuencia, amplitud promedio en dBm y marca de tiempo.
        /// </summary>
        public class PuntoMedicion
        {
            public int NumeroPaso { get; set; }
            public int IndiceLineal { get; set; }
            public int IndiceVertical { get; set; }
            public int IndiceHorizontal { get; set; }
            public double PosLineal { get; set; }
            public double PosVertical { get; set; }
            public double PosHorizontal { get; set; }
            public double FrecuenciaMHz { get; set; }
            public double AmplitudPromedioDbm { get; set; }
            public DateTime Hora { get; set; }
        }

        /// <summary>
        /// Enumera los recursos VISA "GPIB?*INSTR", consulta *IDN? a cada uno y devuelve los que
        /// respondieron junto con la lista de mensajes de fallo. Es síncrona; se invoca con
        /// Task.Run para no bloquear la interfaz.
        /// </summary>
        private static (List<InstrumentoInfo> Encontrados, List<string> Fallos) BuscarInstrumentosGpib()
        {
            var encontrados = new List<InstrumentoInfo>();
            var fallos = new List<string>();
            List<string> recursos;

            try
            {
                recursos = GlobalResourceManager.Find("GPIB?*INSTR").ToList();
            }
            catch (Exception ex)
            {
                fallos.Add($"Búsqueda VISA: {ex.Message}");
                return (encontrados, fallos);
            }

            foreach (string direccion in recursos)
            {
                try
                {
                    string idn = InstrumentoInfo.ObtenerIDN(direccion);
                    encontrados.Add(new InstrumentoInfo { Direccion = direccion, NombreIDN = idn });
                }
                catch (Exception ex)
                {
                    fallos.Add($"{direccion}: {ex.Message}");
                }
            }
            return (encontrados, fallos);
        }

        /// <summary>
        /// Evento del botón de conexión GPIB. Bloquea durante un barrido, busca instrumentos de
        /// forma asíncrona, exige al menos dos, abre la ventana de selección (generador/analizador),
        /// reemplaza los modelos anteriores y los conecta e inicializa. Restaura el cursor y el
        /// botón en el bloque finally.
        /// </summary>
        private async void BtnConectarGpib_Click(object sender, EventArgs e)
        {
            if (barridoEnCurso)
            {
                MessageBox.Show("No puedes reconectar los instrumentos durante un barrido.", "Barrido en curso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var boton = (Control)sender;
            boton.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                var (encontrados, fallos) = await Task.Run(BuscarInstrumentosGpib);

                if (encontrados.Count == 0)
                {
                    string detalle = fallos.Count > 0 ? "\n\nDetalle:\n" + string.Join("\n", fallos) : string.Empty;
                    MessageBox.Show(
                        "No se detectó ningún instrumento GPIB que responda a *IDN?." + detalle +
                        "\n\nRevisa: runtime VISA instalado (NI-VISA o Keysight IO Libraries), que la tarjeta GPIB " +
                        "aparezca en NI MAX / Connection Expert, cables y equipos encendidos.",
                        "Sin instrumentos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (encontrados.Count < 2)
                {
                    MessageBox.Show(
                        $"Solo se detectó 1 instrumento ({encontrados[0]}). Se necesitan dos: generador y analizador.",
                        "Instrumentos insuficientes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using var ventana = new GPIBSelect(encontrados);
                if (ventana.ShowDialog(this) != DialogResult.OK) return;

                ModeloGenerador.Dispose();
                ModeloAnalizador.Dispose();
                ModeloGenerador = ventana.GeneradorElegido;
                ModeloAnalizador = ventana.AnalizadorElegido;

                bool genOk = await InicializarInstrumentoAsync(ModeloGenerador, panelGen, "Generador");
                bool anaOk = await InicializarInstrumentoAsync(ModeloAnalizador, panelFrec, "Analizador");

                if (genOk && anaOk)
                {
                    MessageBox.Show(
                        $"Generador: {ModeloGenerador}\nAnalizador: {ModeloAnalizador}",
                        "Instrumentos conectados", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            finally
            {
                Cursor = Cursors.Default;
                boton.Enabled = true;
            }
        }

        /// <summary>
        /// Conecta e inicializa un instrumento en un hilo secundario (llamada virtual a Inicializar).
        /// Pinta el panel indicador en verde si tiene éxito o en rojo si falla (y desconecta).
        /// Devuelve true/false según el resultado.
        /// </summary>
        private async Task<bool> InicializarInstrumentoAsync(InstrumentoInfo instrumento, Control panel, string rol)
        {
            try
            {
                await Task.Run(() =>
                {
                    instrumento.Conectar();
                    instrumento.Inicializar();
                });
                panel.BackColor = Color.LimeGreen;
                return true;
            }
            catch (Exception ex)
            {
                panel.BackColor = Color.DarkRed;
                instrumento.Desconectar();
                MessageBox.Show($"No se pudo inicializar el {rol}:\n{ex.Message}", "Error GPIB",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// Desuscribe el evento DataReceived y cierra el puerto COM si está abierto, ignorando errores.
        /// </summary>
        private void CerrarPuerto()
        {
            PuertoCOM.DataReceived -= PuertoCOM_DataReceived;
            try { if (PuertoCOM.IsOpen) PuertoCOM.Close(); } catch { }
        }

        /// <summary>
        /// Detección automática del posicionador. Recorre los puertos COM disponibles: abre cada
        /// uno, espera 1.5 s (reinicio del Arduino al abrir), envía "ID" y acepta el puerto que
        /// responda "CONTROL_GTEM". Solo tras el handshake suscribe DataReceived (para no competir
        /// con ReadLine), marca la conexión y arranca el monitor periódico.
        /// </summary>
        private async void btnConecatarPosicionador_Click(object sender, EventArgs e)
        {
            if (barridoEnCurso)
            {
                MessageBox.Show("No puedes reconectar el posicionador durante un barrido.", "Barrido en curso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var boton = (Control)sender;
            boton.Enabled = false;
            PicEngine.Visible = true;
            bool conectado = false;
            string puertoOk = string.Empty;

            try
            {
                MonitorTimer.Stop();
                CerrarPuerto();
                ControlMotores.Conexion = false;
                panelPos.BackColor = Color.DarkRed;

                string[] puertos = SerialPort.GetPortNames();

                foreach (string puerto in puertos)
                {
                    try
                    {
                        PuertoCOM.PortName = puerto;
                        PuertoCOM.Open();
                        await Task.Delay(1500);
                        PuertoCOM.DiscardInBuffer();
                        PuertoCOM.Write("ID\n");

                        if (PuertoCOM.ReadLine().Trim() == "CONTROL_GTEM")
                        {
                            conectado = true;
                            puertoOk = puerto;
                            break;
                        }
                    }
                    catch { }

                    CerrarPuerto();
                }
            }
            finally
            {
                PicEngine.Visible = false;
                boton.Enabled = true;
            }

            if (conectado)
            {
                lock (bufferSerial) bufferSerial.Clear();
                PuertoCOM.DataReceived += PuertoCOM_DataReceived;

                ControlMotores.Conexion = true;
                panelPos.BackColor = Color.LimeGreen;
                MonitorTimer.Start();
                MessageBox.Show($"Se ha conectado correctamente al puerto {puertoOk}.", "Conexion Exitosa",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("No se encontró el posicionador (ningún puerto respondió CONTROL_GTEM).",
                    "Conexion Fallida", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Tick del temporizador (1 s). Verifica que el puerto siga abierto y que su nombre siga
        /// listado en el sistema; si no, invoca PerderConexion().
        /// </summary>
        private void MantenerConectado(object sender, EventArgs e)
        {
            try
            {
                bool puertoExiste = Array.Exists(SerialPort.GetPortNames(), p => p == PuertoCOM.PortName);
                if (PuertoCOM.IsOpen && puertoExiste) return;
            }
            catch { }

            PerderConexion();
        }

        /// <summary>
        /// Maneja una desconexión abrupta: detiene el monitor, cierra el puerto, marca el estado
        /// como desconectado y, si había un barrido en curso, lo cancela, apaga la salida RF y
        /// rehabilita el botón de inicio. Notifica al usuario.
        /// </summary>
        private void PerderConexion()
        {
            MonitorTimer.Stop();
            CerrarPuerto();
            panelPos.BackColor = Color.DarkRed;
            ControlMotores.Conexion = false;

            if (barridoEnCurso)
            {
                barridoEnCurso = false;
                ApagarSalidaRF();
                btnIniciarBarrido.Enabled = true;
            }

            MessageBox.Show("Se ha perdido conexión con el puerto COM", "Desconexion ABRUPTA",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>
        /// Desconexión manual del posicionador. Si hay un barrido activo envía GTEM_ALTO y apaga
        /// la salida RF antes de cerrar el puerto; luego actualiza el indicador de estado.
        /// </summary>
        private void btnDesconectarPosicionador_Click(object sender, EventArgs e)
        {
            MonitorTimer.Stop();

            if (PuertoCOM.IsOpen)
            {
                if (barridoEnCurso)
                {
                    barridoEnCurso = false;
                    try { PuertoCOM.WriteLine("GTEM_ALTO"); } catch { }
                    ApagarSalidaRF();
                    btnIniciarBarrido.Enabled = true;
                }

                CerrarPuerto();
                ControlMotores.Conexion = false;
                panelPos.BackColor = Color.DarkRed;
                MessageBox.Show("Se ha desconectado correctamente el puerto.", "Desconectado correctamente",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("El puerto ya se encuentra desconectado.", "Desconectado",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Evento ItemCheck de la lista de movimientos: guarda la activación del eje (índice del
        /// item) en ControlMotores y habilita o deshabilita los controles de su fila.
        /// </summary>
        private void checkedMovimiento_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            ControlMotores.Activacion[e.Index] = (e.NewValue == CheckState.Checked) ? 1 : 0;
            ActivacionMovimiento(ControlTxt[e.Index], e.NewValue == CheckState.Checked);
        }

        /// <summary>
        /// Habilita o deshabilita los controles de un eje. Al desactivar limpia los TextBox y
        /// deselecciona los ComboBox.
        /// </summary>
        private void ActivacionMovimiento(Control[] fila, bool activacion)
        {
            foreach (Control ctrl in fila)
            {
                ctrl.Enabled = activacion;
                if (!activacion)
                {
                    ctrl.Text = "";
                    if (ctrl is ComboBox cmb) cmb.SelectedIndex = -1;
                }
            }
        }

        /// <summary>
        /// Inicia un barrido. Verifica conexiones (los instrumentos solo en modo por medición),
        /// valida parámetros, crea la instantánea de configuración y el plan de coordenadas
        /// simulado, configura generador y analizador, reinicia contadores y buffers, incrementa
        /// barridoId y envía la trama GTEM_MOV al micro. Ante error apaga RF y rehabilita el botón.
        /// </summary>
        private async void btnIniciarBarrido_Click(object sender, EventArgs e)
        {
            if (barridoEnCurso) return;

            bool modoTiempo = MovTiempo.Checked;

            if (!modoTiempo && (!ModeloGenerador.EstaConectado || !ModeloAnalizador.EstaConectado))
            {
                MessageBox.Show("Primero conecta el Generador y el Analizador por GPIB.", "ERROR de conexión",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!PuertoCOM.IsOpen || !ControlMotores.Conexion)
            {
                MessageBox.Show("Primero conecta el posicionador (puerto COM).", "Puerto No Disponible",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!ValidarParametros(modoTiempo, out double frecHz, out double potenciaDbm, out double segundos)) return;

            ConfiguracionBarrido cfg = ControlMotores.CrearConfiguracion();
            List<Coordenada> plan = RecorridoATmega.Simular(cfg);

            string textoSpan = txtSPAN.Text.Trim();
            btnIniciarBarrido.Enabled = false;

            try
            {
                if (!modoTiempo)
                    await Task.Run(() => ConfigurarEquipos(frecHz, potenciaDbm, textoSpan));

                listaMediciones.Clear();
                contadorPasos = 0;
                configBarrido = cfg;
                planBarrido = plan;
                barridoPorTiempo = modoTiempo;
                segundosEspera = segundos;
                frecuenciaBarridoMHz = modoTiempo ? 0 : frecHz / 1e6;
                barridoId++;
                lock (bufferSerial) bufferSerial.Clear();
                PuertoCOM.DiscardInBuffer();

                barridoEnCurso = true;
                PuertoCOM.Write(ControlMotores.Trama);
            }
            catch (Exception ex)
            {
                barridoEnCurso = false;
                ApagarSalidaRF();
                btnIniciarBarrido.Enabled = true;
                MessageBox.Show($"No se pudo iniciar el barrido:\n{ex.Message}", "Error al iniciar",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Valida las entradas de la interfaz. Modo tiempo: segundos &gt; 0. Modo medición:
        /// frecuencia central &gt; 0 (Hz) y potencia numérica (dBm). En ambos, delega en
        /// Posicionador.PrepararTrama la validación de los tres ejes. Devuelve los valores
        /// parseados por parámetros out y muestra el error al usuario si hay alguno.
        /// </summary>
        private bool ValidarParametros(bool modoTiempo, out double frecHz, out double potenciaDbm, out double segundos)
        {
            frecHz = 0; potenciaDbm = 0; segundos = 0;

            if (modoTiempo)
            {
                if (!double.TryParse(txtSeg.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out segundos) || segundos <= 0)
                {
                    MessageBox.Show("Ingresa un tiempo de espera válido en segundos (mayor a 0).", "Tiempo inválido",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtSeg.Focus();
                    return false;
                }
            }
            else
            {
                if (!double.TryParse(txtFrecCent.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out frecHz) || frecHz <= 0)
                {
                    MessageBox.Show("Ingresa una frecuencia central válida en Hz (por ejemplo 1e9).", "Frecuencia inválida",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtFrecCent.Focus();
                    return false;
                }
                if (!double.TryParse(txtAmp.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out potenciaDbm))
                {
                    MessageBox.Show("Ingresa una potencia válida en dBm (por ejemplo -10).", "Potencia inválida",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtAmp.Focus();
                    return false;
                }
            }

            TextBox[,] movDatos = new TextBox[3, 3]
            {
        { txtMovHorInicio, txtMovHorPasos, txtMovHorFinal },
        { txtMovVerInicio, txtMovVerPasos, txtMovVerFinal },
        { txtMovLinInicio, txtMovLinPasos, txtMovLinFinal }
            };
            ComboBox[] sentidoGiro = { bxHorSentido, bxVerSentido, bxLinSentido };

            if (!ControlMotores.PrepararTrama(movDatos, sentidoGiro, out string error))
            {
                MessageBox.Show(error, "Parámetros de movimiento", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Prepara ambos equipos antes del barrido: configura y verifica la señal del generador
        /// (salida OFF), ajusta frecuencia central y SPAN del analizador y, solo si todo fue
        /// correcto, enciende la salida RF. Se ejecuta en un hilo secundario.
        /// </summary>
        private void ConfigurarEquipos(double frecHz, double potenciaDbm, string textoSpan)
        {
            ModeloGenerador.ConfigurarSenal(frecHz, potenciaDbm);

            ModeloAnalizador.FrecSelect = frecHz;
            ModeloAnalizador.AnalizadorAjuste(textoSpan);

            ModeloGenerador.ActivarSalida(true);
        }

        /// <summary>
        /// Apaga la salida RF del generador de forma asíncrona (fire-and-forget) sin bloquear la
        /// interfaz y sin propagar excepciones.
        /// </summary>
        private void ApagarSalidaRF()
        {
            var gen = ModeloGenerador;
            if (gen == null || !gen.EstaConectado) return;
            _ = Task.Run(() => { try { gen.ActivarSalida(false); } catch { } });
        }

        /// <summary>
        /// Evento DataReceived del puerto serial (hilo del pool). Acumula los datos en bufferSerial,
        /// extrae las líneas completas terminadas en '\n' conservando el fragmento incompleto y
        /// despacha cada línea al hilo de la interfaz con BeginInvoke → ProcesarComandoMicro.
        /// </summary>
        private void PuertoCOM_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            var lineas = new List<string>();
            try
            {
                lock (bufferSerial)
                {
                    bufferSerial.Append(PuertoCOM.ReadExisting());
                    string texto = bufferSerial.ToString();
                    int inicio = 0, idx;
                    while ((idx = texto.IndexOf('\n', inicio)) >= 0)
                    {
                        string linea = texto.Substring(inicio, idx - inicio).Trim();
                        if (linea.Length > 0) lineas.Add(linea);
                        inicio = idx + 1;
                    }
                    bufferSerial.Clear();
                    bufferSerial.Append(texto.Substring(inicio));
                }
            }
            catch { return; }

            foreach (string linea in lineas)
            {
                try
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    string copia = linea;
                    BeginInvoke(new Action(async () => await ProcesarComandoMicro(copia)));
                }
                catch { }
            }
        }

        /// <summary>
        /// Interpreta los mensajes del microcontrolador: GTEM_PASO? (solicita medición/espera),
        /// GTEM_BAR_COMP (barrido terminado) y GTEM_BAR_CANC (cancelado desde el equipo; libera
        /// el estado del barrido si seguía activo).
        /// </summary>
        private async Task ProcesarComandoMicro(string comando)
        {
            switch (comando)
            {
                case "GTEM_PASO?":
                    await EjecutarPasoAsync();
                    break;

                case "GTEM_BAR_COMP":
                    FinalizarBarrido();
                    break;

                case "GTEM_BAR_CANC":
                    if (barridoEnCurso)
                    {
                        barridoEnCurso = false;
                        ApagarSalidaRF();
                        btnIniciarBarrido.Enabled = true;
                        MessageBox.Show("El posicionador canceló el barrido.", "Barrido cancelado",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    break;
            }
        }

        /// <summary>
        /// Indica si el barrido identificado por idBarrido sigue activo y es el actual. Evita que
        /// tareas asíncronas de un barrido cancelado escriban resultados en uno nuevo.
        /// </summary>
        private bool SigueVigente(int idBarrido) => barridoEnCurso && idBarrido == barridoId;

        /// <summary>
        /// Valida una amplitud: descarta NaN, infinito y valores de magnitud ≥ 1e30
        /// (el valor SCPI 9.91E37 indica "sin dato").
        /// </summary>
        private static bool EsAmplitudValida(double valor) =>
            !double.IsNaN(valor) && !double.IsInfinity(valor) && Math.Abs(valor) < 1e30;

        /// <summary>
        /// Realiza una medición Peak Search con hasta ReintentosPorMedicion reintentos, separados
        /// por IntervaloEntreMedicionesMs. Devuelve la amplitud válida, null si el barrido fue
        /// cancelado, o lanza InvalidOperationException si agota los intentos.
        /// </summary>
        private async Task<double?> MedirValidaAsync(int idBarrido, int numeroMedicion)
        {
            string ultimoError = "sin detalle";

            for (int intento = 0; intento <= ReintentosPorMedicion; intento++)
            {
                if (intento > 0)
                {
                    await Task.Delay(IntervaloEntreMedicionesMs);
                    if (!SigueVigente(idBarrido)) return null;
                }

                try
                {
                    double valor = await Task.Run(() => ModeloAnalizador.ObtenerPeakSearch());
                    if (!SigueVigente(idBarrido)) return null;

                    if (EsAmplitudValida(valor)) return valor;
                    ultimoError = $"el analizador devolvió un valor no válido ({valor})";
                }
                catch (Exception ex)
                {
                    if (!SigueVigente(idBarrido)) return null;
                    ultimoError = ex.Message;
                }
            }

            throw new InvalidOperationException(
                $"La medición {numeroMedicion} de {MedicionesPorPosicion} falló tras {ReintentosPorMedicion + 1} intentos: {ultimoError}");
        }

        /// <summary>
        /// Toma MedicionesPorPosicion mediciones válidas separadas por 500 ms y devuelve su
        /// promedio aritmético (dBm). Devuelve null si el barrido se cancela durante el proceso.
        /// </summary>
        private async Task<double?> MedirPromedioAsync(int idBarrido)
        {
            double suma = 0;

            for (int i = 0; i < MedicionesPorPosicion; i++)
            {
                double? valor = await MedirValidaAsync(idBarrido, i + 1);
                if (valor == null || !SigueVigente(idBarrido)) return null;
                suma += valor.Value;

                if (i < MedicionesPorPosicion - 1)
                {
                    await Task.Delay(IntervaloEntreMedicionesMs);
                    if (!SigueVigente(idBarrido)) return null;
                }
            }

            return suma / MedicionesPorPosicion;
        }

        /// <summary>
        /// Atiende una solicitud GTEM_PASO?. En modo tiempo delega en EsperarTiempoAsync. En modo
        /// medición: obtiene la coordenada del plan simulado (aborta si el micro excede el plan),
        /// asegura la salida RF, espera la estabilización, calcula el promedio, guarda el
        /// PuntoMedicion con sus posiciones físicas y responde GTEM_PASO_OK para que el micro continúe.
        /// </summary>
        private async Task EjecutarPasoAsync()
        {
            if (!barridoEnCurso) return;

            int idBarrido = barridoId;
            contadorPasos++;
            int numeroPaso = contadorPasos;

            if (barridoPorTiempo)
            {
                await EsperarTiempoAsync(idBarrido, numeroPaso);
                return;
            }

            if (numeroPaso > planBarrido.Count)
            {
                DetenerBarrido(
                    $"El microcontrolador pidió la medición #{numeroPaso}, pero el recorrido esperado solo tiene {planBarrido.Count}.\n" +
                    "Si cambiaste la lógica de movimiento del ATmega, actualiza RecorridoATmega.Simular().",
                    "Recorrido inesperado", MessageBoxIcon.Error);
                return;
            }

            Coordenada coord = planBarrido[numeroPaso - 1];

            try
            {
                await Task.Run(() => ModeloGenerador.ActivarSalida(true));
                if (!SigueVigente(idBarrido)) return;

                await Task.Delay(TiempoEstabilizacionMs);
                if (!SigueVigente(idBarrido)) return;

                DateTime hora = DateTime.Now;
                double? promedio = await MedirPromedioAsync(idBarrido);
                if (promedio == null || !SigueVigente(idBarrido)) return;

                listaMediciones.Add(new PuntoMedicion
                {
                    NumeroPaso = numeroPaso,
                    IndiceLineal = coord.Lineal,
                    IndiceVertical = coord.Vertical,
                    IndiceHorizontal = coord.Horizontal,
                    PosLineal = configBarrido.Posicion(Posicionador.Lineal, coord.Lineal),
                    PosVertical = configBarrido.Posicion(Posicionador.Vertical, coord.Vertical),
                    PosHorizontal = configBarrido.Posicion(Posicionador.Horizontal, coord.Horizontal),
                    FrecuenciaMHz = ModeloGenerador.FrecSelect / 1e6,
                    AmplitudPromedioDbm = promedio.Value,
                    Hora = hora
                });

                PuertoCOM.WriteLine("GTEM_PASO_OK");
            }
            catch (Exception ex)
            {
                if (!SigueVigente(idBarrido)) return;
                DetenerBarrido($"El barrido se detuvo en la posición #{numeroPaso}:\n{ex.Message}",
                    "Error en el barrido", MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Cierre normal del barrido (GTEM_BAR_COMP): apaga RF (modo medición), rehabilita el
        /// botón, compara las pausas recibidas contra el plan simulado y calcula las celdas sin
        /// medir de la matriz. En modo tiempo solo informa; en modo medición ofrece guardar el CSV.
        /// </summary>
        private void FinalizarBarrido()
        {
            if (!barridoEnCurso) return;
            barridoEnCurso = false;

            if (!barridoPorTiempo) ApagarSalidaRF();
            btnIniciarBarrido.Enabled = true;

            string avisos = string.Empty;

            if (contadorPasos != planBarrido.Count)
            {
                avisos += $"\n\nADVERTENCIA: el micro pidió {contadorPasos} pausas/mediciones y el recorrido modelado esperaba " +
                          $"{planBarrido.Count}. Si cambiaste la lógica de movimiento del ATmega, actualiza " +
                          "RecorridoATmega.Simular().";
            }

            if (barridoPorTiempo)
            {
                MessageBox.Show(
                    $"El barrido por tiempo ha finalizado ({contadorPasos} posiciones, {segundosEspera} s en cada una)." + avisos,
                    "Barrido Completado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var (total, medidas) = ResumenMatriz();
            if (medidas < total)
            {
                avisos += $"\n\nEn la matriz hay {total - medidas} de {total} celdas sin medir (quedarán vacías en el archivo): " +
                          "son posiciones a las que llegó el recorrido del ATmega pero en las que no pidió medir.";
            }

            DialogResult respuesta = MessageBox.Show(
                $"El barrido ha finalizado con {listaMediciones.Count} posiciones registradas (cada una es el promedio de " +
                $"{MedicionesPorPosicion} mediciones)." + avisos +
                "\n\n¿Deseas guardar la información obtenida en un archivo de Excel/CSV?",
                "Barrido Completado", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (respuesta == DialogResult.Yes) AbrirDirectorioGuardarExcel();
        }

        /// <summary>
        /// Aborta el barrido desde la interfaz: marca el fin, envía GTEM_ALTO al micro, apaga la
        /// salida RF, rehabilita el botón de inicio y muestra el mensaje indicado.
        /// </summary>
        private void DetenerBarrido(string mensaje, string titulo, MessageBoxIcon icono)
        {
            barridoEnCurso = false;
            try { if (PuertoCOM.IsOpen) PuertoCOM.WriteLine("GTEM_ALTO"); } catch { }
            ApagarSalidaRF();
            btnIniciarBarrido.Enabled = true;
            MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, icono);
        }

        /// <summary>
        /// Formatea un número con hasta 6 decimales en cultura invariante.
        /// </summary>
        private static string FormatoNum(double valor) =>
            valor.ToString("0.######", CultureInfo.InvariantCulture);

        /// <summary>
        /// Formatea un ángulo como número seguido del símbolo de grado.
        /// </summary>
        private static string FormatoGrados(double valor) => FormatoNum(valor) + "°";

        /// <summary>
        /// Formatea una amplitud (dBm) con hasta 3 decimales en cultura invariante.
        /// </summary>
        private static string FormatoAmplitud(double valor) =>
            valor.ToString("0.###", CultureInfo.InvariantCulture);

        /// <summary>
        /// Devuelve, ordenados, los índices que forman filas/columnas/bloques de un eje: los
        /// índices donde hubo mediciones más las posiciones teóricas 0..Repeticiones si el eje
        /// está habilitado (solo 0 si no lo está).
        /// </summary>
        private List<int> IndicesDelEje(int eje, Func<PuntoMedicion, int> selector)
        {
            var conjunto = new SortedSet<int>(listaMediciones.Select(selector));
            if (configBarrido.Habilitado[eje])
            {
                for (int i = 0; i <= configBarrido.Repeticiones[eje]; i++) conjunto.Add(i);
            }
            else
            {
                conjunto.Add(0);
            }
            return conjunto.ToList();
        }

        /// <summary>
        /// Calcula el tamaño de la matriz lineal × vertical × horizontal y cuántas de sus celdas
        /// tienen una medición (combinaciones de índices distintas).
        /// </summary>
        private (int Total, int Medidas) ResumenMatriz()
        {
            int nL = IndicesDelEje(Posicionador.Lineal, p => p.IndiceLineal).Count;
            int nV = IndicesDelEje(Posicionador.Vertical, p => p.IndiceVertical).Count;
            int nH = IndicesDelEje(Posicionador.Horizontal, p => p.IndiceHorizontal).Count;

            int medidas = listaMediciones
                .Select(p => (p.IndiceLineal, p.IndiceVertical, p.IndiceHorizontal))
                .Distinct()
                .Count();

            return (nL * nV * nH, medidas);
        }

        /// <summary>
        /// Muestra el cuadro de diálogo de guardado (nombre sugerido con fecha y hora), invoca
        /// EscribirCsv y notifica éxito o error de escritura.
        /// </summary>
        private void AbrirDirectorioGuardarExcel()
        {
            using SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Archivo CSV de Excel (*.csv)|*.csv|Todos los archivos (*.*)|*.*";
            saveFileDialog.Title = "Selecciona la ubicación para guardar el reporte";
            saveFileDialog.FileName = $"Reporte_GTEM_{DateTime.Now:yyyyMMdd_HHmm}.csv";

            if (saveFileDialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                EscribirCsv(saveFileDialog.FileName);

                MessageBox.Show("¡Archivo de mediciones guardado exitosamente!", "Guardado Correcto",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar el archivo: {ex.Message}", "Error de Escritura",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Escribe el CSV (UTF-8 con BOM, separador ','). Indexa las mediciones en un diccionario
        /// por (lineal, vertical, horizontal) y genera: una fila de encabezado general y, por cada
        /// posición lineal, una fila MOV_LIN (posición, hora, frecuencia), una fila con las
        /// posiciones horizontales y una fila por posición vertical con las amplitudes. Las celdas
        /// sin medición quedan vacías y se deja una línea en blanco entre bloques.
        /// </summary>
        private void EscribirCsv(string ruta)
        {
            ConfiguracionBarrido cfg = configBarrido;

            var celdas = new Dictionary<(int L, int V, int H), PuntoMedicion>();
            foreach (var p in listaMediciones)
                celdas[(p.IndiceLineal, p.IndiceVertical, p.IndiceHorizontal)] = p;

            List<int> idxL = IndicesDelEje(Posicionador.Lineal, p => p.IndiceLineal);
            List<int> idxV = IndicesDelEje(Posicionador.Vertical, p => p.IndiceVertical);
            List<int> idxH = IndicesDelEje(Posicionador.Horizontal, p => p.IndiceHorizontal);

            using var writer = new StreamWriter(ruta, false, new UTF8Encoding(true));

            var encabezado = new List<string> { "POSICION VERTICAL" };
            foreach (int h in idxH)
                encabezado.Add("AMPLITUD " + FormatoGrados(cfg.Posicion(Posicionador.Horizontal, h)));
            encabezado.Add("HORA");
            encabezado.Add("FRECUENCIA (MHz)");
            writer.WriteLine(string.Join(",", encabezado));

            for (int b = 0; b < idxL.Count; b++)
            {
                int il = idxL[b];

                PuntoMedicion primero = listaMediciones
                    .Where(p => p.IndiceLineal == il)
                    .OrderBy(p => p.NumeroPaso)
                    .FirstOrDefault();

                var filaId = new List<string> { "MOV_LIN", FormatoNum(cfg.Posicion(Posicionador.Lineal, il)) };
                for (int k = 1; k < idxH.Count; k++) filaId.Add("");
                filaId.Add(primero != null ? primero.Hora.ToString("HH:mm:ss", CultureInfo.InvariantCulture) : "");
                filaId.Add(FormatoNum(primero != null ? primero.FrecuenciaMHz : frecuenciaBarridoMHz));
                writer.WriteLine(string.Join(",", filaId));

                var sub = new List<string> { "POSICION VERTICAL" };
                foreach (int h in idxH)
                    sub.Add(FormatoGrados(cfg.Posicion(Posicionador.Horizontal, h)));
                writer.WriteLine(string.Join(",", sub));

                foreach (int iv in idxV)
                {
                    var fila = new List<string> { FormatoGrados(cfg.Posicion(Posicionador.Vertical, iv)) };
                    foreach (int ih in idxH)
                    {
                        fila.Add(celdas.TryGetValue((il, iv, ih), out PuntoMedicion punto)
                            ? FormatoAmplitud(punto.AmplitudPromedioDbm)
                            : "");
                    }
                    writer.WriteLine(string.Join(",", fila));
                }

                if (b < idxL.Count - 1) writer.WriteLine();
            }
        }

        /// <summary>
        /// Envía GTEM_REF al micro para que guarde la posición actual de los motores como nueva
        /// referencia. No se permite durante un barrido ni sin conexión.
        /// </summary>
        private void btnFijarReferencia_Click(object sender, EventArgs e)
        {
            if (barridoEnCurso)
            {
                MessageBox.Show("No puedes fijar la referencia durante un barrido.", "Barrido en curso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (PuertoCOM.IsOpen && ControlMotores.Conexion)
            {
                try
                {
                    PuertoCOM.WriteLine("GTEM_REF");
                    MessageBox.Show("Comando de fijar referencia enviado correctamente.", "Referencia Fijada",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al intentar escribir en el puerto COM: {ex.Message}", "Error de Comunicación",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("El posicionador no se encuentra conectado. Por favor, conecta el puerto COM antes de fijar la referencia.",
                    "Puerto No Disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Cancela el barrido por solicitud del usuario: si el posicionador está conectado invoca
        /// DetenerBarrido (envía GTEM_ALTO y apaga RF); si no, avisa que no hay conexión.
        /// </summary>
        private void btnCancelarBarrido_Click(object sender, EventArgs e)
        {
            if (PuertoCOM.IsOpen && ControlMotores.Conexion)
            {
                DetenerBarrido("Comando de ALTO enviado correctamente.", "BARRIDO CANCELADO",
                    MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("El posicionador no se encuentra conectado. Por favor, conecta el puerto COM.",
                    "Puerto No Disponible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Construye y envía la trama IND para mover un solo eje. Valida que no haya barrido,
        /// que exista conexión, cantidad &gt; 0, sentido seleccionado y, para el eje lineal
        /// (caso 3), un máximo de 30 cm. "caso": 1 = Horizontal, 2 = Vertical, 3 = Lineal. La trama
        /// "IND:d1,s1,d2,s2,d3,s3" usa el orden del firmware: Lineal, Horizontal, Vertical; los
        /// ejes no seleccionados se envían con distancia 0.
        /// </summary>
        private void MovIndTrama(int caso, TextBox cantidad, ComboBox sentidoBox)
        {
            if (barridoEnCurso)
            {
                MessageBox.Show("No puedes mover individualmente durante un barrido.", "Barrido en curso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!PuertoCOM.IsOpen || !ControlMotores.Conexion)
            {
                MessageBox.Show("Primero conecta el posicionador (puerto COM).", "Puerto No Disponible",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!double.TryParse(cantidad.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double mov) || mov <= 0)
            {
                MessageBox.Show("Ingresa una cantidad válida mayor a 0.", "Cantidad inválida",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (sentidoBox.SelectedItem == null)
            {
                MessageBox.Show("Selecciona el sentido de giro.", "Sentido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (caso == 3 && mov > 30)
            {
                MessageBox.Show("CANTIDAD INCORRECTA INSERTAR VALORES MENORES A 30cm", "ERROR",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            double[] dist = new double[3];
            int[] sent = new int[3];
            int pos = caso switch { 1 => 1, 2 => 2, _ => 0 };
            dist[pos] = mov;
            sent[pos] = Posicionador.SentidoDesdeTexto(sentidoBox.SelectedItem.ToString());

            string trama = string.Format(CultureInfo.InvariantCulture, "IND:{0},{1},{2},{3},{4},{5}\n",
                dist[0], sent[0], dist[1], sent[1], dist[2], sent[2]);

            try { PuertoCOM.Write(trama); }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al escribir en el puerto COM: {ex.Message}", "Error de Comunicación",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// KeyDown del campo de movimiento individual horizontal: con Enter envía el movimiento.
        /// </summary>
        private void IndHorizontalEnter(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            MovIndTrama(1, txtMovHorInd, bxHorSentido);
        }

        /// <summary>
        /// KeyDown del campo de movimiento individual vertical: con Enter envía el movimiento.
        /// </summary>
        private void IndVerticalEnter(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            MovIndTrama(2, txtMovVerInd, bxVerSentido);
        }

        /// <summary>
        /// KeyDown del campo de movimiento individual lineal: con Enter envía el movimiento.
        /// </summary>
        private void IndLinealEnter(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            MovIndTrama(3, txtMovLinInd, bxLinSentido);
        }

        /// <summary>
        /// Muestra u oculta el campo de tiempo de espera (txtSeg y su etiqueta) según el estado
        /// del CheckBox del modo por tiempo.
        /// </summary>
        private void MovTiempo_CheckStateChanged(object sender, EventArgs e)
        {
            if (MovTiempo.Checked)
            {
                txtSeg.Visible = true;
                labelSeg.Visible = true;
            }
            else
            {
                txtSeg.Visible = false;
                labelSeg.Visible = false;
            }
        }

        /// <summary>
        /// Pausa del modo por tiempo: espera segundosEspera en intervalos de hasta 200 ms
        /// (permite cancelar con rapidez) y envía GTEM_PASO_OK al micro. Si el barrido deja de
        /// ser vigente, termina sin responder; ante una excepción detiene el barrido.
        /// </summary>
        private async Task EsperarTiempoAsync(int idBarrido, int numeroPaso)
        {
            try
            {
                DateTime fin = DateTime.UtcNow.AddSeconds(segundosEspera);
                while (true)
                {
                    TimeSpan restante = fin - DateTime.UtcNow;
                    if (restante <= TimeSpan.Zero) break;
                    await Task.Delay(restante < TimeSpan.FromMilliseconds(200) ? restante : TimeSpan.FromMilliseconds(200));
                    if (!SigueVigente(idBarrido)) return;
                }
                if (!SigueVigente(idBarrido)) return;

                PuertoCOM.WriteLine("GTEM_PASO_OK");
            }
            catch (Exception ex)
            {
                if (!SigueVigente(idBarrido)) return;
                DetenerBarrido($"El barrido se detuvo en la posición #{numeroPaso}:\n{ex.Message}",
                    "Error en el barrido", MessageBoxIcon.Error);
            }
        }
    }
}