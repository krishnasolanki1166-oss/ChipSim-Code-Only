using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FULL SIMULATION MANAGER (replaces SimulationSystem.cs SimulationManager)
/// =========================================================================
/// Drives all three subsystems each tick:
///   • TemperatureSystem  — per-component heat model
///   • CongestionSystem   — per-route congestion + floating labels
///   • PowerOptimizerSystem — CMOS power model, voltage droop, AI gating
///
/// Also updates:
///   • TemperatureHUDPanel
///   • CongestionHUDPanel
///   • PowerOptimizerPanel
///   • PerformanceGraph
///   • SM_EditorHUD bottom bar (die temp, power draw)
///
/// After sim ends: auto-runs GNN and populates insights.
/// </summary>
public class FullSimulationManager : MonoBehaviour
{
    [Header("Sub-systems")]
    public ConnectionManager    connectionManager;
    public TemperatureOverlay   temperatureOverlay;
    public CongestionOverlay    congestionOverlay;

    [Header("HUD Panels")]
    public TemperatureHUDPanel  tempHUDPanel;
    public CongestionHUDPanel   congestionHUDPanel;
    public PowerOptimizerPanel  powerOptimizerPanel;
    public PerformanceGraph     performanceGraph;

    [Header("Simulation Settings")]
    public float tickRate         = 0.1f;
    public int   maxTicksPerFrame = 3;

    public bool IsRunning { get; private set; }

    // Runtime state
    SimulationParameters _params;
    ChipProject          _project;

    // Per-tick state dictionaries (reused each tick to avoid GC)
    Dictionary<string, ComponentTemperatureState> _tempStates   = new();
    Dictionary<string, RouteMetrics>              _routeMetrics = new();
    Dictionary<string, PowerState>                _powerStates  = new();

    // ─────────────────────────────────────────────────────────────────
    public IEnumerator RunSimulationCoroutine(ChipProject project, SimulationParameters p)
    {
        _project = project;
        _params  = p;
        IsRunning = true;

        // Reset everything
        connectionManager.ClearSimVisuals();
        temperatureOverlay?.SetOverlayActive(false);
        congestionOverlay?.ClearAll();
        performanceGraph?.Reset();
        tempHUDPanel?.ResetDisplay();
        congestionHUDPanel?.ResetDisplay();
        powerOptimizerPanel?.ResetDisplay();

        // Show panels
        if (tempHUDPanel)        tempHUDPanel.gameObject.SetActive(true);
        if (congestionHUDPanel)  congestionHUDPanel.gameObject.SetActive(true);
        if (powerOptimizerPanel) powerOptimizerPanel.gameObject.SetActive(true);

        InitStateObjects(project);

        EditorManager.Instance.editorUI.ShowSimHUD(true);

        float simTime = 0f, dur = p.durationSeconds;
        int tick = 0;

        while (simTime < dur && IsRunning)
        {
            for (int i = 0; i < maxTicksPerFrame && simTime < dur; i++)
            {
                SimulateTick(simTime, tick);
                simTime += tickRate;
                tick++;
            }

            // Update all HUD panels
            tempHUDPanel?.UpdateDisplay(_tempStates);
            congestionHUDPanel?.UpdateDisplay(_routeMetrics);
            powerOptimizerPanel?.UpdateDisplay(_powerStates, simTime);
            congestionOverlay?.ApplyCongestion(_routeMetrics);
            temperatureOverlay?.ApplyTemperatures(_tempStates);

            float dieTempMax = 0f, totalPow = 0f;
            foreach (var ts in _tempStates.Values) if (ts.currentTemp > dieTempMax) dieTempMax = ts.currentTemp;
            foreach (var ps in _powerStates.Values) totalPow += ps.totalPower;
            EditorManager.Instance.editorUI.UpdateBottomStats(dieTempMax, totalPow);

            float avgCong = AggregatePerformance();
            performanceGraph?.AddSample(simTime, (1f - avgCong) * 100f);

            EditorManager.Instance.editorUI.UpdateSimProgress(simTime / dur);
            yield return new WaitForSeconds(0.016f);
        }

        IsRunning = false;
        EditorManager.Instance.editorUI.UpdateSimProgress(1f);
        EditorManager.Instance.editorUI.ShowToast("Simulation complete.", SMDesign.Color.StatusGreen);

        // Auto GNN
        yield return GNNOptimizer.Instance.OptimizeCoroutine(_project, result =>
        {
            EditorManager.Instance.editorUI.PopulateGNNInsights(result);
        });
    }

    public void StopSimulation()
    {
        IsRunning = false;
        StopAllCoroutines();
    }

    // ─── Initialise state objects once before sim ─────────────────────
    void InitStateObjects(ChipProject project)
    {
        _tempStates.Clear();
        _routeMetrics.Clear();

        foreach (var comp in project.components)
        {
            var def = EditorManager.Instance.componentRegistry.GetDefinition(comp.prefabId);
            _tempStates[comp.instanceId] = new ComponentTemperatureState
            {
                instanceId = comp.instanceId,
                label      = string.IsNullOrEmpty(comp.label) ? comp.prefabId : comp.label,
                maxTemp    = def != null ? def.maxTemperature : 85f
            };
        }

        foreach (var conn in project.connections)
        {
            _routeMetrics[conn.connectionId] = new RouteMetrics
            {
                connectionId = conn.connectionId,
                label        = $"PATH_{conn.connectionId.Substring(0,4).ToUpper()}"
            };
        }
    }

    // ─── Per-tick simulation ──────────────────────────────────────────
    void SimulateTick(float time, int tick)
    {
        float lf = Mathf.Clamp01(_params.loadFactor);
        float pf = Mathf.Clamp01(_params.powerSupplied / 5f);

        // ── Temperature ────────────────────────────────────────────────
        foreach (var ts in _tempStates.Values)
        {
            var def = EditorManager.Instance.componentRegistry.GetDefinition(
                EditorManager.Instance.CurrentProject.components
                    .Find(c => c.instanceId == ts.instanceId)?.prefabId ?? "");

            float pd  = (def != null) ? def.nominalCurrentMa * _params.powerSupplied / 1000f : 0.5f;
            float rise = pd * pf * lf * tick * tickRate * 0.2f;
            float noise = Mathf.PerlinNoise(time * 0.3f, ts.instanceId.GetHashCode() * 0.001f) * 5f;
            ts.currentTemp    = Mathf.Min(25f + rise + noise, ts.maxTemp + 20f);
            ts.powerDissipation = pd * pf * lf;
            ts.PushHistory(ts.currentTemp);
        }

        // ── Congestion ─────────────────────────────────────────────────
        foreach (var rm in _routeMetrics.Values)
        {
            float noise = Mathf.PerlinNoise(time * 0.5f, rm.connectionId.GetHashCode() * 0.001f);
            float cong  = Mathf.Clamp01(lf * 0.6f + noise * 0.4f);
            rm.Push(cong);

            // Mirror back to ChipConnectionData
            var conn = _project.connections.Find(c => c.connectionId == rm.connectionId);
            if (conn != null) conn.congestion = cong;
        }

        // ── Power ──────────────────────────────────────────────────────
        _powerStates = PowerModel.ComputePowerStates(
            _project,
            EditorManager.Instance.componentRegistry,
            _params,
            time);
    }

    float AggregatePerformance()
    {
        float avg = 0f;
        foreach (var rm in _routeMetrics.Values) avg += rm.congestion;
        return _routeMetrics.Count > 0 ? avg / _routeMetrics.Count : 0f;
    }
}
