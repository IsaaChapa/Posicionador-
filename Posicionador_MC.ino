#include <avr/io.h>
#include <avr/wdt.h>
#include <avr/interrupt.h>
#include <util/delay.h>
#include <EEPROM.h>

#define EEPROM_ADDR_POS_LIN    30
#define EEPROM_ADDR_POS_HORIZ  40
#define EEPROM_ADDR_POS_VERT   50
#define EEPROM_ADDR_REF_LIN    60
#define EEPROM_ADDR_REF_HORIZ  70
#define EEPROM_ADDR_REF_VERT   80
#define EEPROM_ADDR_MARCA      100
#define EEPROM_MARCA_VALIDA    0xA5

#define PULSOS_POR_CM      998.0f
#define PULSOS_POR_GRADO   88.5f

#define MEDIR_POSICION_FINAL 0
#define REGRESAR_VERTICAL 0

volatile bool stopPresionado = false;
volatile bool ignorarStop    = false;
bool posMedida = false;
String lineaRx = "";

struct Eje {
  bool hab;
  int  sentido;
  long cant;
  long pulsosInicio;
  long pulsosPaso;
};

bool leerLinea(String &out);
bool revisarSTOP();
bool esperarPermiso();
bool pedirPermisoSiHaceFalta();
void forzarReinicioSistema();

void manejarGTEM_MOV(String datos);
void manejarIND(String datos);
void manejarSTARTPOS();
void fijarReferenciaEnPosicionActual();

void cargarEje(String t[], int base, float pulsosPorUnidad, Eje &e);
void secuenciaLineal(const Eje &e, long &posActual);
void secuenciaHorizontal(const Eje &e, long &posActual);
void secuenciaVertical(const Eje &e, long &posActual);

int  splitTokens(String datos, String tokens[], int maxTokens);
long eepromLeerLong(int addr);
void eepromEscribirLong(int addr, long valor);
void inicializarEEPROMSiEsNecesario();

inline void setNivelPin(volatile uint8_t &puerto, uint8_t bit, bool alto);
long generarPulsos(volatile uint8_t &puertoPulso, uint8_t bitPulso, long cantidad);
void homingMotor(volatile uint8_t &puertoPul, uint8_t bitPul,
                 volatile uint8_t &puertoDir, uint8_t bitDir,
                 volatile uint8_t &puertoEn,  uint8_t bitEn,
                 long &posActual, long posObjetivo);

/*
 * setup()
 * Configura los registros DDRx para definir pines de salida (STEP/DIR/EN de los
 * tres drivers) y PD2 como entrada. Deja los drivers deshabilitados (EN en bajo),
 * configura INT0 por flanco de subida (EICRA: ISC01=1, ISC00=1) y lo habilita
 * en EIMSK. Inicia el UART a 9600 bps, reserva memoria para el buffer de
 * recepción, valida la EEPROM y habilita interrupciones globales.
 */
void setup() {
  wdt_disable();

  DDRB |= (1 << PB0) | (1 << PB1) | (1 << PB2);

  DDRD |= (1 << PD4) | (1 << PD5) | (1 << PD6) | (1 << PD7);
  DDRD &= ~(1 << PD2);

  DDRC |= (1 << PC0) | (1 << PC1);

  PORTB &= ~(1 << PB0);
  PORTC &= ~((1 << PC0) | (1 << PC1));

  EICRA |= (1 << ISC01) | (1 << ISC00);
  EIMSK |= (1 << INT0);

  Serial.begin(9600);
  lineaRx.reserve(160);
  inicializarEEPROMSiEsNecesario();
  sei();
}

/*
 * loop()
 * Despachador de comandos. Consulta de forma no bloqueante si hay una línea
 * completa en el UART y la compara contra el protocolo: ID, GTEM_REF,
 * GTEM_MOV,<datos>, IND:<datos>, STARTPOS y STOP. Los mensajes de handshake
 * (GTEM_ALTO / GTEM_PASO_OK) recibidos sin barrido activo se descartan.
 */
