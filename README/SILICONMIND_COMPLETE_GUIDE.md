# SiliconMind AI — Chip Simulator
### Complete Unity Project Guide
**All C# · Zero Python · Zero External Processes**

---

## YOUR VISION — IMPLEMENTED

This document maps every step of your vision to the exact scripts and
Unity scene objects that implement it.

```
YOUR STEP                          SCRIPT(S)                         SCENE
─────────────────────────────────────────────────────────────────────────────
1. Splash screen (5s)              SM_SplashScreen.cs                SplashScene
   Login / Sign Up                 SM_AuthScreen.cs                  AuthScene
2. Scratch or 6 templates          SM_MainMenu.cs                    MainMenuScene
                                   TemplateLoader.cs
3. Drag Blender components         ComponentSystem.cs                EditorScene
   Silicon green plate                BoardAndCamera.cs (BoardManager)
   Add connections                 ConnectionManager.cs
   Select → Lock/Delete/Rotate     ComponentSystem.cs (ComponentToolbar)
   Clone icon above                ComponentSystem.cs (ComponentToolbar)
4. Scroll to delete floor          BoardAndCamera.cs (BoardManager)
5a. Build & Optimize Routes        RouteBuilderAI.cs + GNNOptimizer.cs
5b. Run Simulation                 FullSimulationManager.cs
    Duration/Load/Power inputs     SM_EditorHUD.cs (SimInputBar)
    Performance graph + GNN        SimulationSystem.cs + GNNOptimizer.cs
6.  Caution on routes (congestion) CongestionSystem.cs
    Caution on components (temp)   TemperatureSystem.cs
    Fix symbol → AI fixes          TemperatureSystem.cs + PowerOptimizerSystem.cs
    GNN optimization               GNNOptimizer.cs
```

---

## FILE MAP — 22 C# SCRIPTS

```
SiliconMindAI_FINAL/
│
├── Scripts/
│   │
│   ├── Core/                          ← Data, registry, save/load
│   │   ├── SMDesignSystem.cs          ← ALL colours/fonts/timings (single source)
│   │   ├── DataModels.cs              ← UserSession, ChipProject, ChipConnection,
│   │   │                                 EditorContext, TemplateData
│   │   ├── ComponentRegistry.cs       ← ScriptableObject: prefabId → definition
│   │   ├── TemplateLoader.cs          ← 6 starter layouts pre-wired with components
│   │   └── ProjectSaveLoad.cs         ← JSON save/load + SceneBuilder
│   │
│   ├── Editor/                        ← 3D editor scene systems
│   │   ├── EditorManager.cs           ← Central orchestrator (singleton)
│   │   ├── BoardAndCamera.cs          ← Silicon board grid, Alt+Scroll resize,
│   │   │                                 orbit/pan/zoom camera, SelectionManager
│   │   ├── ComponentSystem.cs         ← Ghost-preview drag & drop, per-component
│   │   │                                 Lock/Delete/Rotate/Clone, floating toolbar
│   │   └── ConnectionManager.cs       ← LineRenderer wires, congestion colouring,
│   │                                     wire caution spawning
│   │
│   ├── AI/                            ← All AI — pure C#, no Python
│   │   ├── RouteBuilderAI.cs          ← A* pathfinding, 3 route variants,
│   │   │                                 frame-spread via coroutines
│   │   └── GNNOptimizer.cs            ← 2-layer Graph Convolutional Network,
│   │                                     message passing, risk scoring, suggestions
│   │
│   ├── Simulation/                    ← Runtime simulation systems
│   │   ├── FullSimulationManager.cs   ← MAIN: drives all 3 systems each tick
│   │   ├── SimulationSystem.cs        ← SimulationManager entry point +
│   │   │                                 ThermalMonitor + PerformanceGraph
│   │   ├── TemperatureSystem.cs       ← CMOS heat model, mesh colour overlay,
│   │   │                                 TempHUD panel, sparkline graph
│   │   ├── CongestionSystem.cs        ← Per-route congestion, floating ⚠ labels,
│   │   │                                 CongestionHUD panel, critical route list
│   │   └── PowerOptimizerSystem.cs    ← CMOS power model, voltage droop,
│   │                                     AI power gating, PowerTrace graph
│   │
│   └── UI/                            ← All screen UI (matches your mockups)
│       ├── SM_SplashScreen.cs         ← Screen 1: chip logo + scan ring + progress
│       ├── SM_AuthScreen.cs           ← Screen 2: Engineer Portal split layout
│       ├── SM_MainMenu.cs             ← Screen 3: hero card + 6 template cards
│       │   (+ SM_TemplateCard)
│       ├── SM_EditorHUD.cs            ← Screen 4: full HUD — palette, props panel,
│       │                                 sim input bar, build progress, GNN panel,
│       │                                 bottom stats, toast notifications
│       ├── LiveDashboardPanel.cs      ← Screen 6: live analytics dashboard,
│       │                                 performance trend chart, AI insights,
│       │                                 simulation legend overlay
│       └── SM_ExtraScreens.cs         ← Screens 7-9: GNN Report, Deploy Modal,
│                                         Success screen, CautionMarker billboard
│
└── README/
    └── SILICONMIND_COMPLETE_GUIDE.md  ← This file
```

