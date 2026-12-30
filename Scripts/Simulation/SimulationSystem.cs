using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// SIMULATION PARAMETERS (shared across all systems)
/// </summary>
[System.Serializable]
public class SimulationParameters
{
    public float durationSeconds = 10f;
    public float loadFactor      = 0.5f;   // 0–1
    public float powerSupplied   = 3.3f;   // Volts
    public float dataRateMbps    = 100f;
}

/// <summary>
/// SIMULATION MANAGER
/// Main entry point — use FullSimulationManager for the full three-system
/// pipeline, or this lightweight version for quick prototyping.
/// </summary>
public class SimulationManager : MonoBehaviour
{
    [Header("Core references")]
    public ConnectionManager connectionManager;
    public ThermalMonitor    thermalMonitor;
    public PerformanceGraph  performanceGraph;

    [Header("Extended systems (optional — assign in Inspector)")]
    public FullSimulationManager fullSimManager;

    [Header("Settings")]
    public float tickRate         = 0.1f;
    public int   maxTicksPerFrame = 3;

    public bool IsRunning { get; private set; }

    ChipProject          _project;
    SimulationParameters _params;

    public IEnumerator RunSimulationCoroutine(ChipProject project, SimulationParameters p)
    {
        _project = project; _params = p;

        // If the full sim manager is wired, delegate to it for the
        // complete temperature + congestion + power experience
        if (fullSimManager != null)
        {
            yield return fullSimManager.RunSimulationCoroutine(project, p);
            yield break;
        }

        // ── Fallback lightweight simulation ───────────────────────────
        IsRunning = true;
        connectionManager.ClearSimVisuals();
        thermalMonitor?.Reset();
        performanceGraph?.Reset();
        EditorManager.Instance.editorUI.ShowSimHUD(true);

        float simTime = 0f, dur = p.durationSeconds; int tick = 0;
        while (simTime < dur && IsRunning)
        {
            for (int i = 0; i < maxTicksPerFrame && simTime < dur; i++)
            {
                LightweightTick(simTime, tick); simTime += tickRate; tick++;
            }
            EditorManager.Instance.editorUI.UpdateSimProgress(simTime / dur);
            performanceGraph?.AddSample(simTime, AggPerf());
            yield return new WaitForSeconds(0.016f);
        }

        IsRunning = false;
        EditorManager.Instance.editorUI.UpdateSimProgress(1f);
        EditorManager.Instance.editorUI.ShowToast("Simulation complete.", SMDesign.Color.StatusGreen);

        yield return GNNOptimizer.Instance.OptimizeCoroutine(_project, result =>
            EditorManager.Instance.editorUI.PopulateGNNInsights(result));
    }

    public void StopSimulation() { IsRunning = false; StopAllCoroutines(); fullSimManager?.StopSimulation(); }

    void LightweightTick(float time, int tick)
    {
        float lf = Mathf.Clamp01(_params.loadFactor);
        float pf = Mathf.Clamp01(_params.powerSupplied / 5f);
        foreach (var conn in _project.connections)
        {
            conn.congestion = Mathf.Clamp01(lf * 0.6f + Mathf.PerlinNoise(time * 0.5f, conn.connectionId.GetHashCode() * 0.001f) * 0.4f);
            connectionManager.SetCongestion(conn.connectionId, conn.congestion);
        }
        foreach (var comp in _project.components)
        {
            var def = EditorManager.Instance.componentRegistry.GetDefinition(comp.prefabId);
            float pd  = def != null ? def.nominalCurrentMa * _params.powerSupplied / 1000f : 0.5f;
            float temp = Mathf.Min(25f + pd * pf * lf * tick * tickRate * 0.2f, def != null ? def.maxTemperature + 20f : 120f);
            thermalMonitor?.UpdateTemp(comp.instanceId, temp, def != null ? def.maxTemperature : 85f);
        }
    }

    float AggPerf()
    {
        float avg = 0; foreach (var c in _project.connections) avg += c.congestion;
        return _project.connections.Count > 0 ? (1f - avg / _project.connections.Count) * _params.loadFactor * 100f : 100f;
    }
}

// ══════════════════════════════════════════════════════════════════
// THERMAL MONITOR  (lightweight, used when FullSimManager is absent)
// ══════════════════════════════════════════════════════════════════
public class ThermalMonitor : MonoBehaviour
{
    public GameObject cautionPrefab;
    public float      cautionRatio = 0.85f;

    readonly Dictionary<string, GameObject> _markers = new();
    readonly Dictionary<string, float>      _temps   = new();

    public void Reset() { foreach (var m in _markers.Values) if (m) Destroy(m); _markers.Clear(); _temps.Clear(); }

    public void UpdateTemp(string id, float temp, float maxTemp)
    {
        _temps[id] = temp;
        float ratio = temp / Mathf.Max(1f, maxTemp);
        var go = EditorManager.Instance.componentPlacer.GetObject(id); if (!go) return;
        if (ratio >= cautionRatio) ShowMarker(id, go.transform.position, temp, maxTemp);
        else HideMarker(id);
    }