void loop() {
  String cmd;
  if (!leerLinea(cmd)) return;

  if (cmd == "ID") {
    fijarReferenciaEnPosicionActual();
    Serial.println(F("CONTROL_GTEM"));
  }
  else if (cmd == "GTEM_REF") {
    fijarReferenciaEnPosicionActual();
    Serial.println(F("GTEM_REF_OK"));
  }
  else if (cmd.startsWith("GTEM_MOV,")) {
    manejarGTEM_MOV(cmd.substring(9));
  }
  else if (cmd.startsWith("IND:")) {
    manejarIND(cmd.substring(4));
  }
  else if (cmd == "STARTPOS") {
    manejarSTARTPOS();
  }
  else if (cmd == "STOP") {
    forzarReinicioSistema();
  }
}

/*
 * manejarGTEM_MOV(datos)
 * Ejecuta un barrido completo de tres ejes. Recibe 15 campos CSV (5 por eje, en
 * orden Horizontal, Vertical, Lineal: habilitado, sentido, cantidad, inicio, paso).
 * Fases:
 *  1) Lee posición y referencia de la EEPROM y lleva cada eje a
 *     referencia ± desplazamiento inicial (ejes inactivos van a su referencia).
 *  2) Barrido anidado lineal -> vertical -> horizontal. Cada movimiento pide
 *     permiso a la PC (handshake GTEM_PASO?/GTEM_PASO_OK) mediante
 *     pedirPermisoSiHaceFalta(). Al terminar cada fila el horizontal regresa a
 *     su punto de inicio de fila. Opcionalmente el vertical también regresa
 *     (REGRESAR_VERTICAL) y se mide la posición final (MEDIR_POSICION_FINAL).
 *  3) Regreso a la referencia con ignorarStop activo (no interrumpible), usando
 *     la posición acumulada real en pulsos. Persiste posiciones en EEPROM,
 *     redefine la referencia, reporta GTEM_BAR_COMP o GTEM_BAR_CANC y reinicia
 *     el micro mediante el watchdog.
 */
void manejarGTEM_MOV(String datos) {
  stopPresionado = false;
  ignorarStop = false;
  posMedida = false;

  String t[15];
  int n = splitTokens(datos, t, 15);
  if (n < 15) {
    Serial.println(F("ERROR: Trama GTEM_MOV incompleta"));
    return;
  }

  Eje H, V, L;
  cargarEje(t, 0,  PULSOS_POR_GRADO, H);
  cargarEje(t, 5,  PULSOS_POR_GRADO, V);
  cargarEje(t, 10, PULSOS_POR_CM,    L);

  long posLin   = eepromLeerLong(EEPROM_ADDR_POS_LIN);
  long posHoriz = eepromLeerLong(EEPROM_ADDR_POS_HORIZ);
  long posVert  = eepromLeerLong(EEPROM_ADDR_POS_VERT);
  long refLin   = eepromLeerLong(EEPROM_ADDR_REF_LIN);
  long refHoriz = eepromLeerLong(EEPROM_ADDR_REF_HORIZ);
  long refVert  = eepromLeerLong(EEPROM_ADDR_REF_VERT);

  long objLin   = refLin   + (L.hab ? ((L.sentido == 1) ? L.pulsosInicio : -L.pulsosInicio) : 0);
  long objHoriz = refHoriz + (H.hab ? ((H.sentido == 1) ? H.pulsosInicio : -H.pulsosInicio) : 0);
  long objVert  = refVert  + (V.hab ? ((V.sentido == 1) ? V.pulsosInicio : -V.pulsosInicio) : 0);

  homingMotor(PORTB, PB2, PORTB, PB1, PORTB, PB0, posLin,   objLin);
  homingMotor(PORTD, PD7, PORTD, PD6, PORTC, PC0, posHoriz, objHoriz);
  homingMotor(PORTD, PD5, PORTD, PD4, PORTC, PC1, posVert,  objVert);

  for (long l = 0; l < L.cant && !stopPresionado; l++) {

    secuenciaLineal(L, posLin);
    if (stopPresionado) break;

    long vertInicioCiclo = posVert;

    for (long v = 0; v < V.cant && !stopPresionado; v++) {

      long horizInicioFila = posHoriz;

      for (long h = 0; h < H.cant && !stopPresionado; h++) {
        secuenciaHorizontal(H, posHoriz);
      }
      if (stopPresionado) break;

      if (H.hab) {
        homingMotor(PORTD, PD7, PORTD, PD6, PORTC, PC0, posHoriz, horizInicioFila);
        if (stopPresionado) break;
        posMedida = true;
      }

      secuenciaVertical(V, posVert);
    }
    if (stopPresionado) break;

#if REGRESAR_VERTICAL
    if (V.hab) {
      homingMotor(PORTD, PD5, PORTD, PD4, PORTC, PC1, posVert, vertInicioCiclo);
      if (stopPresionado) break;
      posMedida = true;
    }
#endif
  }

#if MEDIR_POSICION_FINAL
  if (!stopPresionado) pedirPermisoSiHaceFalta();
#endif

  bool abortado = stopPresionado;

  delay(1000);
  stopPresionado = false;
  ignorarStop = true;

  homingMotor(PORTB, PB2, PORTB, PB1, PORTB, PB0, posLin,   refLin);
  homingMotor(PORTD, PD7, PORTD, PD6, PORTC, PC0, posHoriz, refHoriz);
  homingMotor(PORTD, PD5, PORTD, PD4, PORTC, PC1, posVert,  refVert);

  ignorarStop = false;

  eepromEscribirLong(EEPROM_ADDR_POS_LIN,   posLin);
  eepromEscribirLong(EEPROM_ADDR_POS_HORIZ, posHoriz);
  eepromEscribirLong(EEPROM_ADDR_POS_VERT,  posVert);

  fijarReferenciaEnPosicionActual();

  if (abortado) Serial.println(F("GTEM_BAR_CANC"));
  else          Serial.println(F("GTEM_BAR_COMP"));

  forzarReinicioSistema();
}