---

## DESIGN SYSTEM COLOURS (from your mockup screens)

All defined in `SMDesignSystem.cs` — one file, one change updates everything.

| Name               | Hex       | Used for                              |
|--------------------|-----------|---------------------------------------|
| BgPrimary          | #0a0e1a   | Scene backgrounds                     |
| BgSecondary        | #0f1623   | Panel backgrounds                     |
| BgCard             | #111828   | Cards, input fields                   |
| BgPanel            | #0d131f   | Top/side bars                         |
| BgSurface          | #162032   | Hover states, grid lines              |
| AccentBlue         | #1d7fe5   | Buttons, active tabs, focus borders   |
| AccentBlueBright   | #00c2ff   | Graph highlights, metric peaks        |
| AccentBlueDim      | #1d7fe5 @15% | Filled areas, dim overlays          |
| StatusGreen        | #00c2a8   | STABLE, passed, cool temp, live dot   |
| StatusOrange       | #ff6b35   | Caution, ⚠ markers, thermal warning  |
| StatusRed          | #ef4444   | Critical congestion, critical temp    |
| StatusYellow       | #f59e0b   | Moderate congestion, warm temp        |
| TextPrimary        | #ffffff   | H1, H2, metric values                 |
| TextSecondary      | #94a3b8   | Labels, descriptions                  |
| TextMuted          | #475569   | Section headers, micro text           |
| SiliconGreen       | #165a2d   | Board tile colour A                   |
| SiliconGreenAlt    | #134e26   | Board tile colour B (checker)         |

---

## FONTS (Google Fonts — all free)

Download and drop into `Assets/Resources/Fonts/`, then create TMP Font Assets.

| Font file              | TMP Asset name            | Used for                        |
|------------------------|---------------------------|---------------------------------|
| Rajdhani-Bold.ttf      | Rajdhani-Bold SDF         | SILICONMIND AI title, large metrics |
| JetBrainsMono-Regular.ttf | JetBrainsMono SDF      | IDs, coordinates, values, mono  |
| Inter-Regular.ttf      | Inter-Regular SDF         | Body text, descriptions         |
| Inter-Medium.ttf       | Inter-Medium SDF          | Labels, palette items           |
| Inter-SemiBold.ttf     | Inter-SemiBold SDF        | Headings, button labels         |

---

## SCENES & BUILD ORDER

| Index | Scene          | Entry Script        | What happens                              |
|-------|----------------|---------------------|-------------------------------------------|
| 0     | SplashScene    | SM_SplashScreen     | 5s logo + progress bar → AuthScene        |
| 1     | AuthScene      | SM_AuthScreen       | Login / Sign Up → MainMenuScene           |
| 2     | MainMenuScene  | SM_MainMenu         | Choose template or blank → EditorScene    |
| 3     | EditorScene    | EditorManager       | Full 3D editor + simulation               |
| 4     | SuccessScene   | SM_SuccessScreen    | Deployment confirmation screen            |

---

## STEP-BY-STEP: YOUR VISION WIRED UP

### STEP 1 — Splash Screen (5 seconds)

**Script:** `SM_SplashScreen.cs`