    void ShowMarker(string id, Vector3 pos, float temp, float maxTemp)
    {
        if (!_markers.TryGetValue(id, out var m) || m == null)
        {
            if (!cautionPrefab) return;
            m = Instantiate(cautionPrefab, pos + Vector3.up * 1.5f, Quaternion.identity, transform);
            var fix = m.GetComponentInChildren<Button>();
            if (fix) { string cid = id; fix.onClick.AddListener(() => AIFix(cid)); }
            _markers[id] = m;
        }
        m.transform.position = pos + Vector3.up * 1.5f;
        var tmp = m.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (tmp) { tmp.text = $"⚠ {temp:F0}°C\n({temp / maxTemp * 100f:F0}% max)"; tmp.color = temp / maxTemp >= 1f ? SMDesign.C(SMDesign.Color.StatusRed) : SMDesign.C(SMDesign.Color.StatusOrange); }
        if (Camera.main) m.transform.LookAt(Camera.main.transform);
    }

    void HideMarker(string id) { if (_markers.TryGetValue(id, out var m) && m) { Destroy(m); _markers.Remove(id); } }

    void AIFix(string id)
    {
        if (!_temps.TryGetValue(id, out float t)) return;
        _temps[id] = t * 0.70f;
        foreach (var conn in EditorManager.Instance.CurrentProject.connections)
        {
            string nb = conn.fromId == id ? conn.toId : conn.toId == id ? conn.fromId : null;
            if (nb != null && _temps.TryGetValue(nb, out float nt)) _temps[nb] = nt * 1.04f;
        }
        HideMarker(id);
        EditorManager.Instance.editorUI.ShowToast($"Thermal fix applied! ({_temps[id]:F0}°C)", SMDesign.Color.StatusGreen);
    }
}

// ══════════════════════════════════════════════════════════════════
// PERFORMANCE GRAPH
// ══════════════════════════════════════════════════════════════════
public class PerformanceGraph : MonoBehaviour
{
    public RawImage            graphImage;
    public TMPro.TextMeshProUGUI currentValueText;
    public TMPro.TextMeshProUGUI suggestionText;
    public int texW = 300, texH = 150, maxSamples = 200;

    Texture2D   _tex;
    List<float> _samples = new();
    int         _sugIdx;

    static readonly string[] Suggestions = {
        "GNN: Reroute bus lines to lower-latency paths",
        "GNN: Reduce clock 8% to ease congestion",
        "GNN: Add bypass capacitors near power pins",
        "GNN: Swap logic gates on hot path",
        "GNN: Pipeline deep combinational path (4+ gates)",
        "GNN: Redistribute memory bank access pattern",
        "GNN: Insert repeater on long wire (>3 grid units)",
        "GNN: Merge redundant logic blocks detected",
    };

    void Awake()
    {
        _tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
        _tex.filterMode = FilterMode.Bilinear;
        if (graphImage) graphImage.texture = _tex;
        Clear(); _tex.Apply();
    }

    public void Reset() { _samples.Clear(); _sugIdx = 0; Clear(); _tex.Apply(); if (currentValueText) currentValueText.text = ""; if (suggestionText) suggestionText.text = ""; }

    public void AddSample(float time, float value)
    {
        _samples.Add(value);
        if (_samples.Count > maxSamples) _samples.RemoveAt(0);
        Redraw();
        if (currentValueText) currentValueText.text = $"Throughput: {value:F1}%";
        if (value < 60f && _samples.Count % 15 == 0 && suggestionText)
            suggestionText.text = Suggestions[_sugIdx++ % Suggestions.Length];
    }

    void Redraw() { Clear(); DrawGrid(); DrawFill(); DrawLine(); _tex.Apply(); }

    void Clear() { var p=new Color[texW*texH]; var bg=SMDesign.C(SMDesign.Color.BgSecondary); for(int i=0;i<p.Length;i++)p[i]=bg; _tex.SetPixels(p); }
    void DrawGrid() { for(int g=1;g<4;g++){int y=g*texH/4;for(int x=0;x<texW;x++)Blend(x,y,SMDesign.C(SMDesign.Color.BgSurface));} for(int g=1;g<6;g++){int x=g*texW/6;for(int y=0;y<texH;y++)Blend(x,y,SMDesign.C(SMDesign.Color.BgSurface));} }
    void DrawFill() { int n=_samples.Count;if(n<2)return;for(int i=0;i<n;i++){int px=Mathf.RoundToInt((float)i/(maxSamples-1)*(texW-1));int py=PY(_samples[i]);for(int y=0;y<py;y++)Blend(px,y,SMDesign.C(SMDesign.Color.AccentBlueDim));} }
    void DrawLine() { int n=_samples.Count;if(n<2)return;int px0=0,py0=0;for(int i=0;i<n;i++){int px=Mathf.RoundToInt((float)i/(maxSamples-1)*(texW-1)),py=PY(_samples[i]);if(i>0)Bres(px0,py0,px,py,SMDesign.C(SMDesign.Color.AccentBlue));if(i==n-1)for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)Set(px+dx,py+dy,SMDesign.C(SMDesign.Color.AccentBlueBright));px0=px;py0=py;} }
    void Bres(int x0,int y0,int x1,int y1,Color c){int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=(dx>dy?dx:-dy)/2,e2;while(true){Set(x0,y0,c);if(x0==x1&&y0==y1)break;e2=err;if(e2>-dx){err-=dy;x0+=sx;}if(e2<dy){err+=dx;y0+=sy;}}}
    int  PY(float v){return Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(v/100f)*(texH-1)),0,texH-1);}
    void Blend(int x,int y,Color src){if(x<0||x>=texW||y<0||y>=texH)return;Color d=_tex.GetPixel(x,y);Color b=Color.Lerp(d,src,src.a);b.a=1;_tex.SetPixel(x,y,b);}
    void Set(int x,int y,Color c){if(x>=0&&x<texW&&y>=0&&y<texH)_tex.SetPixel(x,y,c);}
}
