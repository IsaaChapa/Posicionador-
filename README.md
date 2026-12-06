# Control Posicionador

Sistema de control y adquisición automatizada para mediciones de patrones de radiación. Una aplicación de escritorio en **C# (Windows Forms)** coordina un **posicionador de 3 ejes** (basado en un microcontrolador ATmega/Arduino) con un **generador de señal RF** y un **analizador de espectro en radiofrecuencia** conectados por GPIB. La aplicación recorre una malla de posiciones, mide la amplitud en cada una y exporta los resultados a un archivo CSV compatible con Excel.

## Contenido

- [Características](#características)
- [Arquitectura](#arquitectura)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Requisitos](#requisitos)
- [Hardware y conexiones](#hardware-y-conexiones)
- [Instalación y uso](#instalación-y-uso)
- [Modos de barrido](#modos-de-barrido)
- [Protocolo serial](#protocolo-serial)
- [Formato del CSV](#formato-del-csv)
- [Parámetros configurables](#parámetros-configurables)
- [Seguridad](#seguridad)
- [Notas de mantenimiento](#notas-de-mantenimiento)

## Características

- Barrido automático de tres ejes: **Horizontal**, **Vertical** (grados) y **Lineal** (cm).
- Dos modos de operación: **por medición** (generador + analizador) y **por tiempo** (espera fija en cada posición, sin instrumentos).
- Control de instrumentos por **VISA/SCPI** (GPIB), con detección automática, validación de rangos y verificación de la configuración leyendo de vuelta.
- Promedio de **10 mediciones por posición** con reintentos ante lecturas inválidas.
- Handshake **sincronizado** entre PC y microcontrolador: el micro no se mueve sin autorización de la PC (`GTEM_PASO?` / `GTEM_PASO_OK`).
- Persistencia de **posición actual y referencia en EEPROM**; al terminar o cancelar, los motores regresan a la referencia.
- Parada de emergencia por **botón físico (INT0)** o por software (`GTEM_ALTO`).
- Movimiento individual de cada eje (comando `IND`) y fijado de referencia desde la interfaz.
- Detección automática del puerto COM del posicionador mediante handshake (`ID` → `CONTROL_GTEM`) y monitoreo de la conexión.
- Exportación a CSV en formato de matriz (vertical × horizontal) por cada posición lineal.

## Arquitectura

```
┌──────────────────────────┐   USB / Serial 9600    ┌───────────────────────────┐
│   Aplicación C# (PC)     │ ─────────────────────► │  ATmega328P (firmware)    │
│   Windows Forms          │ ◄───────────────────── │  - 3 drivers STEP/DIR/EN  │
│                          │                        │  - EEPROM (pos/ref)       │
│  - Lógica de barrido     │                        │  - INT0 (STOP externo)    │
│  - Validación            │                        └─────────────┬─────────────┘
│  - Exportación CSV       │                                      │
└──────────┬───────────────┘                                      ▼
           │ GPIB (VISA / SCPI)                         Motores a pasos
           ▼                                            (Lineal, Horizontal, Vertical)
┌──────────────────────────┐
│ Generador RF  +  Analizador│
│ de espectro               │
└──────────────────────────┘
```

**Flujo de un barrido en modo medición:**

1. La PC configura el generador (frecuencia, potencia) y el analizador (frecuencia central, SPAN) y enciende la salida RF.
2. La PC envía la trama `GTEM_MOV,...` con los parámetros de los tres ejes.
3. El micro lleva cada eje a su posición inicial (referencia + desplazamiento inicial).
4. Antes de cada movimiento, el micro envía `GTEM_PASO?`. La PC espera 3 s de estabilización, toma 10 mediciones, guarda el promedio y responde `GTEM_PASO_OK`.
5. Al terminar (o cancelar), los motores regresan a la referencia y el micro responde `GTEM_BAR_COMP` o `GTEM_BAR_CANC` y se reinicia.
6. La PC ofrece guardar los resultados en CSV.

La PC reproduce internamente la lógica de movimiento del firmware (`RecorridoATmega.Simular`) para saber en qué coordenada física se encuentra el equipo en cada `GTEM_PASO?`.

## Estructura del repositorio

| Archivo | Descripción |
|---|---|
| `control_gtem.ino` | Firmware del microcontrolador (ATmega328P / Arduino). Generación de pulsos, EEPROM, protocolo serial y paro de emergencia. |
| `Form1.cs` | Aplicación Windows Forms: interfaz, control GPIB, lógica de barrido y exportación CSV. |

> **Nota:** el formulario de selección de instrumentos `GPIBSelect` y el archivo de diseño (`Form1.Designer.cs`) forman parte del proyecto de Visual Studio y deben incluirse en el repositorio para compilar.

## Requisitos

### Software (PC)

- Windows con **.NET 6 o superior** (usa características de C# 9+).
- **Visual Studio 2022** (o equivalente) con la carga de trabajo de Windows Forms.
- Paquete NuGet **`Ivi.Visa`** y un runtime VISA instalado: **NI-VISA** o **Keysight IO Libraries Suite**.
- Tarjeta/adaptador **GPIB** visible en NI MAX o Keysight Connection Expert.

### Firmware

- **Arduino IDE** (o PlatformIO) para ATmega328P (p. ej. Arduino Uno/Nano).
- Librería `EEPROM` (incluida en el core de Arduino).

### Instrumentos

- Generador de señal RF y analizador de espectro con soporte **SCPI** al estilo Agilent/Keysight (comandos `:FREQ`, `:POW`, `:OUTP`, `:CALC:MARK1`, etc.).

## Hardware y conexiones

### Mapa de pines del ATmega328P

| Eje | DIR | PUL (STEP) | EN |
|---|---|---|---|
| Lineal | PB1 | PB2 | PB0 |
| Horizontal | PD6 | PD7 | PC0 |
| Vertical | PD4 | PD5 | PC1 |

- **STOP externo:** PD2 (INT0), activo por **flanco de subida**.
- **EN:** nivel alto = motor habilitado. Los motores solo se energizan mientras se mueven.
- **DIR:** sentido `1` → nivel alto, sentido `0` → nivel bajo.

### Calibración mecánica

| Eje | Resolución | Constante en firmware |
|---|---|---|
| Lineal | 998 pulsos/cm | `PULSOS_POR_CM` |
| Horizontal / Vertical | 88.5 pulsos/grado | `PULSOS_POR_GRADO` |

Cada pulso tiene 800 µs en alto y 800 µs en bajo (≈ 625 pasos/s).

### Límites de movimiento (validados en la aplicación)

| Eje | Inicio máx. | Final máx. |
|---|---|---|
| Horizontal | 180° | 360° |
| Vertical | 180° | 360° |
| Lineal | 15 cm | 15 cm |

El movimiento individual del eje lineal (`IND`) está limitado a 30 cm por comando.

## Instalación y uso

### 1. Cargar el firmware

1. Abre `control_gtem.ino` en el Arduino IDE.
2. Selecciona la placa y el puerto, y carga el programa.
3. Verifica el cableado de los drivers según el [mapa de pines](#mapa-de-pines-del-atmega328p).

### 2. Compilar la aplicación

1. Abre el proyecto en Visual Studio.
2. Restaura los paquetes NuGet (`Ivi.Visa`).
3. Compila y ejecuta.

### 3. Operación

1. **Conectar posicionador:** la aplicación prueba cada puerto COM disponible hasta recibir `CONTROL_GTEM`.
2. **Conectar instrumentos GPIB:** se listan los equipos que responden a `*IDN?`; selecciona cuál es el generador y cuál el analizador.
3. **Fijar referencia:** mueve los ejes a la posición deseada con el movimiento individual y presiona *Fijar referencia*.
4. **Configurar el barrido:** activa los ejes, define inicio, paso, final y sentido; ingresa frecuencia central, potencia y SPAN (opcional).
5. **Iniciar barrido** y, al finalizar, guarda el CSV.

### Formato de entradas numéricas

Los campos aceptan notación científica (`1e9`, `2.5e6`, `1e-3`). La potencia admite decimales negativos (`-10`). El SPAN en blanco se calcula automáticamente como el 10 % de la frecuencia central.

## Modos de barrido

| Modo | Instrumentos GPIB | Comportamiento |
|---|---|---|
| **Por medición** | Requeridos | En cada posición: estabilización (3 s) + 10 mediciones (cada 500 ms) + promedio. Genera CSV. |
| **Por tiempo** | No requeridos | En cada posición espera los segundos indicados y continúa. No genera CSV. |

### Parámetros de medición (constantes en `Form1.cs`)

| Constante | Valor | Descripción |
|---|---|---|
| `TiempoEstabilizacionMs` | 3000 | Espera antes de medir en cada posición. |
| `MedicionesPorPosicion` | 10 | Mediciones que se promedian. |
| `IntervaloEntreMedicionesMs` | 500 | Pausa entre mediciones. |
| `ReintentosPorMedicion` | 2 | Reintentos ante lectura inválida o error. |

Se descartan lecturas `NaN`, infinitas o con magnitud ≥ 1e30 (el valor SCPI `9.91E37` indica "sin dato").

## Protocolo serial

Comunicación a **9600 baudios**, tramas de texto terminadas en `\n`.

### PC → Microcontrolador

| Comando | Descripción | Respuesta |
|---|---|---|
| `ID` | Handshake de conexión. Fija la posición actual como referencia. | `CONTROL_GTEM` |
| `GTEM_REF` | Guarda la posición actual como referencia. | `GTEM_REF_OK` |
| `GTEM_MOV,<15 campos>` | Inicia un barrido (ver formato abajo). | `GTEM_PASO?` … `GTEM_BAR_COMP` / `GTEM_BAR_CANC` |
| `IND:d1,s1,d2,s2,d3,s3` | Movimiento individual (orden: Lineal, Horizontal, Vertical). | `IND_OK` |
| `STARTPOS` | Define la referencia y reinicia el micro. | `STARTPOSDEF` |
| `GTEM_PASO_OK` | Autoriza el siguiente movimiento. | — |
| `GTEM_ALTO` / `STOP` | Detiene el barrido (o reinicia el micro en reposo). | `GTEM_BAR_CANC` |

### Microcontrolador → PC

| Mensaje | Significado |
|---|---|
| `GTEM_PASO?` | Solicita permiso para moverse (la PC mide o espera). |
| `GTEM_BAR_COMP` | Barrido completado. |
| `GTEM_BAR_CANC` | Barrido cancelado (por software o por STOP físico). |
| `ERROR: Trama ... incompleta` | La trama recibida no tiene todos los campos. |

### Formato de `GTEM_MOV`

```
GTEM_MOV,<H>,<V>,<L>
```

Cada eje aporta 5 campos, en orden **Horizontal, Vertical, Lineal**:

```
habilitado, sentido, cantidad_de_pasos, inicio, paso
```

- `habilitado`: `1` activo, `0` inactivo.
- `sentido`: `1` = Antihorario/Izquierda, `0` = el otro sentido.
- `cantidad_de_pasos`: `round((final − inicio) / paso)`.
- `inicio` y `paso`: en grados (H, V) o cm (L).

Ejemplo (solo horizontal, 0°→90° en pasos de 10°):

```
GTEM_MOV,1,0,9,0,10,0,0,0,0,0,0,0,0,0,0
```

### Orden del barrido

Bucles anidados **Lineal → Vertical → Horizontal**. Al terminar cada fila, el horizontal regresa a su inicio sin pedir permiso. Al finalizar, todos los ejes regresan a la referencia (movimiento no interrumpible) y el micro se reinicia mediante el watchdog.

## Formato del CSV

Para cada posición lineal se genera un bloque:

```
POSICION VERTICAL, AMPLITUD h1°, AMPLITUD h2°, ..., HORA, FRECUENCIA (MHz)   <- encabezado general (1 vez)

MOV_LIN, <pos lineal>, (vacíos), <hora>, <frecuencia>
POSICION VERTICAL, h1°, h2°, ..., hN°
v1°, A(v1,h1), A(v1,h2), ..., A(v1,hN)
v2°, A(v2,h1), ...
...
(línea vacía entre bloques)
```

- Las amplitudes son el **promedio en dBm** de las 10 mediciones.
- Las celdas sin medición quedan **vacías** (nunca se rellenan con ceros).
- Codificación UTF-8 con BOM, separador `,` y punto decimal.

## Parámetros configurables

### Firmware (`control_gtem.ino`)

| Macro | Valor por defecto | Descripción |
|---|---|---|
| `MEDIR_POSICION_FINAL` | `0` | `1` solicita una última medición tras el último movimiento. |
| `REGRESAR_VERTICAL` | `0` | `1` hace que el vertical regrese a su inicio tras cada paso lineal. |
| `PULSOS_POR_CM` / `PULSOS_POR_GRADO` | `998.0` / `88.5` | Calibración mecánica. |

### Aplicación (`RecorridoATmega`)

`RegresarVertical` y `MedirPosicionFinal` **deben coincidir** con los macros del firmware; de lo contrario el plan de coordenadas no corresponderá con el recorrido real y la aplicación mostrará una advertencia o detendrá el barrido.

## Seguridad

- La salida RF se **apaga** al cancelar, al perder la conexión, ante errores y al cerrar la aplicación.
- La salida RF solo se enciende cuando generador y analizador quedaron configurados y verificados.
- El regreso a la referencia no es interrumpible para evitar dejar el mecanismo en una posición indefinida.
- Si el micro solicita más mediciones de las previstas en el plan, el barrido se detiene en lugar de asumir una coordenada.
- Un `STOP` físico en PD2 aborta el barrido en curso.

## Notas de mantenimiento

- Si cambias la secuencia de movimiento del firmware, **solo debes ajustar `RecorridoATmega.Simular()`** en la aplicación.
- Las posiciones se guardan en la EEPROM (direcciones 30–80, marca de validez en la 100). En el primer arranque se inicializan en cero.
- El micro se reinicia al terminar cada comando de movimiento; la aplicación debe esperar a que el puerto vuelva a responder si se reabre la conexión.
- Al abrir el puerto serie, el Arduino se reinicia; por eso la detección espera 1.5 s antes de enviar `ID`.