What it does:
- Dark `#0a0e1a` background with subtle teal radial glow
- Chip icon scales in with cubic ease-out punch
- Scan ring rotates continuously (slow, subtle)
- "SILICONMIND AI" fades in — white + electric blue accent word
- "QUANTUM SIMULATION ENGINE" spaced letter-by-letter subtitle
- Progress bar fills over 5 seconds with cycling status messages:
  - "Initializing Neural Architecture..."
  - "Loading Simulation Engine kernels"
  - "Calibrating GNN inference nodes" etc.
- Percentage counter ticks up to 100%
- "V2.0.4 HYPERLINK SECURED" pill badge fades in at bottom
- Fades to black → loads AuthScene

**SplashScene hierarchy:**
```
SplashCanvas
  Background (Image, #0a0e1a, fullscreen)
  GlowRadial (Image, soft teal radial PNG, ~25% alpha, 800×800)
  LogoArea (260×260, centred, y=+60)
    ScanRing (Image, circle-outline sprite, AccentBlue 40%)  ← add CanvasGroup
    CrosshairH (Image, 200×1px, AccentBlue 30%)
    CrosshairV (Image, 1×200px, AccentBlue 30%)
    ChipIcon (Image, 64×64, chip sprite, AccentBlue)
  TitleGroup (y=–120)
    TitleText (TMP Rajdhani-Bold 48) "SILICONMIND <color=#1d7fe5>AI</color>"
    SubtitleText (TMP Rajdhani-Bold 13, #94a3b8, letter-spacing 6)
  ProgressGroup (w=400, y=–230)
    StatusRow → StatusDot (8px circle) + StatusText (TMP 13)
    SubStatusText (TMP 12, #94a3b8)
    ProgressTrack (Image, 400×3, #1a2a3a)
      ProgressFill (Image, Filled Horizontal, #1d7fe5)  pivot=(0,0.5)
    PercentText (TMP JetBrains 13, #1d7fe5, right-aligned)
  VersionBadge (pill, transparent bg, 1px #1d7fe5 border)
    VersionText "V2.0.4  HYPERLINK SECURED"
  FadeOverlay (Image, fullscreen, #0a0e1a, Raycast Target OFF)
```

---

### STEP 1b — Login / Sign Up (Engineer Portal)

**Script:** `SM_AuthScreen.cs`

What it does:
- Split layout: left 45% chip image panel, right 55% form
- Left panel: chip circuit board photo + "SiliconMind AI" logo + PERFORMANCE 10.4 TFLOPS / LATENCY 0.12 ms stats
- Right panel: "Engineer Portal" title + "Login" / "Sign Up" tab bar
  - Tab underline slides smoothly on switch
  - Login: Engineering ID field + Access Key field (password)
  - "Maintain secure session for 24 hours" checkbox
  - "Initialize Session →" full-width blue button
  - SSO Login | CLI Key corporate auth buttons
  - Input fields get blue border on focus, grey at rest
- Shake animation on wrong credentials
- Fades to MainMenuScene on success
- Auto-login if session already saved

---

### STEP 2 — New Project (Templates)

**Script:** `SM_MainMenu.cs` + `SM_TemplateCard`

What it does:
- "RECOMMENDED" hero card: "Start from Scratch" + [Create Blank Canvas →] + [Import Config]
- 3×2 grid of 6 premade templates:
  1. RISC-V Core (INDUSTRY STD badge, tags: 32-bit, Open Source)
  2. Memory Controller (DDR5, ECC)
  3. AI Accelerator (TRENDING badge, Systolic, TPU-like)
  4. IoT SoC (BLE 5.0, LPWA)
  5. High-Power GPU (SIMD, Compute)
  6. Custom ASIC (HDL-Ready, Verilog)
- Each card: hover lifts 1.02× + border turns AccentBlue
- Template layouts pre-wired in `TemplateLoader.cs`:
  - CPU: 4 cores → L2 cache → memory controller → PLL clock
  - Memory: 8 DRAM banks → row/column decoders
  - GPU: 6 shader modules → rasterizer → ROP → VRAM
  - IoT: ADC → MCU → RF transceiver + power manager
  - Neural: 4×4 systolic MAC array → accumulator
  - ASIC: AES engine + DSP + IO controller + SRAM

