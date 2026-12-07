# Nito-Aseo

## ⬇️ Descargar Nito-Aseo (para usarla)

**[Descargar el instalador (NitoAseo-Setup-1.0.0-beta.1.exe)](https://github.com/Nito-soft/Nito-Aseo/releases/download/v1.0.0-beta.1/NitoAseo-Setup-1.0.0-beta.1.exe)**: ábrelo y sigue los pasos.
Todas las versiones están en [Releases](https://github.com/Nito-soft/Nito-Aseo/releases/latest).

> No descargues el botón verde «Code › Download ZIP»: eso es el código fuente para programadores, no la app.
> Si Windows muestra «Windows protegió tu PC», pulsa «Más información» › «Ejecutar de todas formas».
> Necesitas Windows 10 (1809 o posterior) u 11, de 64 bits.


- **Paso 1:** base del proyecto, temas y tutorial.
- **Paso 2:** módulo «Programas» (leer, clasificar y desinstalar). Ver la sección [Paso 2](#paso-2-módulo-programas).
- **Paso 3:** modo de explicación Tranquilo / Técnico. Ver la sección [Paso 3](#paso-3-modo-de-explicación-tranquilo--técnico).
- **Paso 4:** vigilante preventivo de Descargas. Ver la sección [Paso 4](#paso-4-vigilante-preventivo-de-descargas).
- **Paso 5:** mini-chat de ayuda local. Ver la sección [Paso 5](#paso-5-mini-chat-de-ayuda-local).
- **Temporales:** limpieza de archivos temporales bajo demanda. Ver la sección [Temporales](#limpieza-de-archivos-temporales).
- **Tipografía cómoda:** lectura a 15 px, Chakra Petch en títulos, selector Normal / Grande. Ver la sección [Tipografía y lectura cómoda](#tipografía-y-lectura-cómoda). (Sustituye a la antigua «Interfaz grande».)


## ▶ Dónde está el programa

**`Programa\NitoAseo.exe`**: haz doble clic ahí para abrir Nito-Aseo. Es un solo archivo. Al lado va la licencia de la fuente Chakra Petch.

- Necesita el **.NET 9 Desktop Runtime**, que ya está instalado en este PC.
- Para volver a generarlo después de cambiar el código, ejecuta esto desde esta carpeta:
  ```
  dotnet publish src\NitoAseo\NitoAseo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o Programa
  ```
  Después puedes borrar `src\NitoAseo\bin` y `src\NitoAseo\obj`: son restos de compilación.
- Qué contiene la carpeta:
  - `Programa\`: la app lista para usar;
  - `src\`: el código fuente;
  - `Nito-Aseo.sln`: para abrir el proyecto en Visual Studio;
  - `NITO-ASEO.png`: el logo original;
  - `README.md`: este documento.
- Nota: como `Programa\` está dentro de la carpeta del proyecto, la auto-desinstalación desde aquí solo borra los ajustes y nunca el código. Es una protección a propósito.

> **Un solo .exe:** el programa es siempre `Programa\NitoAseo.exe`. Las compilaciones intermedias van a la carpeta oculta `.build` (lo configura `Directory.Build.props`), así que no aparecen otros `NitoAseo.exe` en `src`.

## Paso 1: base del proyecto

Aplicación de escritorio WPF (.NET 10, Windows 10/11) de limpieza ligera. Este paso deja lista la estructura, la ventana principal, los temas y el tutorial. El lector del registro y el vigilante de descargas **no** están implementados: solo sus contratos.

## Cómo abrirlo y ejecutarlo

1. Instala el **SDK de .NET 10** (o usa Visual Studio 2022/2026 con la carga de trabajo "Desarrollo de escritorio de .NET").
2. Abre `Nito-Aseo.sln` en Visual Studio y pulsa F5, o desde una terminal en esta carpeta:
   ```
   dotnet run --project src/NitoAseo
   ```
3. Para publicar la versión para compartir (exe autocontenido + instalador + zip): `.\Publicar-beta.ps1`
   (ver «Lanzamiento beta» al final).
4. Para volver a ver el tutorial "de primera vez", borra `%LOCALAPPDATA%\Nito-Aseo\settings.json` (o usa el botón **Repetir tutorial**).

## Estructura

```
Nito-Aseo/
├─ Nito-Aseo.sln
└─ src/NitoAseo/
   ├─ NitoAseo.csproj          Ajustes de compilación de bajo consumo
   ├─ app.manifest             DPI por monitor, sin pedir administrador
   ├─ App.xaml / App.xaml.cs   Raíz de composición: crea y conecta todo
   ├─ Core/                    Infraestructura sin lógica de negocio
   │  ├─ Mvvm/                 ObservableObject, RelayCommand
   │  ├─ Settings/             AppSettings + JsonSettingsService
   │  ├─ Theming/              ThemeService, detector, watcher, barra de título
   │  └─ Modules/              IAppModule, PlannedModule, ModuleHost
   ├─ Features/                Funcionalidades
   │  ├─ Registry/             IRegistryScanner (solo contrato, Paso 2)
   │  ├─ Downloads/            IDownloadsWatcher (solo contrato, Paso 2)
   │  └─ Tutorial/             Pasos y TutorialViewModel
   ├─ ViewModels/              MainViewModel
   ├─ Views/                   MainWindow, controles y convertidores
   └─ Themes/                  Colors.Light, Colors.Dark, Controls
```

La regla de dependencias es simple: `Views → ViewModels → Features/Core`. Nada en `Core` conoce las vistas.

## Paso a paso: qué hace cada pieza

### 1. Arranque (`App.xaml.cs`)
No hay contenedor de inyección de dependencias: los servicios se crean "a mano" en `OnStartup`, en este orden:
1. Lee los ajustes (un JSON pequeño).
2. Aplica el tema **antes** de crear la ventana, para que no parpadee de claro a oscuro.
3. Registra los módulos (Inicio, Registro, Descargas).
4. Crea el tutorial y, si es la primera vez, lo lanza cuando la ventana ya se ha dibujado (`ContentRendered`).
5. Muestra la ventana. Al cerrar, `ModuleHost` libera todos los módulos.

### 2. Identidad y estética (`Themes/`, `Views/Controls/NitoLogo.xaml`)
- **Logo:** tres flechas curvas (verde, azul, amarillo) giradas 120° entre sí alrededor de una espiral de cobre, con un anillo fino color tierra. Es 100 % vectorial (XAML), así que no carga imágenes y escala sin perder nitidez.
- **Paleta de reciclaje:** verde `#2E9457`, azul `#2373B3`, amarillo `#D9A21F`, cobre `#B0682E`, tierra `#7A5C3E` (versiones más luminosas en oscuro).
- **Y2K técnico:** bordes de 1 px en todo, esquinas rectas, etiquetas en Consolas mayúsculas, una línea de brillo de 1 px arriba de los botones (bisel barato), foco de teclado con rectángulo punteado y una franja de 3 px con los cuatro colores bajo la cabecera.
- **Sin efectos pesados:** ni sombras, ni desenfoques, ni animaciones. Todos los pinceles están congelados (`po:Freeze`), lo que ahorra memoria y trabajo a WPF.

### 3. Temas Claro / Oscuro (`Core/Theming/`)
- `Colors.Light.xaml` y `Colors.Dark.xaml` tienen **las mismas claves** (`Brush.Panel`, `Brush.Accent`...). Todos los estilos las usan con `DynamicResource`.
- `ThemeService` cambia de tema sustituyendo **un solo diccionario** (posición 0 en `App.xaml`). WPF repinta al instante. Cada paleta se carga una vez y se reutiliza.
- **Detección de Windows:** `SystemThemeDetector` lee el valor `AppsUseLightTheme` del registro (0 = oscuro).
- **Sin bucles:** `SystemThemeWatcher` se engancha al bucle de mensajes que la ventana ya tiene y reacciona al aviso `WM_SETTINGCHANGE` "ImmersiveColorSet" que Windows envía al cambiar el tema. No hay hilos, temporizadores ni sondeo. Solo actúa en modo **Auto**.
- `NativeTitleBar` pone la barra de título de Windows en oscuro o claro a juego.
- El selector **Auto / Claro / Oscuro** de la cabecera guarda la elección en los ajustes.

### 4. Ajustes ligeros (`Core/Settings/`)
- Archivo: `%LOCALAPPDATA%\Nito-Aseo\settings.json`, por ejemplo:
  ```json
  { "SchemaVersion": 1, "Theme": "Auto", "TutorialCompleted": true }
  ```
- Se lee una vez al arrancar y se escribe solo cuando algo cambia. Escritura atómica (temporal + reemplazo) para que un corte no lo corrompa; si el archivo está dañado, la app arranca con valores por defecto.
- Usa el generador de código de `System.Text.Json` (sin reflexión: arranque más rápido).

### 5. Tutorial guiado (`Features/Tutorial/`, `Views/Controls/TutorialOverlay.*`)
- `TutorialSteps.Default` define 5 pasos cortos. Cada paso apunta a un elemento con una clave (`nav`, `content`, `theme`, `replay`) o a ninguno (tarjeta centrada).
- En la vista, los elementos se marcan con `controls:TutorialAnchor.Key="theme"`. Así los pasos no dependen de nombres internos.
- El overlay oscurece la ventana dejando un "hueco" sobre el elemento explicado, con un marco punteado amarillo de 1 px, y coloca la tarjeta en la mitad opuesta para no taparlo.
- **Saltar** está visible desde el primer paso. Teclado: Esc = Saltar, Enter = Siguiente, flechas = Anterior/Siguiente.
- Al terminar **o** saltar se guarda `TutorialCompleted = true`. **Repetir tutorial** (cabecera) lo vuelve a abrir cuando quieras.
- Mientras está oculto no hace ningún trabajo; solo recalcula al cambiar de paso o de tamaño de ventana.

### 6. Puntos de extensión para el Paso 2 (`Core/Modules/`, `Features/`)
- **`IAppModule`**: cada herramienta es un módulo con `Activate()` / `Deactivate()`. Regla: el constructor no reserva recursos; solo `Activate()`.
- **`PlannedModule`**: ocupa el sitio en la barra lateral (con la etiqueta "PASO 2") hasta que llegue el módulo real.
- **`IRegistryScanner`**: escaneo bajo demanda con `IAsyncEnumerable` (resultados en streaming) y `CancellationToken`.
- **`IDownloadsWatcher`**: `Start` / `Stop` explícitos; la implementación usará `FileSystemWatcher` (avisos de Windows, no sondeo).
- Conectarlos será una línea en `App.xaml.cs`:
  ```csharp
  _modules.Replace("registry", new RegistryModule(new RegistryScanner()));
  _modules.Replace("downloads", new DownloadsModule(new DownloadsWatcher()));
  ```

### 7. Decisiones de bajo consumo (`NitoAseo.csproj`)
- `ConcurrentGarbageCollection=false`: sin hilo de recolección de basura en segundo plano.
- `ServerGarbageCollection=false`: modo estación de trabajo, menos memoria reservada.
- `PublishReadyToRun` en Release: menos compilación JIT al arrancar.
- `RelayCommand` no usa `CommandManager.RequerySuggested`, que se re-evalúa con cada tecla y movimiento de ratón.
- Sin paquetes NuGet externos.

## Pendiente o a tener en cuenta
- Este paso se escribió sin poder compilarlo en Windows. Si al compilar aparece algún error, pégalo y lo corrijo.
- Falta un icono `.ico` para el ejecutable (se puede generar a partir del logo vectorial más adelante).
- En algunas versiones de Windows 10 la barra de título no cambia de color hasta que la ventana pierde y recupera el foco.


---

## Paso 2: módulo «Programas»

### Archivos nuevos

```
Features/Programs/
├─ InstalledProgram.cs                 Datos de una entrada (nombre, fabricante, rutas...)
├─ IInstalledProgramsReader.cs         Contrato del lector
├─ RegistryInstalledProgramsReader.cs  Lector del registro (HKLM 64/32 bits y HKCU)
├─ ExecutableResolver.cs               Deduce el .exe principal de cada programa
├─ UninstallCommandParser.cs           Separa ejecutable y argumentos del desinstalador
├─ ProgramItemViewModel.cs             Una fila de la lista
├─ ProgramsModule.cs                   El módulo: estado, filtros, comandos
├─ Classification/                     Categorías, reglas y patrones
├─ Signatures/                         Verificación de firma digital (WinVerifyTrust)
├─ Uninstall/                          Desinstalador y resultados
└─ Self/                               Nito-Aseo en la lista y su auto-desinstalación
Views/Programs/ProgramsView.xaml       La pantalla
Views/Dialogs/MessageBoxDialogService  Confirmaciones nativas de Windows
Core/Dialogs/IDialogService.cs         Contrato de diálogos (los ViewModels no conocen ventanas)
Core/Mvvm/AsyncRelayCommand.cs         Comando asíncrono
```

### 1. Lectura puntual y rápida
- `RegistryInstalledProgramsReader` lee las mismas claves que usa "Aplicaciones instaladas" de Windows: `HKLM` en 64 y 32 bits, y `HKCU` (programas solo para tu usuario).
- Oculta lo mismo que oculta Windows: componentes internos (`SystemComponent = 1`) y actualizaciones (`ParentKeyName`, `ReleaseType`).
- Solo se lee **al abrir el módulo por primera vez** o al pulsar **Actualizar**. No hay vigilancia ni caché en disco.
- Se hace en dos fases para que la lista aparezca enseguida:
  1. **Registro** (milisegundos): la lista se muestra ya clasificada.
  2. **Firmas digitales** (unos segundos): cada fila se actualiza cuando termina la suya. La barra de estado muestra el progreso y puedes pulsar **Detener**.
- Las dos fases usan un hilo del pool que se libera al terminar. Si cambias de módulo a mitad, el análisis se detiene.

### 2. Clasificación
Lo hace `ProgramClassifier`, con reglas sencillas. Cada programa lleva **sus motivos escritos**, así ves por qué se marcó de cada forma:

| Categoría | Cuándo |
|---|---|
| **Sospechoso** (rojo) | Suma 3 puntos de riesgo o más: firma no válida (+3), instalado en carpeta temporal o de descargas (+3), nombre de software no deseado conocido (+3), sin firma (+1), sin fabricante (+1). |
| **Esencial** (azul) | Runtimes y componentes (Visual C++, .NET, WebView2, DirectX...) o controladores de fabricantes de hardware (Intel, AMD, NVIDIA, Realtek...). |
| **Innecesario** (amarillo) | Entradas huérfanas cuyos archivos ya no existen, o software típico preinstalado o de prueba. |
| **Usuario** (verde) | Todo lo demás. Se indica qué es (navegador, juegos, desarrollo...) y se avisa si lleva más de 2 años instalado. |

- La firma se verifica con la API oficial de Windows (`WinVerifyTrust`) **sin conexión a internet**, así que nunca se queda esperando a la red. Los ejecutables de más de 200 MB no se comprueban.
- Las listas de patrones están en `Classification/KnownPatterns.cs` y puedes ampliarlas sin tocar nada más.
- Es una heurística: "Sospechoso" significa "revísalo", no "es un virus".

### 3. Nito-Aseo en su propia lista
- Siempre aparece **la primera**, con la etiqueta "ESTA APP".
- Si algún día tiene instalador y aparece en el registro, se usa esa entrada. Si es portable (como ahora), se crea una entrada con su carpeta, tamaño y versión.
- **Desinstalarse sin bloquearse:** un programa no puede borrar su propio `.exe` mientras está abierto. Por eso:
  1. Nito-Aseo escribe un pequeño script `.cmd` en `%TEMP%`.
  2. Lo lanza oculto y se cierra.
  3. El script espera a que el proceso termine (como mucho 60 s), borra la carpeta de la app y `%LOCALAPPDATA%\Nito-Aseo`, y después se borra a sí mismo.
- **Protecciones:** solo borra la carpeta si contiene `NitoAseo.exe`, si no es una carpeta importante (raíz del disco, Escritorio, Descargas, Archivos de programa...) y si **no hay código fuente cerca** (`.sln` o `.csproj`). Si la ejecutas desde Visual Studio, solo borra tus ajustes y te lo avisa antes.

### 4. Desinstalar programas seleccionados
- Marca las casillas y pulsa **Desinstalar seleccionados**. Primero aparece una confirmación con la lista. Si incluye algo **esencial**, el aviso es más visible.
- Se usa el **desinstalador oficial** de cada programa, de uno en uno, en modo normal para que veas lo que hace. Nito-Aseo nunca borra archivos de otros programas por su cuenta.
- Los programas MSI se quitan con `msiexec /X{código}`. Si un desinstalador necesita administrador, Windows muestra el aviso de siempre (UAC).
- Al terminar cada uno se comprueba en el registro si de verdad se quitó. Mensajes posibles:
  - **Desinstalado**: se quita de la lista.
  - **Cancelado**: cancelaste el UAC o el propio desinstalador. No se cambió nada.
  - **Reinicio pendiente**: códigos 3010 o 1641.
  - **Otra instalación en curso**: código 1618.
  - **El desinstalador sigue abierto o se cerró sin quitarlo**: pasa con instaladores tipo Inno Setup, que se copian a `%TEMP%`. Pulsa Actualizar al terminar.
  - **Entrada sobrante**: el desinstalador ya no existe. Esto lo limpiará el futuro módulo Registro.
- Los resultados aparecen en cada fila y en un **aviso suave** arriba, que no bloquea la ventana y se cierra con ×. Si también marcaste Nito-Aseo, se desinstala la última.

### 5. Conexión con la interfaz del Paso 1
- `App.xaml.cs` registra `ProgramsModule` en el `ModuleHost` junto a los demás.
- `MainWindow.xaml` muestra cada módulo con una `DataTemplate` según su tipo. Añadir un módulo nuevo es añadir una plantilla.
- `MainViewModel` llama a `Activate()` solo en el módulo visible y a `Deactivate()` en el que dejas. Así, un módulo cerrado no gasta nada.
- Nuevos estilos Y2K: casilla de verificación, caja de texto, barra de desplazamiento fina y filas con línea de 1 px. Todos funcionan en claro y oscuro.


---

## Paso 3: modo de explicación Tranquilo / Técnico

### Qué hace
En la cabecera hay un selector **EXPLICACIONES: Tranquilo | Técnico**. Al cambiarlo, todos los textos explicativos de la app cambian al instante: los motivos de cada programa, la guía de cada categoría, los resultados de desinstalar, los avisos, las confirmaciones y el panel «¿Qué es Nito-Aseo?». La lista **no se recarga**: no se vuelve a leer el registro ni a verificar firmas. La elección se guarda en `settings.json` (`"ExplanationMode": "Calm"` o `"Technical"`).

- **Tranquilo:** lenguaje cotidiano con analogías de casa. Por ejemplo, los esenciales son «las tuberías y los cables», y una firma digital es «el sello de fábrica». Nunca alarma.
- **Técnico:** claves de registro, APIs (`WinVerifyTrust`), códigos de salida (`1602`, `1618`, `3010`...), rutas y comportamiento de cada desinstalador.

### Los 4 temas que explican los dos modos
| Tema | Dónde aparece |
|---|---|
| 1. Por qué un programa sospechoso es un riesgo | Guía al filtrar «Sospechosos» y motivos de cada fila |
| 2. Por qué no borrar los esenciales | Guía al filtrar «Esenciales», motivo de la fila y aviso extra al confirmar |
| 3. Qué son tus apps y cómo decidir | Guía al filtrar «Usuario» y aviso «instalado hace más de N años» |
| 4. Qué es Nito-Aseo y cómo desinstalarla | Panel en «Inicio» y motivo de la fila «ESTA APP» |

Con «Todos» aparece una guía general. «Innecesarios» tiene también la suya. La guía se puede ocultar con el botón **Ocultar**.

### Cómo está hecho (limpio y ligero)

```
Core/Explanations/
├─ ExplanationMode.cs        Calm | Technical
├─ ExplanationService.cs     Modo actual + evento ModeChanged + Pick(calm, technical)
└─ AppTexts.cs               Textos generales (qué es Nito-Aseo, cómo desinstalarla)
Features/Programs/Texts/
├─ IProgramTexts.cs          Las "preguntas" que todo modo debe responder
├─ CalmProgramTexts.cs       Respuestas en modo Tranquilo
└─ TechnicalProgramTexts.cs  Respuestas en modo Técnico
```

1. **Datos separados de los textos.** El clasificador ya no guarda frases: guarda **códigos** (`ReasonCode.Unsigned`, `ReasonCode.OddPath`...). El desinstalador devuelve un **resultado** (`UninstallOutcome` + código de salida + detalle). El texto se genera solo al mostrarse, con el catálogo del modo activo.
2. **Un catálogo por modo, con la misma interfaz.** `IProgramTexts` obliga a que los dos modos expliquen exactamente lo mismo. Si añades un motivo nuevo y olvidas su texto en un modo, el `switch` devuelve vacío y se nota al revisarlo. Si añades un método nuevo a la interfaz y no lo implementas, no compila.
3. **Cambiar de modo = cambiar una referencia.** Los catálogos son objetos únicos (singletons) creados una vez. No hay archivos de recursos que cargar ni diccionarios que buscar.
4. **Refresco mínimo.** Al cambiar el modo, `ExplanationService` lanza `ModeChanged`. `ProgramsModule` llama a `RefreshTexts()` en cada fila, que solo emite `PropertyChanged` de 3 propiedades de texto. Como la lista está virtualizada, solo se vuelven a dibujar las filas visibles.
5. **Avisos como «receta».** Un aviso se guarda como una función `Func<IProgramTexts, string>`. Si cambias de modo con un aviso abierto, se vuelve a redactar en el modo nuevo.
6. **Extensible.** Un módulo futuro (Registro, Descargas) crea su propio `IXxxTexts` con sus dos catálogos y usa `explanations.Pick(...)`. No hay que tocar nada más.

### Cómo añadir un texto nuevo
1. Añade el método o el valor del enum (por ejemplo, un nuevo `ReasonCode`).
2. Escribe su versión en `CalmProgramTexts` y en `TechnicalProgramTexts`.
3. Enlázalo en la vista con `{Binding Texts.Xxx}` o genéralo desde el ViewModel.


---

## Paso 4: vigilante preventivo de Descargas

### Qué hace
Mientras Nito-Aseo está abierta, vigila **solo** tu carpeta Descargas (sin subcarpetas). Cuando llega un **programa o script** nuevo, o un archivo con un **nombre engañoso**, muestra una tarjeta en la esquina inferior derecha de la ventana. La tarjeta:
- pregunta **«¿Sabes qué es este archivo?»**;
- explica **por qué llama la atención**, en modo Tranquilo o Técnico;
- ofrece **Es normal para mí**, **Borrar** (a la Papelera, se puede recuperar), **Análisis rápido** (Windows Defender) y **Decidir luego**;
- recuerda siempre que **es un detector preventivo ligero y no sustituye a un antivirus**.

La tarjeta no es modal: no bloquea la app ni roba el foco. Si la ventana está en segundo plano, su botón parpadea en la barra de tareas. Fotos, PDFs, música, etc. **no generan avisos**. Cuando cierras Nito-Aseo, deja de vigilar: no queda ningún servicio ni proceso en segundo plano.

### Archivos nuevos

```
Features/Downloads/
├─ IDownloadsWatcher.cs        Contrato (ya existía desde el Paso 1)
├─ DownloadsWatcher.cs         FileSystemWatcher + espera a que la descarga termine
├─ KnownFolders.cs             Ruta real de Descargas (aunque la hayas movido)
├─ DownloadInspector.cs        Señales: extensión, doble extensión, U+202E, firma, origen web, SHA-256
├─ DownloadAssessment.cs       Resultado de la inspección (solo datos)
├─ TrustedFilesStore.cs        Lista «Es normal para mí» por SHA-256 (JSON)
├─ DefenderScanner.cs          Análisis puntual con MpCmdRun.exe
├─ RecycleBin.cs               «Borrar» = enviar a la Papelera
├─ DownloadsGuard.cs           Orquesta: vigilante → inspector → lista de confianza → alerta
├─ DownloadHistory.cs          Actividad de la sesión (solo en memoria, máx. 50)
├─ DownloadAlertViewModel.cs   Una alerta
├─ DownloadAlertsViewModel.cs  Cola de alertas y acciones
├─ DownloadsModule.cs          Página «Descargas»
└─ Texts/                      IDownloadTexts + versiones Tranquilo y Técnico
Views/Downloads/DownloadAlertCard.xaml   Tarjeta flotante
Views/Downloads/DownloadsView.xaml       Página Descargas
Views/NativeTaskbar.cs                   Parpadeo en la barra de tareas
Core/Mvvm/RelayCommandOfT.cs             Comando con parámetro (botón «Quitar»)
```

### Paso a paso

**1. Esperar a que la descarga termine** (`DownloadsWatcher`)
- `FileSystemWatcher` recibe avisos del propio Windows (`Created`, `Changed`, `Renamed`). En reposo no gasta CPU.
- Ignora los temporales de los navegadores: `.crdownload` (Chrome/Edge), `.part` (Firefox), `.tmp`, `.download`... Cuando la descarga acaba, el navegador **renombra** el temporal al nombre final, y ese cambio de nombre es lo que se detecta.
- Antes de inspeccionar, el archivo tiene que estar **estable**: 2 segundos sin eventos, el mismo tamaño en dos comprobaciones seguidas y que se pueda abrir sin que esté bloqueado.
- El temporizador que hace esas comprobaciones **solo existe mientras hay archivos pendientes**. Cuando no queda ninguno, se destruye. No hay bucles permanentes.

**2. Evaluar señales sencillas** (`DownloadInspector`)
- Primero mira **solo el nombre**, que no cuesta nada. Si no es ejecutable ni script ni tiene un nombre engañoso, termina ahí.
- Ejecutables: `.exe .msi .msix .appx .com .scr .pif .cpl`.
- Scripts: `.bat .cmd .vbs .vbe .js .jse .wsf .wsh .ps1 .psm1 .hta .lnk .reg .jar`.
- **Doble extensión**: `factura.pdf.exe`, `foto.jpg      .exe`.
- **U+202E**: un carácter invisible que da la vuelta al final del nombre para disfrazar la extensión.
- Solo cuando el nombre es llamativo calcula:
  - el **SHA-256**;
  - la **firma digital** (`WinVerifyTrust`, sin red);
  - la **marca de internet** (`Zone.Identifier`: `ZoneId=3` y la web de origen `HostUrl`).
- **Análisis rápido con Defender**: solo cuando pulsas el botón. Usa `MpCmdRun.exe -Scan -ScanType 3 -File "<archivo>" -DisableRemediation` y busca la versión más reciente en `%ProgramData%\Microsoft\Windows Defender\Platform`. Código `0` = limpio y `2` = amenaza. Si otro antivirus tiene Defender desactivado, lo explica con suavidad.

**3. La alerta**
- Una tarjeta por archivo, con contador si llegan varias.
- La cabecera es **amarilla** (revisar) o **roja** si hay doble extensión, U+202E o una firma rota.
- Las señales se explican en orden de gravedad y todos los textos cambian al instante con el modo Tranquilo o Técnico, igual que en el Paso 3.
- **Borrar** envía el archivo a la **Papelera**. Si falla (por ejemplo, porque está abierto), la alerta se queda con un aviso suave para que puedas reintentar.

**4. «Es normal para mí»** (`TrustedFilesStore`)
- Guarda el **SHA-256**, el nombre, el tamaño y la fecha en `%LOCALAPPDATA%\Nito-Aseo\trusted-downloads.json`.
- Si ese mismo archivo vuelve a aparecer, aunque tenga otro nombre, no avisa. Lo apunta en la actividad como «ya marcado como normal».
- Si el archivo cambia **un solo byte**, el hash cambia y vuelve a avisar.
- **Revisar o revertir**: en la página **Descargas** está la lista completa con un botón **Quitar** en cada archivo.

**5. Aviso de que no es un antivirus**
- Está siempre visible al pie de la tarjeta y en la guía de la página Descargas, en los dos modos.

### Página «Descargas»
- Interruptor **«Vigilar Descargas mientras Nito-Aseo esté abierta»**. Se guarda en `settings.json` (`"WatchDownloads"`).
- Guía Tranquilo / Técnico.
- **Actividad de esta sesión**: qué llegó y qué decidiste. Solo se guarda en memoria y como máximo 50 entradas.
- **Archivos marcados como normales**, con su botón **Quitar**.

### Nota sobre la carpeta del proyecto
El proyecto está en `Descargas\Nito-Aseo`. Como el vigilante **no mira subcarpetas**, compilar el proyecto no genera avisos.

## Paso 5: mini-chat de ayuda local

### Qué hace
- El botón **? Ayuda** de la cabecera abre un panel a la derecha. Se cierra con **×** o con **Esc**.
- Responde **solo** dudas sobre Nito-Aseo:
  - qué hace cada sección;
  - cómo cambiar entre Tranquilo y Técnico;
  - cómo cambiar el tema;
  - cómo repetir el tutorial;
  - cómo marcar archivos como normales (y revertirlo);
  - el análisis rápido y por qué no es un antivirus;
  - cómo desinstalar programas o la propia Nito-Aseo;
  - consumo y privacidad.
- Si la pregunta es sobre hardware, Windows u otros temas (RAM, pantalla azul, wifi, virus en el PC…), contesta con amabilidad que solo resuelve dudas sobre Nito-Aseo. También recomienda acudir a alguien de confianza o a una inteligencia artificial de confianza.
- Las respuestas siguen el modo **Tranquilo / Técnico**. Si cambias de modo, la conversación ya escrita se reescribe al instante.
- Algunas respuestas traen un botón que te lleva al sitio: **Abrir Programas**, **Abrir Descargas**, **Ir a Inicio** o **Empezar tutorial**.
- Tiene **preguntas rápidas** para no tener que escribir.

### Archivos nuevos
```
Features/Help/
  HelpTopic.cs            temas, acciones y respuesta (HelpReply)
  HelpEngine.cs           motor local por palabras clave
  ChatMessage.cs          burbuja; guarda la "receta" del texto para re-renderizar
  HelpChatViewModel.cs    historial, enviar, preguntas rápidas, acciones
  Texts/IHelpTexts.cs, CalmHelpTexts.cs, TechnicalHelpTexts.cs
Views/Help/HelpChatPanel.xaml(.cs)
```

### Cómo funciona el motor (sin IA, sin red)
1. **Normaliza** la pregunta: pasa a minúsculas, quita tildes (á→a, ñ→n) y signos, y la separa en palabras.
2. **Compara raíces**: `desinstal` encaja con desinstalar, desinstalo, desinstalarla… Una clave de varias palabras («desinstal nito») vale más que una suelta, así que gana la respuesta más concreta.
3. Los temas genéricos (saludo, «qué es Nito-Aseo», secciones) puntúan a la mitad para no tapar a los concretos.
4. Si las señales de **fuera de la app** superan a las de la app, responde con el mensaje de «solo resuelvo dudas sobre Nito-Aseo». Si no reconoce nada, sugiere ejemplos.
5. Para añadir un tema hay que hacer tres cosas: añadir el valor en `HelpTopic`, poner una regla en `HelpEngine.Rules` y escribir los dos textos.

### Bajo consumo
- Las reglas son unas decenas de cadenas en memoria y cada respuesta tarda microsegundos.
- No usa hilos, temporizadores ni peticiones de red.
- El saludo se crea la primera vez que abres el panel. Si nunca lo abres, el chat no gasta nada.
- Cerrado, el panel está `Collapsed`, así que no se dibuja.
- El historial vive solo en memoria, tiene como máximo 60 mensajes y se pierde al cerrar la app.
- El tutorial tiene un paso nuevo que señala el botón **Ayuda**.

## Limpieza de archivos temporales

### Qué hace
- La nueva sección **Temporales** (barra lateral) mide `%TEMP%` (`AppData\Local\Temp`) y `C:\Windows\Temp`.
  - Muestra el **total**, una tarjeta por carpeta y una lista de los elementos **más pesados** primero (hasta 200 filas).
- **Solo bajo demanda.** Mide al abrir la sección por primera vez o al pulsar **Analizar temporales**. No vigila nada en segundo plano.
  - Si cambias de sección a mitad, el análisis se detiene.
- **Limpieza rápida segura:** borra los temporales con más de 24 horas sin modificarse.
- **Limpiar seleccionados:** borra solo las filas que marques, con **Marcar todos** y **Ninguno** para ayudarte.
- **Si algo está en uso o bloqueado, se omite y sigue con lo demás.** La ventana nunca se congela: todo va en un hilo aparte y hay un botón **Detener**.
- Al terminar indica el **espacio real liberado**, que es la suma de lo que de verdad se borró. Después vuelve a medir.
- **Modo Tranquilo:** explica qué son los temporales y por qué ocupan espacio. Deja claro que borrarlos no daña tus archivos personales ni tus programas.
- **Modo Técnico:** rutas analizadas, tamaño y número de archivos por carpeta, ruta y fecha de cada elemento. Al final muestra lo liberado (en MB/GB y bytes), los archivos omitidos con una muestra de rutas y los conservados por ser recientes.
- El mini-chat también responde sobre esto («¿cómo libero espacio?») y tiene un botón **Abrir Temporales**.

### Salvaguardas
- Solo borra **dentro** de las dos carpetas temporales. Nunca borra la carpeta raíz ni nada fuera de ella.
- No sigue enlaces ni uniones (reparse points), así que no puede «saltar» a otra carpeta.
- Respeta el script de auto-desinstalación de Nito-Aseo (`NitoAseo-desinstalar-*.cmd`).
- Antes de borrar pide confirmación.
- El borrado es definitivo, sin Papelera. Mandar temporales a la Papelera no liberaría espacio.
- `C:\Windows\Temp` normalmente necesita permisos de administrador. Nito-Aseo se abre sin elevar, así que esa carpeta aparece como «protegida». Para limpiarla, abre la app con «Ejecutar como administrador».

### Archivos nuevos
```
Features/Temp/
  TempModels.cs           TempRootInfo, TempEntry, TempScanResult, TempCleanResult
  TempLocations.cs        rutas (GetTempPath, %WINDIR%\Temp) y comprobación "dentro de la raíz"
  TempScanner.cs          medición (solo lectura, cancelable)
  TempCleaner.cs          borrado seguro con omisión de bloqueados
  SizeText.cs             "12,4 MB", "1,25 GB"
  TempEntryViewModel.cs   filas y tarjetas
  TempModule.cs           el módulo (IAppModule)
  Texts/ITempTexts.cs, CalmTempTexts.cs, TechnicalTempTexts.cs
Views/Temp/TempView.xaml(.cs)
```

## Tutorial ampliado: cómo desinstalar un programa

El tutorial tiene ahora 4 pasos nuevos, justo después de «Panel de trabajo». Para que nadie se pierda, **abre «Programas» solo** y señala cada parte:

1. **¿Qué significa cada color?** Señala los botones de grupos:
   - verde = tus programas, están bien;
   - azul = esenciales, mejor no tocarlos;
   - amarillo = innecesarios, normalmente se pueden quitar;
   - rojo = sospechosos, conviene revisarlos.
2. **Marca lo que quieras quitar.** Señala la lista y explica la casilla de cada programa y «Quitar selección».
3. **Pulsa «Desinstalar seleccionados».** Señala el botón y explica la confirmación y el aviso de Windows.
4. **¿Y si quiero quitar Nito-Aseo?** Explica que aparece la primera con la etiqueta «ESTA APP» y que se quita igual.

Al pasar a los pasos siguientes (tema, explicaciones…) o al cerrar el tutorial con Saltar o Esc, la ventana **vuelve al módulo que tenías abierto**.

**Cómo está hecho:**
- `TutorialStep` tiene un campo opcional `ModuleId`.
- `TutorialViewModel.ShowModule` es una función que pone la ventana principal. El tutorial sigue sin conocer los módulos.
- `ProgramsView` marca tres zonas con `TutorialAnchor.Key`: `programs-filters`, `programs-list` y `programs-uninstall`.

## Interfaz grande (+20 %)

Pensado para personas mayores o con problemas de vista: **toda la interfaz es un 20 % más grande por defecto**. Eso incluye letra, botones, listas, tarjetas, alertas, tutorial y chat.

- **Dónde se cambia:** en **Inicio**, en el recuadro «TAMAÑO DE LA INTERFAZ», con las opciones **Normal** y **Grande (+20 %)**. El cambio es instantáneo y se guarda en `settings.json` (`InterfaceSize`).
- **Siempre cabe en la pantalla.** El tamaño de la ventana se calcula según el área de trabajo de Windows (la pantalla menos la barra de tareas). Si al pasar a Grande la ventana se saliera, se recoloca dentro.
- **Sin coste extra.** Todo se agranda con un solo `ScaleTransform` en la raíz de la ventana. El texto sigue siendo vectorial y se ve nítido, no borroso. No hubo que tocar cada pantalla por separado.
- El tutorial tiene un paso nuevo que abre Inicio y señala la opción. El chat responde a «la letra es muy pequeña» o «no veo bien».
- **Límite:** las ventanas de confirmación de Windows (MessageBox) y los textos emergentes (tooltips) usan el tamaño de Windows. Para agrandarlos también, usa *Configuración de Windows → Accesibilidad → Tamaño del texto*.
- Si tu pantalla es pequeña (por ejemplo 1366×768) y algo no cabe, elige **Normal**.

## Logo oficial

- El logo `NITO-ASEO.png` (en la raíz del proyecto) se usa ahora en toda la app:
  - en la **cabecera**, en lugar del logo dibujado provisional;
  - en la **barra de título** y la **barra de tareas** (`Window.Icon`);
  - como **icono del .exe** (`<ApplicationIcon>`), así que se ve en el Explorador, en el escritorio y en los accesos directos.
- Archivos generados en `src/NitoAseo/Assets/`:
  - `logo.png`: 256×256, recortado y centrado, con el fondo transparente original;
  - `NitoAseo.ico`: un solo icono con tamaños de 16, 20, 24, 32, 40, 48, 64, 128 y 256 px, para que Windows elija el más nítido en cada sitio.
- Los dos van incrustados en el ensamblado (`<Resource>`), sin archivos sueltos junto al .exe.
- El logo vectorial provisional del Paso 1 (`NitoLogo.xaml`) se eliminó.
- Si cambias el logo, vuelve a generar estos dos archivos a partir del PNG nuevo.

## Tipografía y lectura cómoda

Sustituye a la «Interfaz grande» anterior, que agrandaba la ventana entera con una transformación y hacía que los bordes de 1 px se vieran borrosos.

### Fuentes
- **Segoe UI** para todo lo que se lee: explicaciones, listas, chat y avisos. Es la fuente de Windows, muy legible y sin descargas.
- **Chakra Petch** (SemiBold y Medium) solo en títulos y etiquetas cortas en mayúsculas («MÓDULOS», «TEMA», «GUÍA RÁPIDA», «PRÓXIMAMENTE»…). Es el acento Y2K geométrico, sin píxeles ni trazos finos.
  - Licencia **SIL Open Font License 1.1**: se puede incrustar y redistribuir con la app.
  - Va dentro del .exe (`Assets/Fonts`), y el texto de la licencia (`OFL-ChakraPetch.txt`) se copia junto al programa.
- **Consolas** solo para cifras y tamaños (por ejemplo «1,73 GB»), porque se alinean bien.

### Tamaños pensados para personas mayores o con gafas
- **Normal:** el texto de lectura mide **15 px**, con un interlineado de 23 px. Los datos secundarios miden 14 px y las etiquetas 12,5 px.
- **Grande:** todo un **20 % más** (lectura a 18 px).
- Los botones son más altos (32 px en Normal), con más relleno. Las casillas miden 16 px. Los botones pequeños (×, Ocultar, preguntas rápidas) también son más fáciles de pulsar.
- Los paneles con ancho fijo (barra lateral, chat, alerta de Descargas, tarjeta del tutorial, buscador) crecen con el texto para que nada se corte.

### Selector rápido de tamaño
- Abajo a la derecha, en la barra de estado: **TEXTO [Normal] [Grande A+]**. Está siempre a mano, en cualquier sección. El de **Inicio** sigue disponible.
- El cambio es instantáneo y se guarda en `settings.json` (`InterfaceSize`).
- **Los bordes de 1 px no se rompen:** no se escala nada con transformaciones. Se cambia el diccionario `Themes/Sizes.Normal.xaml` ↔ `Themes/Sizes.Large.xaml`, igual que el tema cambia los colores. Todos los tamaños usan `DynamicResource`.
- Al actualizar desde la versión anterior, el tamaño vuelve a **Normal** una sola vez (migración `SchemaVersion` 2), porque el Normal nuevo ya es más grande que el antiguo.

### Contraste
Se revisaron los colores de texto contra el fondo en los dos modos (criterio WCAG AA, mínimo 4,5:1). Se oscurecieron o aclararon:

| Color | Claro | Oscuro |
|---|---|---|
| Texto secundario | `#46545A`, ≈ 6,5:1 | `#AAB8BE`, ≈ 7–8,8:1 |
| Acento | `#1B5E96` | `#62B0EA` |
| Verde | `#1F7340` | sin cambio |
| Cobre | `#8E4F1C` | `#DE9A5E` |
| Rojo | `#A93226` | `#F0806F` |
| Bordes | `#8E9CA2` | `#4A5961` |

Los bordes son más visibles para que los paneles se distingan bien.

### Cómo añadir un tamaño o un texto nuevo
Usa siempre las claves `Size.Body`, `Size.Small`, `Size.Label`, `Size.Heading`… y `Line.Body` con `DynamicResource`. No escribas números fijos en la vista.

## Estética Y2K minimalista «premium» y animaciones sutiles

Dirección visual: Y2K minimalista con aspecto cuidado, tomando como referencia el iOS 15 UI Kit (neutros limpios, esquinas suaves, controles tipo chip, separadores finos).

### Qué cambió
- **Paleta neutra:**
  - claro: fondo `#F2F2F7`, paneles blancos, texto `#1C1C1E`;
  - oscuro: fondo `#0E0E10`, paneles `#1C1C1E`, texto `#F2F2F7`;
  - acento azul (`#0A63C9` en claro, `#4DA3FF` en oscuro);
  - los colores de reciclaje se mantienen como acentos;
  - todo el texto sigue por encima de 4,5:1 de contraste.
- **Formas:**
  - paneles con esquinas de 12 px y borde fino de 1 px;
  - botones, cajas de texto y chips con esquinas de 8 px;
  - insignias en forma de píldora y casillas de 4 px.
  - Las cabeceras de panel ya no tienen franja de color: solo una línea separadora fina.
  - `RoundedClip` recorta el contenido para que nada asome por las esquinas.
- **Selectores** (tema, explicaciones, tamaño, filtros): son chips separados y el elegido se rellena de acento.
- **Toque Y2K:** la línea de brillo superior en los botones, la franja de reciclaje (ahora de 2 px) y Chakra Petch en los títulos.

### Animaciones (sutiles y sin gasto en reposo)
- **Al abrir una sección**, el contenido aparece con un fundido y sube 8 px, en 220 ms.
- También entran así:
  - el panel de Ayuda;
  - la alerta de Descargas;
  - la tarjeta del tutorial;
  - cada mensaje del chat (este solo con fundido).
- **Botones y chips:**
  - al pasar el ratón aparece un brillo suave (120 ms);
  - al pulsar, el botón se «hunde» un 3 % (80 ms).
- Todas se detienen solas. No hay nada en bucle, así que **en reposo la CPU no trabaja**.
- **Accesibilidad:** si en Windows está desactivado *Efectos de animación* (Configuración → Accesibilidad → Efectos visuales), las entradas no se animan.
- Código: `Views/Behaviors/Motion.cs` (entradas) y los `Storyboard` de `Themes/Controls.xaml` (hover y pulsación).

### Ajuste con las referencias de Figma
Revisé los dos archivos que compartiste en Figma:
- **iOS 15 UI Kit** (la referencia principal), de donde salen los colores, las formas y las separaciones;
- **Poster Practice** (el complemento), de donde salen los detalles gráficos.

Esto es lo que se aplicó de cada uno:
- **Colores «Accessible» del iOS 15 UI Kit:**
  - azul `#0040DD` / `#409CFF`;
  - verde `#248A3D` / `#30DB5B`;
  - rojo `#D70015` / `#FF6961`;
  - separador `#C6C6C8`;
  - fondos SystemGray6 (`#F2F2F7` / `#1C1C1E`).
- **Grupos tipo «Table Row Group» de iOS:** tarjetas blancas con esquinas suaves y líneas separadoras finas.
- **Del póster:**
  - los selectores ahora son **píldoras**, y la opción elegida es una píldora oscura con texto claro, de alto contraste, como «Enjoy your life» del póster;
  - el **trío de puntos** naranja · azul cobalto · verde aparece junto al subtítulo;
  - el indicador «LISTO» es un punto redondo.

### Paleta neutra «Gray mountains» (Figma: Neutral color systems)
Los grises salen del archivo de Figma *Neutral color systems*. Nito eligió la escala **Gray mountains**, que es gris con un matiz azul profundo.

- **Tema claro** (escala ◽):
  - fondo `#F0F0F2`, paneles blancos;
  - bordes `#D1D1D9`;
  - texto `#1B1B21` y texto secundario `#494959`;
  - acento gris azulado oscuro `#32323D`.
- **Tema oscuro** (escala ◾):
  - fondo `#101014`, paneles `#1B1B21`;
  - bordes `#30303A`;
  - texto `#F0F0F2` y texto secundario `#8E8EA2`;
  - acento `#C5C5CF`.
- Los colores de reciclaje (verde, azul, cobre, rojo de aviso) se mantienen solo para dar significado, y todos superan 4,5:1 sobre los paneles.
- Las otras escalas del archivo (Jungle, Stone, Sand…) usan los mismos 10 pasos, así que cambiar de escala es reemplazar los valores en `Colors.Light.xaml` y `Colors.Dark.xaml`.

## Entradas huérfanas: se quitan solas al desinstalar
A veces un programa ya no está en el PC pero su nombre sigue en la lista porque **su desinstalador ya no existe**. Antes, Nito-Aseo solo te avisaba («solo queda el nombre en la lista») y la entrada se quedaba ahí.

Ahora, si marcas uno así y pulsas «Desinstalar seleccionados»:
1. Nito-Aseo comprueba que el desinstalador de verdad no existe en el disco.
2. Guarda una **copia de seguridad** de esa entrada como archivo `.reg` en `%LOCALAPPDATA%\Nito-Aseo\respaldos-registro`. Con doble clic en ese archivo se restaura. Si la copia falla, **no se borra nada**.
3. Quita **solo esa entrada** (la subclave exacta bajo `...\CurrentVersion\Uninstall`). Si el programa estaba instalado para todos los usuarios, Windows te pide permiso de administrador.
4. Vuelve a leer el registro para confirmar que ya no está, y el programa desaparece de la lista.

También se quitan así:
- las entradas huérfanas que **no traen desinstalador** (sin `UninstallString` ni código MSI), siempre que su carpeta de instalación ya no exista. Por ejemplo, un juego de una biblioteca de Steam que se borró a mano;
- las entradas MSI en las que `msiexec` responde 1605 («producto desconocido») pero la entrada sigue en la lista.

Antes de empezar, la ventana de confirmación separa estos programas de los demás y explica que solo se quitará su nombre de la lista, con copia de seguridad.

Código: `Features/Programs/Uninstall/OrphanEntryCleaner.cs`. No deja nada en marcha: solo usa dos procesos cortos de `reg.exe`.

## Pulido final: paleta reciclaje, jerarquía, animaciones y bienvenida

### 1. Paleta inspirada en el reciclaje
Esta paleta sustituye a Gray mountains. Está en `Themes/Colors.Dark.xaml` y `Themes/Colors.Light.xaml`, que usan las mismas claves.

| Uso | Oscuro | Claro |
|---|---|---|
| Fondo (`WindowBg`) | `#121514` | `#F3F6F4` |
| Paneles (`Panel` / `PanelAlt`) | `#191E1D` / `#202725` | `#FFFFFF` / `#F7F9F8` |
| Borde 1 px (`Border`) | `#2E3A37` | `#C8D4CE` |
| Borde activo (`BorderActive`) | `#3E8E63` | `#237A4B` |
| Texto (`Text`) | `#F2F6F5` | `#151C19` |
| Texto secundario (`TextMuted`) | `#B3C2BE` | `#465650` |
| Verde reciclaje (`AccentGreen`, hover) | `#3BA66B` (`#49BE7E`) | `#237A4B` |
| Azul reciclaje (`Accent`) | `#2F89C6` | `#1E6FA8` |
| Ámbar (`Eco.Yellow`) | `#E0A82E`, texto `#141615` encima | `#9A6700` sobre `#FFF4D6` |
| Peligro (`Danger`) | `#D96B43` | `#A84320` sobre `#FDE8E1` |

Contraste medido:
- texto principal: 15,5:1 en oscuro y 17,3:1 en claro;
- texto secundario: 9,1:1 en oscuro y 7,8:1 en claro;
- texto sobre botones verdes y azules: 5:1 o más.

### 2. Jerarquía y logo
- **Botones:**
  - **verde** para las acciones principales (`Y2K.Button.Primary`): Limpieza rápida, Desinstalar, Enviar…;
  - **azul** para la navegación activa (barra lateral) y para los cambios de modo (Tema, Explicaciones, Texto).
- **Logo:** está en la cabecera, sobre una placa (`Brush.LogoPlate`) con un marco de 1 px, para que se lea nítido en los tres temas.
- **Dónde está el logo en el proyecto:**
  - `src/NitoAseo/Assets/logo.png` (256 px), en la cabecera;
  - `src/NitoAseo/Assets/logo-splash.png` (640 px), en la pantalla de bienvenida;
  - `src/NitoAseo/Assets/NitoAseo.ico`, el icono del .exe.

  Los tres están incrustados como `Resource` en el `.csproj`, así que el .exe no necesita archivos sueltos. Para cambiar el logo, reemplaza esos archivos con el mismo nombre y vuelve a publicar.

### 3. Animaciones (120–180 ms, CubicEase)
- **Botones:** al pasar el ratón aparece un brillo suave (120 ms). Al pulsar, el botón baja a escala 0,98.
- **Selectores** (Tema, Tranquilo/Técnico, Texto): la opción elegida se rellena de azul con un fundido de 150 ms.
- **Secciones, tutorial y alertas:** aparecen con un fundido de 150 ms y suben 5 px.
- Si en Windows están desactivados los *Efectos de animación*, nada se anima.

### 4. Pantalla de bienvenida
- Es `Views/SplashWindow.xaml`: una ventana sin bordes, centrada, con el logo a 280 px, el nombre y una barra fina de inicio.
- Aparece con un fundido de 200 ms. Mientras se ve (unos 1,3 s), la app prepara la ventana principal.
- Después se funde y se **cierra** de verdad, así que no queda ninguna ventana oculta en memoria.
- Si la app tarda más de 1,3 s en prepararse, la bienvenida no añade espera extra.

## v0.9.1 · Arreglos del informe de pruebas
- **Auto-desinstalación segura (riesgo corregido):**
  - antes, el script hacía `rmdir /s /q` sobre la carpeta del .exe;
  - ahora borra **solo** los archivos propios (`NitoAseo.*` y `Assets\Fonts\OFL-ChakraPetch.txt`) y los ajustes de `%LOCALAPPDATA%\Nito-Aseo`;
  - la carpeta solo se quita si queda vacía (`rmdir` sin `/s`) y nunca si es Descargas, el Escritorio, Documentos, Imágenes, Música, Vídeos, OneDrive o el perfil.
- **Ayuda:**
  - el panel ahora **flota** encima del contenido, así que no depende del ancho de la ventana;
  - la cabecera pasa a dos líneas si no cabe, así que el botón «Ayuda» ya no se sale de la ventana.
- **Programas:**
  - el buscador recibe el clic en todo el cuadro;
  - al filtrar se quitan las marcas de lo que deja de verse, para no desinstalar nada oculto;
  - aparece «Sin resultados para "x"» cuando no hay coincidencias;
  - el aviso anterior se borra al pulsar Actualizar;
  - los códigos 1602, 1605, 1618 y 3010 solo se interpretan como msiexec si el desinstalador es msiexec.
- **Temporales:** «Marcar todos» se reactiva al cambiar la selección.
- **Descargas:**
  - el historial muestra una sola fila por archivo;
  - la tarjeta se cierra sola si el archivo desaparece;
  - al volver a activar la vigilancia se revisa lo que llegó mientras estaba apagada;
  - un «.exe» que no empieza por `MZ` se señala como «ejecutable falso».
- **Accesibilidad:**
  - el botón Ayuda tiene nombre accesible;
  - los módulos y las filas se anuncian por su nombre;
  - la barra de título se repinta al cambiar entre Claro y Oscuro.
- **Chat:** «mi PC va lenta» ya no se rechaza; sugiere Temporales y Programas.


## Lanzamiento beta (v1.0.0-beta.1)

### Qué cambió
- **.NET 10 (LTS):** .NET 9 dejó de tener soporte el 10/11/2026. .NET 10 tiene soporte hasta noviembre de 2028.
- **Autocontenido:** `Programa\NitoAseo.exe` lleva .NET dentro; tus amigos no necesitan instalar nada más.
  Sigue siendo un solo `.exe`. Las DLL nativas de WPF se extraen la primera vez a `%TEMP%\.net\NitoAseo`,
  y tanto la autodesinstalación como el desinstalador borran esa carpeta.
- **Instalador (Inno Setup, `instalador\NitoAseo.iss`):** sin administrador, en `%LOCALAPPDATA%\Programs\Nito-Aseo`,
  con accesos directos y entrada en Configuración › Aplicaciones con el nombre exacto «Nito-Aseo».
  Así la app se reconoce como «ESTA APP» y usa ese desinstalador. Al desinstalar, pregunta si borrar también los ajustes.
- **Actualizaciones:** Inicio › Versión y actualizaciones. Consulta GitHub Releases (`Nito-soft/Nito-Aseo`)
  al pulsar el botón, y al abrir la app como mucho una vez al día (se puede apagar). Si hay versión nueva,
  aparece un aviso verde en la barra de estado. Con el repositorio privado, la API responde 404 sin sesión:
  entonces el botón abre la página de versiones en el navegador, donde tus amigos ya tienen la sesión iniciada.
- **Registro de errores:** `%LOCALAPPDATA%\Nito-Aseo\registro\errores.log` (máx. 512 KB y rota a `errores.anterior.log`).
  Un error inesperado se guarda ahí y la app avisa con calma en vez de cerrarse de golpe. Nunca se envía solo.
- **Legal:** `src\NitoAseo\Legal\` → LICENCIA.txt (licencia de uso de la beta), PRIVACIDAD.txt y AVISOS-DE-TERCEROS.txt.
  Se copian junto al exe, el instalador muestra la licencia y se abren desde Inicio › Legal.
  Son plantillas razonables, no asesoría legal: si algún día vendes la app, conviene que las revise un abogado.

### Cómo publicar una versión nueva
1. Sube `<Version>` en `src\NitoAseo\NitoAseo.csproj` (por ejemplo `1.0.0-beta.2`) y añade lo nuevo a `NOTAS-DE-VERSION.md`.
2. Ejecuta `.\Publicar-beta.ps1`. Necesitas el SDK de .NET 10 e Inno Setup 6 (`winget install JRSoftware.InnoSetup`).
3. En GitHub → Releases → «Draft a new release»: etiqueta `v1.0.0-beta.2`, marca «Set as a pre-release»
   y sube los archivos de `Publicacion\` (instalador, zip y SHA256SUMS.txt).
4. Los testers verán el aviso «Nueva versión» y, al instalar encima, se conservan sus ajustes.

### Invitar testers (repo privado)
GitHub → repositorio Nito-Aseo → Settings → Collaborators → «Add people». Cada amigo necesita una cuenta de GitHub
(gratis). Con acceso, ve el código y las descargas en la pestaña Releases.

### Firma digital (opcional)
Sin firma, Windows muestra «Windows protegió tu PC» (Más información → Ejecutar de todas formas). Para quitar ese aviso
hace falta un certificado de firma de código (de pago, y pide verificar tu identidad), por ejemplo Azure Artifact Signing
o un certificado de una autoridad como Certum o Sectigo. Con el certificado instalado en Windows, define su huella SHA1:
```
$env:NITOASEO_CERT_SHA1 = "HUELLA_DEL_CERTIFICADO"
.\Publicar-beta.ps1
```
y el script firma el exe y el instalador con signtool (Windows SDK) y sello de tiempo.

### Reinstalar tras la prueba de autodesinstalación
`Reinstalar-NitoAseo.cmd` devuelve los ajustes desde `respaldo\` y reinstala la copia de prueba.