/*
 * cargarEje(t, base, pulsosPorUnidad, e)
 * Decodifica 5 tokens consecutivos (desde "base") a la estructura Eje y convierte
 * las magnitudes físicas a pulsos: pulsos = valor * pulsosPorUnidad + 0.5
 * (redondeo al entero más cercano). La cantidad de iteraciones se redondea y se
 * limita a un mínimo de 1. Si el eje está deshabilitado, inicio y paso quedan en 0.
 */
void cargarEje(String t[], int base, float pulsosPorUnidad, Eje &e) {
  e.hab     = t[base].toInt() != 0;
  e.sentido = t[base + 1].toInt();
  long cant = (long)(t[base + 2].toFloat() + 0.5f);

  e.pulsosInicio = e.hab ? (long)(t[base + 3].toFloat() * pulsosPorUnidad + 0.5f) : 0;
  e.pulsosPaso   = (e.hab && cant > 0) ? (long)(t[base + 4].toFloat() * pulsosPorUnidad + 0.5f) : 0;

  e.cant = (cant < 1) ? 1 : cant;
}

/*
 * manejarIND(datos)
 * Movimiento individual de una sola pasada. Trama: DIST1,SENT1,DIST2,SENT2,DIST3,SENT3
 * (ejes lineal, horizontal y vertical). Para cada distancia distinta de cero:
 * fija DIR, espera 50 us (tiempo de setup del driver), habilita EN, genera los
 * pulsos, deshabilita EN y actualiza la posición con los pulsos realmente
 * emitidos. Guarda las posiciones en EEPROM, responde IND_OK y reinicia el micro.
 */