---

### STEP 3 — 3D Editor: Drag Components + Connections

**Scripts:** `ComponentSystem.cs`, `ConnectionManager.cs`, `BoardAndCamera.cs`

#### Silicon Green Board
- `BoardManager` creates a checker-pattern grid of tiles
- Colour A: `#165a2d`, Colour B: `#134e26`
- Grid snapping: components snap to nearest tile centre
- `SnapToGrid()` and `WorldToGrid()` utility methods

#### Dragging Blender Components onto the Board
- Left panel shows palette: PROCESSING UNITS / STORAGE & MEMORY / INPUT-OUTPUT / CLOCK & POWER
- Click a palette item → `ComponentPlacer.BeginPlacement(prefabId)`
- A ghost preview (transparent) follows the mouse
  - Green tint = valid placement over board
  - Red tint = invalid (off-board)
- Left-click = place component, snapped to grid
- Right-click or Escape = cancel
- Hold Shift = keep placing multiples
- Components load from `Assets/Resources/Components/{prefabId}.prefab`
  - Your Blender FBX files go here

#### Select a Component — Floating Toolbar
When you click a component, `SelectionManager` fires and `ComponentToolbar` appears:

```
        [ CLONE ]          ← above component (clone icon)

  [ LOCK ] [ DELETE ] [ ROTATE ]   ← below component
```

- **Lock:** toggles isLocked flag, component turns blue tint, all other actions blocked
- **Delete:** removes from scene + removes all wires connected to it
- **Rotate:** 90° clockwise around Y axis
- **Clone:** duplicates the component at +1,+1 offset, selects the clone
- Toolbar always faces the camera (LookAt), pulses gently
- Tooltip text appears for 1.5s on each action

#### Adding Connections (Wires)
- Click **Connect Mode** button in top bar
- Click component A → click component B → wire drawn
- Wire is a `LineRenderer` with 3 points (start → midpoint arc → end)
- Wire colour: gold `#e5b31d` at rest
- Exit connect mode: right-click or click the Connect button again

---

### STEP 4 — Delete Extra Silicon Floor (Scroll)

**Script:** `BoardAndCamera.cs` → `BoardManager`

- Hold **Alt + Scroll Up** → board grows by 1 tile in each dimension
- Hold **Alt + Scroll Down** → board shrinks by 1 tile (min 4×4, max 20×20)
- Board recentres after every resize
- Components on removed tiles are NOT deleted — they stay at their world positions

Camera controls (no modifier key needed):
- **Right Mouse + Drag** → orbit (pitch 10°–85°, free yaw)
- **Middle Mouse + Drag** → pan
- **Scroll Wheel** → zoom in/out (3–40 units)

---

### STEP 5a — Build & Optimize Routes

**Scripts:** `RouteBuilderAI.cs`, `GNNOptimizer.cs`

Click **"✦ Build & Optimize Routes"** in the top bar.

