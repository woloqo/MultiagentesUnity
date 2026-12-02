# John Deere — Visualización 3D de tractores autónomos

Proyecto Unity que representa en tiempo real una simulación multiagente de siembra autónoma. Tres tractores trabajan en un campo con obstáculos, recursos limitados y estaciones de abastecimiento. Unity presenta el escenario, las animaciones, los recursos y las métricas del episodio, mientras que Python calcula todas las decisiones de los agentes.

El motor de simulación se encuentra en [tractoresEmulador](https://github.com/clarisabazalduatec/tractoresEmulador). Ambos repositorios forman parte del reto académico John Deere de sistemas multiagente.

## Índice

- [Características](#características)
- [Arquitectura y responsabilidades](#arquitectura-y-responsabilidades)
- [Requisitos e instalación](#requisitos-e-instalación)
- [Iniciar el servidor Python](#iniciar-el-servidor-python)
- [Ejecutar la escena](#ejecutar-la-escena)
- [Manual de usuario](#manual-de-usuario)
- [Algoritmos y políticas de simulación](#algoritmos-y-políticas-de-simulación)
- [Implementación de la visualización](#implementación-de-la-visualización)
- [Protocolo HTTP](#protocolo-http)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Verificación y solución de problemas](#verificación-y-solución-de-problemas)
- [Limitaciones y recursos de terceros](#limitaciones-y-recursos-de-terceros)

## Características

- Campo agrícola 15 × 15 y tres tractores representados mediante modelos 3D.
- Obstáculos, estaciones de combustible y semillas sincronizados con el modelo Python.
- Visualización de las celdas sembradas mediante prefabs de semillas, sin duplicados por celda.
- Panel de configuración de densidad de obstáculos entre 0 % y 30 %, posiciones iniciales fijas o aleatorias, iluminación diurna o nocturna.
- Panel de métricas con cobertura, tick, recursos individuales, arquitectura, semilla, estado de Q-learning, colisiones y acciones rechazadas.
- Reproducción automática, pausa, avance manual, reinicio reproducible y velocidad visual de 0.25 a 5 ticks/s.
- Cinco vistas de cámara: orbital, panorámica y seguimiento individual de T1, T2 y T3.
- Entorno decorativo con cielo, vegetación, fauna, lago y efectos de iluminación. Estos elementos no son agentes del sistema agrícola ni modifican el modelo Python.

## Arquitectura y responsabilidades

El sistema separa la simulación de la presentación. La escena Unity no es un segundo simulador: se limita a consumir y representar el estado autoritativo del backend.

```mermaid
flowchart LR
    P[Usuario y panel IMGUI] --> B[FarmSimulationBridge]
    B <-->|HTTP JSON| H[Servidor Python]
    H --> M[FarmModel AgentPy]
    M --> A[Agentes, A*, Blackboard y Q-learning]
    A --> W[WorldState]
    W --> H
    B --> T[Transformaciones de tractores]
    B --> F[Obstáculos, estaciones y semillas]
    B --> P
    C[Cámaras e iluminación] --> F
```

| Responsabilidad | Python | Unity |
|---|---|---|
| Generar mapa y posiciones iniciales | Sí | Representa el snapshot |
| Seleccionar tareas y planificar rutas | Sí | No |
| Coordinar recursos y movimientos | Sí | No |
| Aplicar Q-learning | Sí | No |
| Validar colisiones y siembra | Sí | No |
| Avanzar el modelo un tick | Sí, al recibir la solicitud | Solicita el avance |
| Animar y representar movimientos | No | Sí |
| Mostrar métricas | Las calcula | Las presenta |
| Iluminación y cámaras | No | Sí |

Python controla el tiempo discreto de la simulación. Unity controla cuándo solicita un paso y cómo anima visualmente la transición. Cambiar la velocidad de reproducción no altera las reglas ni los costes de un tick.

## Requisitos e instalación

### Software

| Componente | Versión / requisito |
|---|---|
| Unity Editor | **6000.6.8f1**, según `ProjectSettings/ProjectVersion.txt` |
| Unity Hub | Recomendado para abrir e instalar el Editor |
| Universal Render Pipeline (URP) | 17.6.0, declarado en `Packages/manifest.json` |
| ProBuilder | 6.1.4 |
| Input System | 1.20.1 |
| Git | Para clonar y actualizar repositorios |
| Python | 3.12 recomendado para ejecución nativa del backend |
| Docker y Docker Compose v2 | Alternativa para el backend |
| Cuenta Unity | Necesaria para obtener los assets externos |

Los paquetes Unity se resuelven desde el manifiesto del proyecto. No instalar manualmente otras versiones de URP si no es necesario. Usar el Editor indicado para evitar migraciones involuntarias de escenas y materiales.

### 1. Clonar ambos repositorios

```sh
git clone https://github.com/woloqo/MultiagentesUnity.git
git clone https://github.com/clarisabazalduatec/tractoresEmulador.git
```

Organización recomendada:

```text
workspace/
├── MultiagentesUnity/
└── tractoresEmulador/
```

No se necesita que ambos repositorios estén anidados: la comunicación ocurre por HTTP y no depende de rutas relativas entre proyectos.

### 2. Abrir el proyecto en Unity

1. Instalar Unity Hub y el Editor 6000.6.8f1, con los módulos de compilación apropiados para el sistema operativo si se necesita generar un ejecutable.
2. En Unity Hub, usar **Add / Add project from disk** y seleccionar la carpeta `MultiagentesUnity` (la que contiene `Assets`, `Packages` y `ProjectSettings`).
3. Abrir el proyecto con el Editor indicado.
4. Permitir que Unity resuelva los paquetes, importe los recursos y compile los scripts.
5. Importar los assets de terceros antes de verificar la escena principal.

### 3. Importar assets de Unity Asset Store

Los archivos originales de varios paquetes externos no se redistribuyen en el repositorio público. La escena conserva referencias mediante GUID. Cada colaborador debe obtener los paquetes desde su propia cuenta e importar los archivos originales con sus `.meta`.

Abrir **Window > Package Manager > My Assets**. Descargar e importar selectivamente:

| Paquete | Archivos requeridos en la escena principal |
|---|---|
| [Farm Life Lite: Free Animated Low Poly Farm Animals](https://assetstore.unity.com/packages/3d/characters/animals/farm-life-lite-free-animated-low-poly-farm-animals-chicken-goat-418282) | Carpetas `Chicken` y `Goat` completas; `Scripts/AnimalCoat.cs` y `Scripts/Backrock.FarmLife.asmdef` y sus dependencias |
| [Fantasy Skybox FREE](https://assetstore.unity.com/packages/2d/textures-materials/sky/fantasy-skybox-free-18353) | `Panoramics/FS002/FS002_Day.mat` y `FS002_Day.png` |
| [Low poly Trees and other nature](https://assetstore.unity.com/packages/3d/vegetation/trees/low-poly-trees-and-other-nature-175336) | `Materials/LowpolyMaterial.mat`, `Materials/nature.png`, modelos y prefabs `Birch2_summer`, `Bush1_summer`, `Bush2_summer`, `Tree1_summer`, `Tree3_summer` y `Tree5_summer` |

Para la escena adicional `SampleScene_ObstaculosDemo.unity`, consultar además [3D Low-Poly Rocks](https://assetstore.unity.com/packages/3d/vegetation/3d-low-poly-rocks-400552) y el paquete de vegetación anterior.

Conservar la estructura original y los metadatos. No regenerar manualmente GUID ni sustituir archivos `.meta` por otros si aparecen referencias faltantes. Consultar [ASSET_STORE_DEPENDENCIES.md](ASSET_STORE_DEPENDENCIES.md) para la importación detallada y las condiciones de uso. La selección reduce los archivos importados, no necesariamente el tamaño de la descarga.

## Iniciar el servidor Python

Unity requiere el backend en ejecución. El demo antiguo de `ServidorPython/api_unity.py` no es el motor actual: representaba rutas predefinidas y avanzaba mediante una ruta GET antigua. Utilizar `src.unity_server` del repositorio `tractoresEmulador`.

### Opción A: Docker (recomendada para la demostración)

En una terminal situada en el repositorio Python:

```sh
cd tractoresEmulador
docker compose up -d --build
docker compose ps
curl -s http://127.0.0.1:8000/health
```

El Dockerfile utiliza Python 3.12-slim. El servicio escucha dentro del contenedor en `0.0.0.0:8000` y Compose lo publica en el loopback del host. La versión actual carga automáticamente las tablas Q-learning incluidas e inicia un episodio Improved con densidad 10 %, semilla 0 e inicios fijos.

Para actualizar el código Python en el contenedor:

```sh
docker compose up -d --build --force-recreate
```

Para detenerlo:

```sh
docker compose down
```

### Opción B: Python nativo en Linux/macOS

```sh
cd tractoresEmulador
python3 -m venv .venv
source .venv/bin/activate
python -m pip install -r requirements-unity.txt
python -m src.unity_server --architecture improved --density 0.10 --seed 0 --q-policies config/qlearning_demo_policies.json
```

Con Fish, sustituir la activación por `source .venv/bin/activate.fish`. En Arch Linux no es necesario instalar paquetes globalmente.

### Opción C: Windows

Ejecutar `run_unity_demo.bat` desde la raíz del repositorio Python. El lanzador prepara el entorno virtual, instala las dependencias necesarias si corresponde y carga las tablas entrenadas. Mantener abierta la ventana del servidor.

También se puede iniciar manualmente desde PowerShell:

```powershell
cd tractoresEmulador
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements-unity.txt
.\.venv\Scripts\python.exe -m src.unity_server --architecture improved --density 0.10 --seed 0 --q-policies config/qlearning_demo_policies.json
```

La dirección predeterminada es `http://127.0.0.1:8000`. Consultar el [README del motor Python](https://github.com/clarisabazalduatec/tractoresEmulador) para parámetros, experimentos y algoritmos completos.

## Ejecutar la escena

1. Verificar que el servidor Python esté activo.
2. Abrir `Assets/Scenes/SampleScene.unity` en Unity.
3. En la jerarquía, localizar `ConexionPython`, que contiene `FarmSimulationBridge` y el panel de configuración asociado.
4. En el Inspector verificar `serverUrl` (por defecto `http://127.0.0.1:8000`) y las referencias a los tres tractores y al prefab de semillas. Conservar las referencias ya configuradas de la escena.
5. Pulsar **Play** y elegir cómo iniciar el episodio.

Para trabajar en dos computadoras distintas, configurar una dirección alcanzable por Unity y hacer que Python escuche en una interfaz accesible. El Compose existente solo publica en loopback y requiere adaptación explícita si se utiliza una red. No exponer esta API directamente a Internet: no cuenta con autenticación ni TLS.

### Generar una compilación de escritorio (opcional)

En Unity, abrir **File > Build Profiles**, seleccionar una plataforma de escritorio para la que se haya instalado soporte, agregar o habilitar `SampleScene.unity` en la lista de escenas y generar el build. Iniciar el backend antes de abrir el ejecutable. Estos pasos son orientativos: no se incluye aquí una garantía de builds independientes comprobados para todas las plataformas.

## Manual de usuario

### Panel inicial

| Control | Descripción |
|---|---|
| Densidad de obstáculos | Slider de 0 % a 30 %, en incrementos de 1 % |
| Posiciones fijas | Coordenadas iniciales configuradas por Python |
| Posiciones aleatorias | Coordenadas válidas generadas por Python con la semilla del episodio |
| Día / Noche | Iluminación local de la escena, si está asignado el componente |
| Iniciar episodio | Solicita un reset nuevo en Improved con Q-learning y una semilla aleatoria |
| Conectar con episodio activo | Lee el escenario existente sin reiniciarlo y comienza su reproducción si sigue activo |

**Semilla del episodio:** la versión actual del panel principal `FarmSimulationUI` genera un entero aleatorio entre 0 y 99999 al pulsar Iniciar. No incluye un campo manual de semilla ni un selector de arquitectura o Q-learning. El bridge contiene una interfaz interna alternativa con algunos de esos controles, pero está desactivada cuando el panel externo está activo. Para seleccionar parámetros específicos, utilizar el procedimiento por API de la siguiente sección.

### Panel de métricas

Durante la ejecución se muestran los datos del snapshot de Python:

- Tick y cobertura de las celdas sembrables.
- Estado de reproducción y de conexión; escenario completado o límite de ticks alcanzado.
- Densidad, semilla, arquitectura, modo de inicio y estado de Q-learning.
- Dimensiones del campo, obstáculos y cantidad de celdas sembrables.
- Modo, posición, dirección, combustible y semillas de cada tractor.
- Colisiones y acciones rechazadas.

Los valores son datos de la simulación, no mediciones del motor de física de Unity. **Ocultar** esconde el panel; **Mostrar métricas** lo recupera.

### Reproducción

| Control | Comportamiento |
|---|---|
| Pausar | Deja de solicitar ticks automáticamente |
| Reanudar | Retoma las solicitudes automáticas |
| Avanzar un tick | Disponible en pausa y mientras el episodio no haya terminado |
| Reiniciar | Envía un reset con densidad, semilla, modo, arquitectura y Q del episodio vigente |
| Ajustes | Pausa la reproducción y vuelve a la configuración |
| Velocidad visual | 0.25 a 5 ticks/s; no altera el algoritmo |

Una solicitud ya en curso puede finalizar después de pausar. El bridge procesa reinicios pendientes antes de continuar con el episodio previo. Si el escenario ya terminó, conectar muestra su último estado; iniciar o reiniciar crea otro episodio.

### Cámaras e iluminación

La cámara orbital permite observar el campo desde distintos ángulos; la vista panorámica facilita revisar la cobertura y la distribución de obstáculos; las vistas T1/T2/T3 siguen individualmente a los tractores. Los controles de cámara son independientes de los controles de reproducción.

El modo nocturno cambia el cielo y ambiente, enciende las torres de iluminación y los faros. El lago y la fauna utilizan animaciones locales. Ninguna de estas opciones cambia la semilla, las rutas, la energía ni la cobertura.

### Reproducir una semilla exacta o comparar arquitecturas

Con Unity sin reproducir otro episodio, crear el escenario por HTTP desde una terminal (Fish/Bash/Zsh):

```sh
curl -s -X POST http://127.0.0.1:8000/reset \
  -H 'Content-Type: application/json' \
  -d '{"density":0.30,"seed":71812,"start_mode":"random","q_learning":true,"architecture":"improved"}'
```

En Windows PowerShell:

```powershell
$body = @{density=0.30; seed=71812; start_mode='random'; q_learning=$true; architecture='improved'} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://127.0.0.1:8000/reset -ContentType 'application/json' -Body $body
```

En el panel inicial elegir **Conectar con el episodio activo de Python**, no Iniciar episodio. Iniciar generaría una semilla distinta. Para comparar Improved sin aprendizaje, cambiar `q_learning` a `false`; para Baseline, cambiar además `architecture` a `baseline`. La misma semilla, densidad y modo de inicio conservan el mapa e inicios bajo la misma versión de Python y configuración. Reiniciar desde el HUD conserva los parámetros del episodio activo.

## Algoritmos y políticas de simulación

Los siguientes algoritmos se ejecutan exclusivamente en Python; Unity representa sus efectos.

### Campo y recursos

El campo lógico consta de 225 celdas. Las estaciones G `(14,4)` y S `(14,10)` no son sembrables. Cada tractor comienza con 80 unidades de combustible y 30 semillas, según `config/params.yaml` del backend. Avanzar cuesta 1 unidad y cambiar de orientación agrega 0.5. Sembrar consume una semilla; una espera cuesta nominalmente 0.1 unidades, salvo cuando consumirlas comprometería el retorno mínimo a G.

### Generación del mapa y planificación

Python genera obstáculos aleatorios reproducibles y comprueba conectividad mediante BFS. Los inicios aleatorios se seleccionan entre celdas transitables accesibles desde las estaciones.

A* busca rutas cardinales sobre estados `(fila, columna, dirección)`, usando coste de movimiento y giro y una heurística Manhattan:

```math
f(n)=g(n)+c_{move}(|r-r_g|+|c-c_g|)
```

Improved intenta evitar la ocupación dinámica y utiliza una búsqueda estática alternativa si no encuentra ruta. Dijkstra calcula costes mínimos de retorno y abastecimiento; BFS también sirve como comparación de rutas sin penalización de giro. El barrido inicial divide el campo en franjas de columnas con orden zigzag. En baseline las franjas permanecen fijas; en Improved son la base del reparto dinámico. Unity no ejecuta NavMesh, A* ni otro planificador para decidir los movimientos agrícolas.

### Arquitecturas

| Baseline | Improved |
|---|---|
| Cada agente trabaja su franja | Asignación inicial por franja y redistribución dinámica |
| Recarga reactiva de gasolina y semillas agotadas | Regreso anticipado y protección energética |
| A* sin coordinación de intenciones | A* y coordinación mediante Blackboard |
| El modelo permite y contabiliza colisiones | El modelo intenta prevenir conflictos |

El Blackboard mantiene propietarios de celdas pendientes, reservas, cesiones y prioridades. Cuando una celda queda sin asignar, la oferta de un agente combina el coste de ruta con `0.35 × tareas asignadas`. El tractor disponible sin trabajo puede tomar parte de las tareas del más cargado. Los conflictos de destino se resuelven dando preferencia a la salida de G después de recargar, objetivo G, menor reserva energética y menor ID.

La política de combustible precede a la de semillas. Antes de autorizar un movimiento se comprueba que el tractor disponga de energía para el paso y el regreso a G, incluyendo margen cuando corresponde. El motor Python aplica una validación final independiente. El tránsito directo a celdas ocupadas y los intercambios de posiciones se filtran mediante las reglas de coordinación.

### Aprendizaje por refuerzo

Q-learning modifica únicamente la decisión de reabastecimiento de semillas. Cada tractor tiene una tabla que estima la utilidad de `continuar` frente a `reabastecer`. Su estado discreto contiene semillas restantes, coste a S y tareas pendientes:

```text
estado = (min(semillas,10), min(floor(coste_a_S/5),4), min(floor(pendientes/10),4))
```

La consulta se realiza con cinco semillas o menos, más tareas pendientes que semillas y un cambio en el nivel de semillas desde la última decisión (o nivel cero). Con cero semillas se fuerza el abastecimiento. La recompensa combina producción, duración y energía:

```math
r=5\Delta S-0.1\Delta t-0.05\Delta E
```

El motor actualiza la tabla durante entrenamiento con la regla tabular Q-learning, descontando el retorno futuro con γ elevado a la duración de la decisión. Los valores predeterminados de entrenamiento son α=0.2, γ=0.9 y ε=0.1. El servidor utiliza las tablas incluidas en modo evaluación, sin exploración ni actualización de sus valores. No se entrena dentro de Unity y no es necesario volver a entrenar para ejecutar la demostración.

### Recuperación de bloqueos

La versión reciente del backend incluye un mecanismo condicional: tras cuatro ticks consecutivos en los que todas las acciones aprobadas son de espera y quedan tareas pendientes, si G está libre y algún tractor necesita combustible, el Blackboard puede permitir temporalmente el tránsito excepcional hacia G. Se conservan las validaciones energéticas y de ocupación y se mantiene la restricción de usar G como celda de cesión para agentes que no van a recargar.

Este mecanismo reduce la congestión de ciertos escenarios, sin garantizar ausencia universal de bloqueos. En la evaluación local del equipo, la semilla 71812 con 30 % de obstáculos, inicios aleatorios y Q-learning pasó de 877 a 460 ticks, con una espera simultánea máxima de 428 a 4 ticks y cobertura completa. Son resultados de desarrollo, no mediciones nuevas de la interfaz Unity.

## Implementación de la visualización

### Conversión de coordenadas

El modelo utiliza `(row, col)` y Unity utiliza ejes tridimensionales. El bridge transforma una celda así:

```csharp
Vector3 destination = new Vector3(tractor.col, target.position.y, tractor.row);
```

Se conserva la altura del tractor; una unidad horizontal corresponde a una celda. Por ejemplo, G `(14,4)` se ubica en `x=4, z=14` y S `(14,10)` en `x=10, z=14`.

| Dirección Python | Vector Unity |
|---|---|
| N | `Vector3.back` (-Z) |
| S | `Vector3.forward` (+Z) |
| E | `Vector3.right` (+X) |
| O | `Vector3.left` (-X) |

La orientación se calcula mediante `Quaternion.LookRotation`, con `headingOffsetY = -90` por defecto para compensar el eje frontal del modelo 3D.

### Interpolación de movimiento

El primer snapshot posiciona los tractores directamente en el estado inicial. Para snapshots posteriores, `MoverConCurva` interpola la transición usando una corrutina: aplica `Mathf.SmoothStep` al progreso normalizado, gira mediante `Quaternion.Slerp` durante la primera parte y después desplaza mediante `Vector3.Lerp`.

```text
u = SmoothStep(0, 1, elapsed / duration)
rotación = Slerp(rotaciónInicial, rotaciónFinal, clamp(2u))
posición = Lerp(posiciónInicial, posiciónFinal, clamp(2u-1))
```

La duración se calcula como `max(0.05, secondsPerTick × 0.8)`. Al finalizar se asignan explícitamente la posición y rotación objetivo. Las corrutinas anteriores se detienen al recibir nuevas transiciones. Esto es una interpolación visual y no una nueva búsqueda de trayectoria ni un modelo de cinemática real. Existen scripts de movimientos experimentales en el repositorio, pero no deben confundirse con el mecanismo activo del bridge.

### Sincronización del escenario

`SincronizarCampo` utiliza las rocas y estaciones recibidas en el snapshot. Se eliminan o desactivan representaciones de episodios anteriores y se crean los objetos necesarios mediante `FarmObstacleVisuals`. Las estaciones de Python no pueden contener obstáculos; el bridge registra un error si recibe uno allí.

`MostrarSemillas` busca la celda `Celda_fila_columna`, obtiene su altura superficial y crea el prefab de semillas. Un diccionario indexado por coordenadas impide duplicar modelos al volver a recibir una celda ya sembrada. Los colliders de estos elementos decorativos se deshabilitan; en un reset se limpian los modelos de semillas anteriores.

### Cámara y entorno

`FarmCameraViews` gestiona las distintas vistas y actualiza la cámara respecto al campo o tractor seleccionado. `FarmDayNightLighting` cambia la iluminación local. `FarmPondDucks` controla la animación de la familia de patos. El shader URP `Farm/Lake Water` representa ondas y efectos de superficie. Las rocas generadas visualmente y los elementos decorativos no deciden qué celdas son transitables: esa información procede de Python.

## Protocolo HTTP

`FarmSimulationBridge` utiliza `UnityWebRequest` y `JsonUtility` para enviar solicitudes y deserializar snapshots. La API predeterminada es `http://127.0.0.1:8000` y está implementada con la biblioteca estándar HTTP de Python.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/health` | Disponibilidad del servicio |
| GET | `/state` | Estado actual sin avance |
| POST | `/reset` | Nuevo escenario y snapshot real de tick 0 |
| POST | `/step` | Un tick de avance, o estado final si terminó |

```mermaid
sequenceDiagram
    participant UI as Panel Unity
    participant B as FarmSimulationBridge
    participant P as Servidor Python
    UI->>B: Iniciar episodio
    B->>P: POST /reset (configuración)
    P-->>B: Snapshot tick 0
    B->>P: GET /state
    P-->>B: Snapshot tick 0
    loop Mientras esté activo y se solicite avance
        B->>P: POST /step
        P-->>B: Snapshot siguiente
        B->>B: Actualizar campo, tractores y métricas
    end
```

**Conectar** comienza mediante `GET /state`, sin reset. El servidor mantiene una sola sesión; no usar otro cliente para avanzar o resetear durante una demostración, salvo que se quiera modificar deliberadamente el episodio compartido.

### Ejemplo de solicitud de reset

```json
{
  "density": 0.05,
  "seed": 37,
  "start_mode": "random",
  "q_learning": true,
  "architecture": "improved"
}
```

La densidad se expresa como fracción, no porcentaje entero. `start_mode` admite `fixed` y `random`; `architecture`, `baseline` e `improved`; Q-learning solo es válido con Improved. Los campos omitidos conservan la configuración de sesión, excepto la semilla, que se genera aleatoriamente si se omite.

### Estructura del snapshot

Los DTO C# definidos en `FarmSimulationBridge.cs` representan el esquema JSON de Python:

| Tipo / campo | Información |
|---|---|
| `FarmSnapshotData` | Versión del esquema, escenario, tick, flags de finalización y datos del mundo |
| `FarmScenarioData` | Arquitectura, densidad, semilla, modo de inicio y Q-learning |
| `FarmFieldData` | Dimensiones, orden de coordenadas, obstáculos, estaciones, celdas sembrables |
| `FarmGridCellData` | Fila y columna |
| `FarmTractorData` | ID, fila, columna, dirección, semillas, combustible y modo |
| `FarmMetricsData` | Cobertura porcentual, colisiones y acciones rechazadas |
| `FarmResetRequestData` | Parámetros enviados para crear un episodio |
| `FarmErrorData` | Mensaje de error HTTP del backend |

`planted` es el conjunto acumulado de celdas sembradas, no solo las modificaciones del último tick. El bridge comprueba que la respuesta tenga campo y tractores; si falla la conexión o el JSON es inválido, muestra el error y detiene el flujo correspondiente. La API indica por separado `complete` (cobertura completa) y `finished` (episodio detenido por finalización o límite).

## Estructura del proyecto

```text
MultiagentesUnity/
├── Assets/
│   ├── Scenes/
│   │   ├── SampleScene.unity
│   │   └── SampleScene_ObstaculosDemo.unity
│   ├── Scripts/
│   │   ├── FarmSimulationBridge.cs
│   │   ├── FarmSimulationUI.cs
│   │   ├── FarmCameraViews.cs
│   │   ├── FarmObstacleVisuals.cs
│   │   ├── FarmDayNightLighting.cs
│   │   ├── FarmPondDucks.cs
│   │   ├── GeneradorTerreno.cs
│   │   ├── GeneradorObstaculos.cs
│   │   └── ...
│   └── Environment/
├── Packages/
│   └── manifest.json
├── ProjectSettings/
│   └── ProjectVersion.txt
├── ServidorPython/              # Demo anterior, no backend activo
├── ASSET_STORE_DEPENDENCIES.md
├── INTEGRACION_PYTHON.md
└── UNITY_UI_GUIDE.md
```

| Script principal | Responsabilidad |
|---|---|
| `FarmSimulationBridge.cs` | HTTP, DTO, estado recibido, reset y control de ticks, sincronización visual |
| `FarmSimulationUI.cs` | Panel IMGUI externo de configuración, HUD, métricas y reproducción |
| `FarmCameraViews.cs` | Vistas orbital, panorámica y seguimiento |
| `FarmObstacleVisuals.cs` | Representación visual de rocas y estaciones |
| `FarmDayNightLighting.cs` | Iluminación de día/noche |
| `FarmPondDucks.cs` | Animación decorativa de fauna del lago |

El repositorio también contiene scripts de comunicación, terreno, movimiento recto, curvas y splines de etapas anteriores (`ComunicacionPython.cs`, `MovimientoTractor.cs`, `MovimientoCurvo.cs`, `HermiteSplineMovement.cs`, `NURBSMovement.cs`, `ParametricMovement.cs`, entre otros). No utilizar esos componentes como un segundo controlador de los tractores de la simulación activa. El bridge deshabilita los componentes de movimiento recto y curvo locales en los tractores que controla.

## Verificación y solución de problemas

### Prueba funcional recomendada

1. Iniciar Python y verificar `/health`.
2. Preparar mediante `/reset` un escenario Improved con 5 % de obstáculos, semilla 37, inicios aleatorios y Q-learning.
3. Comprobar en el JSON que `tick` sea 0 y existan tres tractores en posiciones distintas.
4. Abrir Unity y conectar con el episodio activo; verificar que semilla y densidad coincidan.
5. Pausar; verificar que el tick permanezca estable después de terminar cualquier solicitud en curso.
6. Avanzar manualmente un tick y comprobar que el estado se actualice.
7. Verificar modelos de semillas, obstáculos y estaciones; revisar que no aparezcan duplicados.
8. Cambiar cámaras e iluminación, reanudar y reiniciar para verificar que la configuración se conserve.

Para comprobar el backend sin Unity:

```sh
curl -s http://127.0.0.1:8000/health
curl -s http://127.0.0.1:8000/state
```

Si se dispone de `jq`:

```sh
curl -s http://127.0.0.1:8000/state | jq '.scenario, .tick, .metrics'
```

Las pruebas automatizadas del motor se ejecutan en el repositorio Python con `python -m pytest -q`; no equivalen a pruebas de compilación o renderizado en Unity.

| Problema | Solución |
|---|---|
| Connection refused | Verificar servidor, `/health`, puerto y `serverUrl` del Inspector |
| HTTP 404 en `/reset` | Asegurarse de ejecutar `src.unity_server` y no el demo antiguo |
| HTTP 400 al iniciar | Revisar parámetros y disponibilidad de tablas Q-learning |
| El episodio conectado ya terminó | Pulsar Iniciar o Reiniciar para generar otro episodio |
| No coincide la semilla solicitada | Preparar `/reset` y elegir Conectar; no Iniciar |
| Los tractores parecen congelados | Comprobar pausa, solicitudes HTTP, ticks y cobertura; puede ser congestión del modelo |
| Python devuelve resultados antiguos | Reconstruir Docker después de modificar `src/` o `config/` |
| Texturas rosas o modelos faltantes | Revisar URP, assets externos y GUID; importar las dependencias indicadas |
| Semillas no visibles | Comprobar `seedPrefab`, nombres de celdas y referencias del bridge |
| Movimiento extraño | Revisar referencias de tractores, `headingOffsetY` y que no haya controladores locales simultáneos |
| La simulación funciona pero el panel es pequeño | Ajustar tamaño de la ventana Game; el panel aplica escalado según resolución |

## Limitaciones y recursos de terceros

- Unity es una representación visual discreta, no un simulador físico de maquinaria agrícola real.
- El estado de Python es autoritativo; la interpolación puede mostrar temporalmente posiciones intermedias no representadas por una celda lógica.
- La conectividad y el rendimiento dependen de la instancia Python, las políticas y los parámetros. Q-learning no garantiza una mejora en todas las semillas.
- La API es local y de sesión única; varios clientes comparten el mismo episodio.
- El panel principal está orientado a tres tractores, campo de 15 × 15 e Improved con Q-learning. Cambiar el tamaño del campo o la cantidad de agentes puede requerir adaptar modelos, HUD y referencias de escena.
- La selección manual de semillas y arquitecturas en el panel principal no está implementada en esta revisión; se utiliza la API para reproducir escenarios específicos.
- Los assets externos deben obtenerse desde Unity Asset Store conforme a sus condiciones. No redistribuir paquetes originales si su licencia no lo permite. Ver [EULA](https://unity.com/legal/as-terms) y [FAQ](https://assetstore.unity.com/browse/eula-faq).
- No confundir los resultados históricos del motor con garantías de estabilidad para todas las configuraciones o plataformas Unity.

## Documentación y contribuciones

- [Dependencias de Asset Store](ASSET_STORE_DEPENDENCIES.md)
- [Integración Python](INTEGRACION_PYTHON.md)
- [Guía de interfaz](UNITY_UI_GUIDE.md)
- [Motor de simulación y experimentos](https://github.com/clarisabazalduatec/tractoresEmulador)

Conservar los archivos `.meta` de recursos propios y referencias. No versionar `Library/`, cachés, temporales ni compilaciones innecesarias. Antes de publicar cambios, comprobar que el proyecto compile y que el contrato de snapshots siga siendo compatible con Python. Si los documentos auxiliares describen controles de interfaz de versiones anteriores, verificar el comportamiento real de `FarmSimulationUI.cs`.

Revisión del código de referencia: [`9054b5c`](https://github.com/woloqo/MultiagentesUnity/commit/9054b5ccfac0cf8dc80d8096621c6e3d9872b5a7). Backend de referencia: [`adc07c1`](https://github.com/clarisabazalduatec/tractoresEmulador/commit/adc07c1ea3ae4c5239b6b48e6bc2462afc432c6b).