void manejarIND(String datos) {
  stopPresionado = false;
  ignorarStop = false;

  String tokens[6];
  int n = splitTokens(datos, tokens, 6);
  if (n < 6) {
    Serial.println(F("ERROR: Trama IND incompleta"));
    return;
  }

  float distancia1 = tokens[0].toFloat();
  int   sentido1   = tokens[1].toInt();
  float distancia2 = tokens[2].toFloat();
  int   sentido2   = tokens[3].toInt();
  float distancia3 = tokens[4].toFloat();
  int   sentido3   = tokens[5].toInt();

  long posLin   = eepromLeerLong(EEPROM_ADDR_POS_LIN);
  long posHoriz = eepromLeerLong(EEPROM_ADDR_POS_HORIZ);
  long posVert  = eepromLeerLong(EEPROM_ADDR_POS_VERT);

  if (distancia1 != 0.0) {
    long pulsos = (long)((distancia1) * 998.0);
    setNivelPin(PORTB, PB1, sentido1 == 1);
    _delay_us(50);
    setNivelPin(PORTB, PB0, true);
    long hechos = generarPulsos(PORTB, PB2, pulsos);
    setNivelPin(PORTB, PB0, false);
    posLin += (sentido1 == 1) ? hechos : -hechos;
  }

  if (distancia2 != 0.0) {
    long pulsos = (long)(distancia2 * 88.5);
    setNivelPin(PORTD, PD6, sentido2 == 1);
    _delay_us(50);
    setNivelPin(PORTC, PC0, true);
    long hechos = generarPulsos(PORTD, PD7, pulsos);
    setNivelPin(PORTC, PC0, false);
    posHoriz += (sentido2 == 1) ? hechos : -hechos;
  }

  if (distancia3 != 0.0) {
    long pulsos = (long)(distancia3 * 88.5);
    setNivelPin(PORTD, PD4, sentido3 == 1);
    _delay_us(50);
    setNivelPin(PORTC, PC1, true);
    long hechos = generarPulsos(PORTD, PD5, pulsos);
    setNivelPin(PORTC, PC1, false);
    posVert += (sentido3 == 1) ? hechos : -hechos;
  }

  eepromEscribirLong(EEPROM_ADDR_POS_LIN,   posLin);
  eepromEscribirLong(EEPROM_ADDR_POS_HORIZ, posHoriz);
  eepromEscribirLong(EEPROM_ADDR_POS_VERT,  posVert);

  Serial.println(F("IND_OK"));
  forzarReinicioSistema();
}

/*
 * manejarSTARTPOS()
 * Define la posición actual como referencia, confirma con STARTPOSDEF y reinicia
 * el micro vía watchdog.
 */
void manejarSTARTPOS() {
  fijarReferenciaEnPosicionActual();
  Serial.println(F("STARTPOSDEF"));
  forzarReinicioSistema();
}

/*
 * fijarReferenciaEnPosicionActual()
 * Copia en EEPROM las posiciones actuales (POS_*) a las direcciones de referencia
 * (REF_*) de los tres ejes. Es el "cero" relativo al que regresan los barridos.
 */
void fijarReferenciaEnPosicionActual() {
  eepromEscribirLong(EEPROM_ADDR_REF_LIN,   eepromLeerLong(EEPROM_ADDR_POS_LIN));
  eepromEscribirLong(EEPROM_ADDR_REF_HORIZ, eepromLeerLong(EEPROM_ADDR_POS_HORIZ));
  eepromEscribirLong(EEPROM_ADDR_REF_VERT,  eepromLeerLong(EEPROM_ADDR_POS_VERT));
}

/*
 * secuenciaLineal(e, posActual)
 * Ejecuta un paso del eje lineal (STEP=PB2, DIR=PB1, EN=PB0): retorna si el eje
 * está inactivo, solicita permiso a la PC, fija DIR (+50 us de setup), habilita
 * el driver, emite e.pulsosPaso pulsos, deshabilita y suma/resta a posActual los
 * pulsos realmente generados. Si hubo movimiento invalida la bandera posMedida.
 */
void secuenciaLineal(const Eje &e, long &posActual) {
  if (!e.hab) return;
  if (!pedirPermisoSiHaceFalta()) return;

  setNivelPin(PORTB, PB1, e.sentido == 1);
  _delay_us(50);

  setNivelPin(PORTB, PB0, true);
  long hechos = generarPulsos(PORTB, PB2, e.pulsosPaso);
  setNivelPin(PORTB, PB0, false);

  posActual += (e.sentido == 1) ? hechos : -hechos;
  if (hechos > 0) posMedida = false;
}

/*
 * secuenciaHorizontal(e, posActual)
 * Igual que secuenciaLineal() pero para el eje horizontal
 * (STEP=PD7, DIR=PD6, EN=PC0).
 */
void secuenciaHorizontal(const Eje &e, long &posActual) {
  if (!e.hab) return;
  if (!pedirPermisoSiHaceFalta()) return;

  setNivelPin(PORTD, PD6, e.sentido == 1);
  _delay_us(50);

  setNivelPin(PORTC, PC0, true);
  long hechos = generarPulsos(PORTD, PD7, e.pulsosPaso);
  setNivelPin(PORTC, PC0, false);

  posActual += (e.sentido == 1) ? hechos : -hechos;
  if (hechos > 0) posMedida = false;
}

/*
 * secuenciaVertical(e, posActual)
 * Igual que secuenciaLineal() pero para el eje vertical
 * (STEP=PD5, DIR=PD4, EN=PC1).
 */