What happens (all pure C#, frame-spread via coroutines):
1. Build occupancy grid from all placed component positions
2. For **each connection** in the project:
   - Run A* pathfinding 3 times with different heuristic bias weights
   - Each produces a different candidate path
   - Score each path: `score = length + signalDelay` (lower = better)
   - GCN optimizer picks the best-scoring candidate
3. Update `ChipConnectionData.signalDelay` with route length × 0.1ns/cell
4. Progress bar fills as routes are built: "Routing 3/12..."

**GNN Route Optimization (pure C# GCN):**
- Node features: `[congestion, fanOut_norm, wireLen_norm, degree_norm]`
- 5 iterations of message-passing: `F_new[i] = 0.5 × self + 0.5 × avg(neighbours)`
- Risk score: `risk = congestion×2 + fanOut×0.8 + wireLen×1 + degree×0.3`
- Routes through high-risk nodes get penalised → A* avoids them

---

### STEP 5b — Run Simulation

**Scripts:** `FullSimulationManager.cs`, `SM_EditorHUD.cs`

Click **"▶ Run Simulation"** → the simulation input bar slides up from the bottom:

#### Inputs (bottom bar)
| Input | Control | Default |
|-------|---------|---------|
| Simulation Duration (ms) | Slider | 750 ms |
| Load / Data Flux (GB/s) | Text field | 45.2 |
| Power Supplied (V) | Text field | 3.3V |

Click **▶ Start** to begin.

#### What runs each tick (tickRate = 100ms, 3 ticks/frame max):

**Temperature model (per component):**
```
powerDissipation = nominalCurrent × powerSupplied / 1000
tempRise = powerDissipation × powerFactor × loadFactor × tick × 0.2
temperature = 25°C + tempRise + PerlinNoise(time, componentHash) × 5
```

**Congestion model (per route):**
```
congestion = loadFactor × 0.6 + PerlinNoise(time, connHash) × 0.4
```

**Power model (CMOS, per component):**
```
activityFactor = 0.5 × load + 0.3 × Perlin(time, compHash)
dynamicPower = activityFactor × C_eff × V² × freq
staticPower = Ileak × V          (Ileak = 2% of nominalCurrent)
voltageDroop = load × 0.05 × (dynPower / 10)
```

#### Performance Graph (corner overlay)
- `PerformanceGraph.cs` renders a Texture2D line graph
- X axis = simulation time, Y axis = throughput %
- `throughput = (1 - avgCongestion × 0.6) × loadFactor × 100`
- Graph fills from bottom with AccentBlueDim area
- Line drawn in AccentBlue using Bresenham algorithm
- Peak dot shown in AccentBlueBright
- GNN suggestions appear below graph when throughput < 60%:
  - "GNN: Reroute bus lines to lower-latency paths"
  - "GNN: Reduce clock 8% to ease congestion"
  - etc.

---

### STEP 6 — Caution Symbols, AI Fixes

#### Congestion Caution on Routes

**Script:** `CongestionSystem.cs`

- When `congestion > 0.85f` on any route:
  - Wire turns **red** (lerp from gold → red based on congestion value)
  - `FloatingRouteLabel` billboard spawns at the midpoint:
    ```
    ⚠  CONGESTION: PATH_A4F2   94%
    ```
  - Orange pill, always faces camera, gently floats up and down
- `CongestionHUDPanel` (left sidebar) shows:
  - Avg congestion bar (green → red)
  - Peak congestion bar
  - List of top critical routes with mini bars

#### Temperature Caution on Components

**Script:** `TemperatureSystem.cs`

- When `temperature > maxTemp × 0.85`:
  - `CautionMarker` billboard spawns above the component:
    ```
    ⚠  94°C
    (94% max)
    ```
  - Pulsing scale animation (±12% every 2 seconds)
  - Color: orange warning, red if over maxTemp
  - **[Fix]** button on the marker

- When `temperature > maxTemp × 0.90`:
  - Component mesh tints **red** via `TemperatureOverlay` (MaterialPropertyBlock)
  - No new materials created — zero GC

#### AI Fix — Click the Fix Button

When user clicks **[Fix]** on a thermal caution marker:
1. Component temperature reduced by 30%
2. Load is redistributed to connected neighbours (+4% each)
3. Caution marker is removed
4. Toast notification: "Thermal fix applied! (67°C)"

When user clicks **"✦ Fix All (AI)"** in the simulation bar:
1. `FullSimulationManager` → triggers `RouteBuilderAI.BuildRoutesCoroutine`
2. Re-routes all connections avoiding high-risk nodes
3. `PowerModel.ApplyPowerGating` → marks low-activity components, cuts dynamic power 95%
4. GNN re-runs → fresh suggestions panel populated

#### Power Optimizer Panel

**Script:** `PowerOptimizerSystem.cs`

- Total power draw gauge (green → orange → red)
- Power efficiency % (should stay > 80% under normal load)
- Vdd actual with voltage droop warning if drop > 3%
- Top-5 power consumers breakdown with mini bars
- AI insights generated dynamically:
  - "Static leakage is 18.3% of total — migrate non-critical sims"
  - "Vdd droop of 3.2% detected — add decoupling capacitors"
  - "Efficiency milestone: 94.2% via neural-node balancing"
- **[Apply Power Gating]** button → idle components gated

#### GNN Optimization Report

After simulation finishes, GNN runs automatically and populates the insights panel:

**Metrics shown:**
- Optimization Score (0–100%)
- Path Latency change (ps)
- Power Efficiency gain (%)
- Thermal Delta (°C)

**AI-Recommended Actions** (4 cards with colour-coded severity):
- 🔴 CRITICAL — "Reroute Layer 4 Path A: divert through V-Channel 2, saves 4.2ps"
- 🟡 THERMAL — "Decrease Clock Speed Core 2 by 150MHz to resolve hotspot"
- 🔵 LATENCY — "Increase L3 Cache Proximity: relocate bank 4 closer to Core 7"
- 🟢 EFFICIENCY — "Toggle Power Gating Cluster B on non-critical inference nodes"

Click **"Apply Fix →"** on any card → camera focuses on the affected component.

---

## UNITY SETUP — COMPLETE CHECKLIST

### 1. Unity Version
Unity 2022.3 LTS or newer. URP or Built-in render pipeline both work.

### 2. Required Packages (Package Manager)
- TextMeshPro (built-in) — click "Import TMP Essentials" when prompted
- No other packages needed

### 3. Import Fonts
Download from fonts.google.com, import .ttf into `Assets/Resources/Fonts/`
Then: Window → TextMeshPro → Font Asset Creator for each font.

### 4. Layers
Create a Layer called **"Board"**
- Assign it to all tile GameObjects
- Set `ComponentPlacer.boardLayerMask = Board`

### 5. ComponentRegistry ScriptableObject
Right-click Project → Create → SiliconMind → Component Registry
Add one entry per Blender component:

```
Example entry:
  prefabId:          npu_accelerator
  displayName:       NPU Accelerator
  category:          Logic
  nominalVoltage:    0.95
  nominalCurrentMa:  1200
  portCount:         8
  maxTemperature:    95
  thermalResistance: 1.2
  tooltip:           "Neural processing unit for ML acceleration"
```

### 6. Blender Components
Export from Blender as .fbx (apply transforms, triangulate faces).
Place in `Assets/Resources/Components/{prefabId}.prefab`

Each prefab should have:
- MeshFilter + MeshRenderer
- BoxCollider (fit to mesh)
- `ChipComponentController.cs` attached
- Child GameObjects named `Port_0`, `Port_1`... for wire connection points

### 7. EditorScene — Components on EditorManagerObj
Add ALL of these as components on the `EditorManagerObj` GameObject:
```
EditorManager.cs
BoardManager.cs
ComponentPlacer.cs
ConnectionManager.cs
SelectionManager.cs
EditorCameraController.cs
RouteBuilderAI.cs
SimulationManager.cs          (set fullSimManager reference)
FullSimulationManager.cs
GNNOptimizer.cs
ThermalMonitor.cs
TemperatureOverlay.cs
CongestionOverlay.cs
```

### 8. SimulationManager → FullSimulationManager delegation
In `SimulationManager` Inspector: set `fullSimManager` field → `FullSimulationManager` component.
This makes the simple SimulationManager delegate to the full three-system pipeline.

### 9. Wire EditorManager Inspector
```
boardManager         → EditorManagerObj (BoardManager component)
componentPlacer      → EditorManagerObj (ComponentPlacer)
connectionManager    → EditorManagerObj (ConnectionManager)
selectionManager     → EditorManagerObj (SelectionManager)
cameraController     → MainCamera (EditorCameraController)
routeBuilderAI       → EditorManagerObj (RouteBuilderAI)
simulationManager    → EditorManagerObj (SimulationManager)
gnnOptimizer         → EditorManagerObj (GNNOptimizer)
editorUI             → EditorHUDCanvas (SM_EditorHUD)
componentRegistry    → Assets/ScriptableObjects/ComponentRegistry
```

### 10. Wire FullSimulationManager Inspector
```
connectionManager    → EditorManagerObj (ConnectionManager)
temperatureOverlay   → EditorManagerObj (TemperatureOverlay)
congestionOverlay    → EditorManagerObj (CongestionOverlay)
tempHUDPanel         → TempHUDPanel (TemperatureHUDPanel)
congestionHUDPanel   → CongestionPanel (CongestionHUDPanel)
powerOptimizerPanel  → PowerOptimizerPanel (PowerOptimizerPanel)
performanceGraph     → PerformanceGraphPanel (PerformanceGraph)
```

---

## PREFABS TO CREATE

| Prefab Name          | Script              | Used for                                  |
|----------------------|---------------------|-------------------------------------------|
| TemplateCard         | SM_TemplateCard     | Main menu template grid cards             |
| TagPill              | (none)              | Tag chips on template cards               |
| PaletteItem          | (none)              | Component palette rows                    |
| PaletteSection       | (none)              | Section headers in palette                |
| ComponentToolbar     | ComponentToolbar    | Floating toolbar over selected component  |
| CautionMarker        | CautionMarker       | ⚠ billboard on hot components            |
| FloatingRouteLabel   | FloatingRouteLabel  | ⚠ billboard on congested routes          |
| HotspotRow           | (none)              | Row in TempHUDPanel hotspot list          |
| CriticalRow          | (none)              | Row in CongestionPanel critical list      |
| BreakdownRow         | (none)              | Row in PowerOptimizerPanel breakdown list |
| InsightCard          | (none)              | GNN insight card in EditorHUD             |
| AIInsightItem        | (none)              | AI insight item in LiveDashboardPanel     |
| LegendRow            | (none)              | Row in SimulationLegend                   |

---

## MATERIALS TO CREATE

| Material Name    | Shader        | Settings                                  |
|------------------|---------------|-------------------------------------------|
| GhostValid       | Standard/URP  | Albedo: #00ff88, Alpha: 0.35, transparent |
| GhostInvalid     | Standard/URP  | Albedo: #ff3333, Alpha: 0.35, transparent |
| WireMaterial     | Unlit/Color   | Color: #e5b31d (gold)                     |
| ComponentNormal  | Standard/URP  | Your Blender material                     |
| ComponentSelected| Standard/URP  | Albedo: #1d7fe5, slight emission          |
| ComponentLocked  | Standard/URP  | Albedo: #2d5a8a, flat                     |

---

## AI SYSTEMS — HOW THEY WORK

### RouteBuilderAI — A* Pathfinding
```
For each connection:
  1. Mark all component positions as high-cost cells (cost=10 vs empty cost=1)
  2. Run A* 3 times with bias = [0, 0.15, 0.30]
     (different bias = different route shapes for diversity)
  3. Score: length + signalDelay
  4. GNN picks lowest-scoring route
  5. Update signalDelay in ChipConnectionData

Performance: < 5ms per route for a 10×10 board
```

### GNNOptimizer — Graph Convolutional Network
```
Node features [4]: [congestion, fanOut_norm, wireLen_norm, degree_norm]
Edge features:     [signalDelay, congestion]

For i in range(5 iterations):
  For each node n:
    agg = mean(features of all neighbours of n)
    F_new[n] = 0.5 × F[n] + 0.5 × agg       ← message passing

Risk score:
  risk = F[0]×2.0 + F[1]×0.8 + F[2]×1.0 + F[3]×0.3
  risk = clamp(risk / 4, 0, 1)

Outputs:
  nodeScores dict         → used to colour components in GNN panel
  suggestions list        → insight cards
  globalScore             → overall layout quality (0=bad, 1=perfect)
  estimatedSpeedup        → 1.0× to 3.0×
  pathLatencyReduction    → ps improvement
  powerEfficiencyGain     → %
  thermalDelta            → °C improvement

Performance: < 1ms for 100-node layouts
Why no Python: zero startup overhead, works offline, builds to all Unity targets
```

### FullSimulationManager — Tick Loop
```
Each tick (100ms sim time, max 3 ticks per frame):
  For each component:
    temperature = 25 + powerDissipation × powerFactor × loadFactor × tick × 0.2
    + PerlinNoise(time, hash) × 5   ← adds realistic variation
    → TemperatureOverlay.ApplyTemperatures()
    → TemperatureHUDPanel.UpdateDisplay()

  For each connection:
    congestion = loadFactor × 0.6 + PerlinNoise(time, hash) × 0.4
    → CongestionOverlay.ApplyCongestion()
    → CongestionHUDPanel.UpdateDisplay()

  For each component (power):
    dynamicPower = activityFactor × C_eff × V² × f
    staticPower  = Ileak × V
    voltageDroop = load × 0.05 × (dynPower / 10)
    → PowerOptimizerPanel.UpdateDisplay()

After simulation:
    GNNOptimizer.RunGNN(project) → populate insights panel
```

---

## KEYBOARD SHORTCUTS

| Key | Action |
|-----|--------|
| Escape | Deselect component / cancel placement |
| Ctrl/Cmd + S | Save project |
| Alt + Scroll Up | Grow board |
| Alt + Scroll Down | Shrink board |
| Shift + Click | Place multiple components |
| Right Mouse Drag | Orbit camera |
| Middle Mouse Drag | Pan camera |
| Scroll Wheel | Zoom camera |

---

## COMPLETE QUICK-TEST CHECKLIST

**Splash & Auth**
- [ ] Logo appears with scale punch, ring rotates slowly
- [ ] Status messages cycle: "Initializing..." → "Loading..." etc.
- [ ] Progress bar fills smoothly to 100% in 5 seconds
- [ ] Auth: left chip panel visible, right form visible
- [ ] Tab underline slides between Login / Sign Up
- [ ] Input field gets blue border on focus
- [ ] Wrong creds → error text + panel shakes
- [ ] Correct creds → fade to MainMenuScene

**Main Menu**
- [ ] Hero card shows "Start from Scratch" with blue CTA button
- [ ] 6 template cards in 3×2 grid with correct badges/tags
- [ ] Hover on card → border turns blue, card lifts slightly
- [ ] Clicking template → EditorScene loads with pre-placed components

**3D Editor**
- [ ] Silicon green checker board visible, centred
- [ ] Palette shows sections: PROCESSING UNITS, STORAGE & MEMORY, etc.
- [ ] Click palette item → ghost preview follows mouse (green = valid)
- [ ] Left-click on board → component placed snapped to grid
- [ ] Right-click → cancel placement
- [ ] Click placed component → floating toolbar appears
- [ ] Toolbar: below = Lock/Delete/Rotate icons, above = Clone icon
- [ ] Lock → component turns blue, actions blocked
- [ ] Delete → component + its wires removed
- [ ] Rotate → 90° clockwise
- [ ] Clone → duplicate appears offset, selected
- [ ] Click Connect Mode → click A then B → wire drawn
- [ ] Alt + Scroll Down → board shrinks
- [ ] Right panel shows component properties when selected

**Build & Optimize**
- [ ] Click "Build & Optimize Routes" → progress bar appears
- [ ] Status: "Routing 1/8...", "Routing 2/8..." etc.
- [ ] Routes complete → "Routes built!" toast
- [ ] Wire SignalDelay updated in component data

**Simulation**
- [ ] Click "Run Simulation" → input bar slides up
- [ ] Duration slider, Load field, Power field all editable
- [ ] Click Start → simulation runs (can see progress bar)
- [ ] Performance graph draws in real time
- [ ] GNN suggestions appear below graph when throughput drops
- [ ] Routes turn red as congestion rises
- [ ] "⚠ CONGESTION: PATH_XXXX" floating labels appear on critical routes
- [ ] Components glow orange/red as temperature rises
- [ ] "⚠ 87°C (94% max)" caution billboard appears above hot component
- [ ] Die Temperature in bottom bar turns orange/red
- [ ] Power Draw bar fills
- [ ] TempHUDPanel shows hotspot list
- [ ] CongestionPanel shows critical routes
- [ ] PowerOptimizer shows power breakdown + AI insights

**AI Fix**
- [ ] Click [Fix] on thermal caution → temperature drops 30%, marker removed
- [ ] Click "Fix All (AI)" → routes re-built, power gating applied
- [ ] GNN panel populates automatically after sim ends
- [ ] Insight cards show severity colours (red/amber/blue/green)
- [ ] "Apply Fix →" on insight card → camera flies to affected component

**Save & Navigation**
- [ ] Ctrl+S saves project to persistentDataPath as JSON
- [ ] Back button saves + returns to MainMenuScene
- [ ] Re-opening same template reloads saved state

---

*SiliconMind AI Chip Simulator — Built entirely in C# for Unity*
*Zero Python · Zero External Processes · Works Offline · Builds to any Unity target*