void secuenciaVertical(const Eje &e, long &posActual) {
  if (!e.hab) return;
  if (!pedirPermisoSiHaceFalta()) return;

  setNivelPin(PORTD, PD4, e.sentido == 1);
  _delay_us(50);

  setNivelPin(PORTC, PC1, true);
  long hechos = generarPulsos(PORTD, PD5, e.pulsosPaso);
  setNivelPin(PORTC, PC1, false);

  posActual += (e.sentido == 1) ? hechos : -hechos;
  if (hechos > 0) posMedida = false;
}

/*
 * esperarPermiso()
 * Handshake bloqueante con la PC: envía GTEM_PASO? y espera una línea.
 * Retorna true con GTEM_PASO_OK. Retorna false (y activa stopPresionado) si llega
 * GTEM_ALTO o STOP, o si la ISR de INT0 activó el paro externo.
 */
bool esperarPermiso() {
  Serial.println(F("GTEM_PASO?"));

  while (true) {
    if (stopPresionado) return false;

    String linea;
    if (leerLinea(linea)) {
      if (linea == "GTEM_PASO_OK") return true;
      if (linea == "GTEM_ALTO" || linea == "STOP") {
        stopPresionado = true;
        return false;
      }
    }
  }
}

/*
 * pedirPermisoSiHaceFalta()
 * Envoltorio de esperarPermiso() con memoización: si posMedida es true (la
 * posición actual ya fue reportada/medida) retorna true sin consultar a la PC;
 * de lo contrario solicita permiso y, si se concede, marca posMedida = true.
 */
bool pedirPermisoSiHaceFalta() {
  if (posMedida) return true;
  if (!esperarPermiso()) return false;
  posMedida = true;
  return true;
}

/*
 * leerLinea(out)
 * Lector serial no bloqueante. Vacía el buffer del UART acumulando caracteres en
 * lineaRx (se ignora '\r', tope de 150 caracteres). Al recibir '\n' copia la
 * línea a "out", elimina espacios con trim(), limpia el buffer y retorna true.
 * Retorna false si la línea aún no está completa.
 */
bool leerLinea(String &out) {
  while (Serial.available() > 0) {
    char c = (char)Serial.read();
    if (c == '\n') {
      out = lineaRx;
      lineaRx = "";
      out.trim();
      return true;
    }
    if (c != '\r' && lineaRx.length() < 150) lineaRx += c;
  }
  return false;
}

/*
 * setNivelPin(puerto, bit, alto)
 * Escritura directa sobre un registro PORTx: pone el bit en 1 (OR) o en 0
 * (AND con máscara invertida). Más rápido que digitalWrite().
 */
inline void setNivelPin(volatile uint8_t &puerto, uint8_t bit, bool alto) {
  if (alto) puerto |= (1 << bit);
  else      puerto &= ~(1 << bit);
}

/*
 * generarPulsos(puertoPulso, bitPulso, cantidad)
 * Genera "cantidad" pulsos STEP con ciclo de trabajo del 50 % (800 us en alto y
 * 800 us en bajo, ~625 pasos/s). En cada iteración llama a revisarSTOP() y sale
 * si stopPresionado está activo. Retorna los pulsos efectivamente emitidos, lo
 * que permite mantener la posición exacta tras un aborto.
 */
long generarPulsos(volatile uint8_t &puertoPulso, uint8_t bitPulso, long cantidad) {
  long hechos = 0;
  for (long i = 0; i < cantidad; i++) {
    revisarSTOP();
    if (stopPresionado) break;
    puertoPulso |= (1 << bitPulso);
    _delay_us(800);
    puertoPulso &= ~(1 << bitPulso);
    _delay_us(800);
    hechos++;
  }
  return hechos;
}

/*
 * homingMotor(...)
 * Desplaza un motor desde posActual hasta posObjetivo (ambos en pulsos). Calcula
 * delta = objetivo - actual; si es 0 o hay paro activo retorna. Fija DIR según el
 * signo del delta (+50 us de setup), habilita EN, emite |delta| pulsos y
 * deshabilita EN. Actualiza posActual con los pulsos realmente generados. Los
 * registros PUL/DIR/EN se pasan por referencia para reutilizar la función en
 * los tres ejes.
 */
void homingMotor(volatile uint8_t &puertoPul, uint8_t bitPul,
                 volatile uint8_t &puertoDir, uint8_t bitDir,
                 volatile uint8_t &puertoEn,  uint8_t bitEn,
                 long &posActual, long posObjetivo) {
  long delta = posObjetivo - posActual;
  if (delta == 0 || stopPresionado) return;

  bool sentidoPositivo = (delta > 0);
  setNivelPin(puertoDir, bitDir, sentidoPositivo);
  _delay_us(50);

  setNivelPin(puertoEn, bitEn, true);
  long hechos = generarPulsos(puertoPul, bitPul, labs(delta));
  setNivelPin(puertoEn, bitEn, false);

  posActual += sentidoPositivo ? hechos : -hechos;
}

/*
 * splitTokens(datos, tokens, maxTokens)
 * Divide una cadena separada por comas en un arreglo de String, con un máximo de
 * maxTokens elementos. Retorna el número de tokens obtenidos.
 */
int splitTokens(String datos, String tokens[], int maxTokens) {
  int count = 0;
  int start = 0;
  while (count < maxTokens) {
    int idx = datos.indexOf(',', start);
    if (idx == -1) {
      tokens[count++] = datos.substring(start);
      break;
    }
    tokens[count++] = datos.substring(start, idx);
    start = idx + 1;
  }
  return count;
}

/*
 * eepromLeerLong(addr)
 * Lee un entero de 32 bits (4 bytes) desde la EEPROM a partir de "addr".
 */
long eepromLeerLong(int addr) {
  long valor;
  EEPROM.get(addr, valor);
  return valor;
}

/*
 * eepromEscribirLong(addr, valor)
 * Escribe un entero de 32 bits en la EEPROM desde "addr". EEPROM.put() solo
 * reescribe los bytes que cambian, lo que reduce el desgaste de las celdas.
 */
void eepromEscribirLong(int addr, long valor) {
  EEPROM.put(addr, valor);
}

/*
 * inicializarEEPROMSiEsNecesario()
 * Si la marca de validez (0xA5) no está en EEPROM_ADDR_MARCA, es el primer
 * arranque: pone en 0 posiciones y referencias de los tres ejes y escribe la marca.
 */
void inicializarEEPROMSiEsNecesario() {
  if (EEPROM.read(EEPROM_ADDR_MARCA) != EEPROM_MARCA_VALIDA) {
    eepromEscribirLong(EEPROM_ADDR_POS_LIN, 0);
    eepromEscribirLong(EEPROM_ADDR_POS_HORIZ, 0);
    eepromEscribirLong(EEPROM_ADDR_POS_VERT, 0);
    eepromEscribirLong(EEPROM_ADDR_REF_LIN, 0);
    eepromEscribirLong(EEPROM_ADDR_REF_HORIZ, 0);
    eepromEscribirLong(EEPROM_ADDR_REF_VERT, 0);
    EEPROM.write(EEPROM_ADDR_MARCA, EEPROM_MARCA_VALIDA);
  }
}

/*
 * revisarSTOP()
 * Sondea el UART sin bloquear. Si llega GTEM_ALTO o STOP y ignorarStop es false,
 * activa stopPresionado y retorna true. Con ignorarStop activo (regreso a
 * referencia) consume la línea pero no aborta.
 */
bool revisarSTOP() {
  String linea;
  if (leerLinea(linea)) {
    if (linea == "GTEM_ALTO" || linea == "STOP") {
      if (!ignorarStop) {
        stopPresionado = true;
        return true;
      }
    }
  }
  return false;
}

/*
 * ISR(INT0_vect)
 * Rutina de interrupción del paro externo en PD2 (flanco de subida). Activa
 * stopPresionado salvo que ignorarStop esté habilitado.
 */
ISR(INT0_vect) {
  if (!ignorarStop) stopPresionado = true;
}

/*
 * forzarReinicioSistema()
 * Reinicio por software: limpia stopPresionado, espera a que termine la
 * transmisión serial pendiente (Serial.flush) y habilita el watchdog con timeout
 * de 15 ms sin reiniciarlo, de modo que el micro se resetea al expirar.
 */
void forzarReinicioSistema() {
  stopPresionado = false;
  Serial.flush();
  wdt_enable(WDTO_15MS);
  while (1) {};
}