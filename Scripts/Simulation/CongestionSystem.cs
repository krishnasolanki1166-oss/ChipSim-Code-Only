using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CONGESTION SYSTEM
/// =================
/// Tracks congestion on every route, colours wires and spawns
/// floating caution labels exactly as in mockup screen 5.
///
/// Classes:
///   RouteMetrics          — per-connection congestion data + history
///   CongestionOverlay     — colours LineRenderer wires blue→red
///   CongestionHUDPanel    — left sidebar bar + floating labels
///   FloatingRouteLabel    — "CONGESTION: LAYER 4 PATH A" billboard
/// </summary>

// ═══════════════════════════════════════════════════════════════════════
// ROUTE METRICS
// ═══════════════════════════════════════════════════════════════════════
public class RouteMetrics
{
    public string connectionId;
    public string label;                  // e.g. "LAYER 4 PATH A"
    public float  congestion;             // 0–1
    public float  signalDelay;            // ns
    public float  peakCongestion;
    public readonly Queue<float> history = new Queue<float>();

    public bool IsCritical => congestion >= 0.85f;
    public bool IsWarning  => congestion >= 0.60f && !IsCritical;

    public void Push(float c)
    {
        congestion = c;
        if (c > peakCongestion) peakCongestion = c;
        history.Enqueue(c);
        if (history.Count > 60) history.Dequeue();
    }
}

// ═══════════════════════════════════════════════════════════════════════
// CONGESTION OVERLAY — recolours wires based on congestion value
// ═══════════════════════════════════════════════════════════════════════
public class CongestionOverlay : MonoBehaviour
{
    public static CongestionOverlay Instance { get; private set; }

    [Header("Wire colour ramp")]
    public Color colorOptimal  = new Color(0.18f, 0.50f, 0.90f); // blue  #2d80e5
    public Color colorModerate = new Color(0.96f, 0.62f, 0.04f); // amber
    public Color colorCritical = new Color(0.94f, 0.27f, 0.27f); // red

    [Header("Caution prefab")]
    public GameObject routeLabelPrefab;   // FloatingRouteLabel prefab

    // Stored route labels (one per congested connection)
    private readonly Dictionary<string, FloatingRouteLabel> _labels = new();

    void Awake() { if (Instance!=null){Destroy(gameObject);return;} Instance=this; }

    /// <summary>
    /// Called each tick with all route metrics.
    /// Delegates wire colouring to ConnectionManager, manages floating labels.
    /// </summary>
    public void ApplyCongestion(Dictionary<string, RouteMetrics> metrics)
    {
        var cm = EditorManager.Instance.connectionManager;

        foreach (var kvp in metrics)
        {
            float c = kvp.Value.congestion;
            cm.SetCongestion(kvp.Key, c);

            if (kvp.Value.IsCritical)
                EnsureLabel(kvp.Key, kvp.Value);
            else
                RemoveLabel(kvp.Key);
        }
    }

    public Color CongestionToColor(float c)
    {
        if (c < 0.5f) return Color.Lerp(colorOptimal,  colorModerate, c / 0.5f);
                      return Color.Lerp(colorModerate, colorCritical, (c-0.5f)/0.5f);
    }

    public void ClearAll()
    {
        foreach (var lbl in _labels.Values) if (lbl) Destroy(lbl.gameObject);
        _labels.Clear();
        EditorManager.Instance.connectionManager.ClearSimVisuals();
    }

    void EnsureLabel(string id, RouteMetrics m)
    {
        if (_labels.ContainsKey(id) && _labels[id] != null) { UpdateLabel(_labels[id], m); return; }
        if (routeLabelPrefab == null) return;

        var fromGo = EditorManager.Instance.componentPlacer.GetObject(m.connectionId);
        Vector3 pos = fromGo ? fromGo.transform.position + Vector3.up * 1.8f : Vector3.up * 2f;

        var go  = Instantiate(routeLabelPrefab, pos, Quaternion.identity, transform);
        var lbl = go.GetComponent<FloatingRouteLabel>() ?? go.AddComponent<FloatingRouteLabel>();
        lbl.Init(m);
        _labels[id] = lbl;
    }

    void UpdateLabel(FloatingRouteLabel lbl, RouteMetrics m) => lbl.Refresh(m);

    void RemoveLabel(string id)
    {
        if (!_labels.TryGetValue(id, out var lbl)) return;
        if (lbl) Destroy(lbl.gameObject);
        _labels.Remove(id);
    }
}

// ═══════════════════════════════════════════════════════════════════════
// FLOATING ROUTE LABEL — "⚠ CONGESTION: LAYER 4 PATH A"
// ═══════════════════════════════════════════════════════════════════════
/// <summary>
/// Attach to the RouteLabelPrefab (World Space Canvas).
///
/// Prefab hierarchy:
///   RouteLabelCanvas (Canvas - World Space)
///     Pill (Image, rounded, StatusOrange 85% alpha)
///       HLayout
///         WarningIcon (TMP "⚠")
///         LabelText   (TMP JetBrainsMono 11, white)
/// </summary>
public class FloatingRouteLabel : MonoBehaviour
{
    public TextMeshProUGUI labelText;
    public Image           pillBackground;
    public float           floatAmplitude = 0.08f;
    public float           floatSpeed     = 1.2f;

    private Camera  _cam;
    private Vector3 _basePos;
    private string  _connectionId;

    void Awake()
    {
        _cam     = Camera.main;
        _basePos = transform.position;
    }

    public void Init(RouteMetrics m)
    {
        _connectionId = m.connectionId;
        Refresh(m);
    }

    public void Refresh(RouteMetrics m)
    {
        if (labelText != null)
            labelText.text = $"CONGESTION: {(string.IsNullOrEmpty(m.label) ? m.connectionId.Substring(0,8).ToUpper() : m.label.ToUpper())}  {m.congestion*100f:F0}%";

        if (pillBackground != null)
        {
            pillBackground.color = m.IsCritical
                ? new Color(0.94f, 0.27f, 0.27f, 0.88f)
                : new Color(1.00f, 0.42f, 0.21f, 0.88f);
        }
    }

    void LateUpdate()
    {
        // Gentle float animation
        Vector3 p = _basePos;
        p.y += Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        transform.position = p;

        // Always face camera
        if (_cam != null)
        {
            Vector3 dir = transform.position - _cam.transform.position;
            if (dir != Vector3.zero) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════
// CONGESTION HUD PANEL — sidebar metrics + route list
// ═══════════════════════════════════════════════════════════════════════
/// <summary>
/// Attach to the CongestionPanel in the left sidebar.
///
/// Hierarchy:
///   CongestionPanel (VLayout)
///     Header "CONGESTION" (TMP 10, TextMuted)
///     AvgCongRow (HLayout)
///       AvgCongLabel (TMP 13, TextSecondary) "Avg Congestion"
///       AvgCongValue (TMP JetBrains 13, right) ← avgCongValue
///     AvgCongBar (Image, Filled Horiz, 200×4, StatusRed) ← avgCongBar
///     PeakRow (same pattern for peak congestion)
///     RouteCountText (TMP 12, TextSecondary) ← routeCountText
///     CriticalHeader "CRITICAL ROUTES" (TMP 10, TextMuted)
///     CriticalList (VLayout, spacing 4) ← criticalList
/// </summary>
public class CongestionHUDPanel : MonoBehaviour
{
    [Header("Avg Congestion")]
    public TextMeshProUGUI avgCongValue;
    public Image           avgCongBar;

    [Header("Peak")]
    public TextMeshProUGUI peakCongValue;
    public Image           peakCongBar;

    [Header("Counts")]
    public TextMeshProUGUI routeCountText;
    public TextMeshProUGUI criticalCountText;

    [Header("Critical route list")]
    public Transform  criticalList;
    public GameObject criticalRowPrefab;

    public void UpdateDisplay(Dictionary<string, RouteMetrics> metrics)
    {
        if (metrics == null || metrics.Count == 0) return;

        float avg = 0f, peak = 0f;
        int critical = 0;
        var critRoutes = new List<RouteMetrics>();

        foreach (var m in metrics.Values)
        {
            avg  += m.congestion;
            if (m.peakCongestion > peak) peak = m.peakCongestion;
            if (m.IsCritical) { critical++; critRoutes.Add(m); }
        }
        avg /= metrics.Count;
        critRoutes.Sort((a,b) => b.congestion.CompareTo(a.congestion));

        // Update bars
        SetBar(avgCongValue,  avgCongBar,  avg,  $"{avg*100f:F0}%");
        SetBar(peakCongValue, peakCongBar, peak, $"{peak*100f:F0}%");

        if (routeCountText)    routeCountText.text    = $"Routes: {metrics.Count}";
        if (criticalCountText) criticalCountText.text = $"Critical: {critical}";

        // Critical route rows
        if (criticalList != null && criticalRowPrefab != null)
        {
            foreach (Transform c in criticalList) Destroy(c.gameObject);
            int shown = 0;
            foreach (var m in critRoutes)
            {
                if (shown++ >= 5) break;
                var row = Instantiate(criticalRowPrefab, criticalList);
                var nameTmp = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                var valTmp  = row.transform.Find("ValText")?.GetComponent<TextMeshProUGUI>();
                var bar     = row.transform.Find("MiniBar")?.GetComponent<Image>();
                if (nameTmp) nameTmp.text = string.IsNullOrEmpty(m.label) ? m.connectionId.Substring(0,8) : m.label;
                if (valTmp)  { valTmp.text = $"{m.congestion*100f:F0}%"; valTmp.color = SMDesign.C(SMDesign.Color.StatusRed); }
                if (bar)     { bar.fillAmount=m.congestion; bar.color=SMDesign.C(SMDesign.Color.StatusRed); }
            }
        }
    }

    public void ResetDisplay()
    {
        SetBar(avgCongValue,  avgCongBar,  0, "—");
        SetBar(peakCongValue, peakCongBar, 0, "—");
        if (criticalList != null) foreach (Transform c in criticalList) Destroy(c.gameObject);
    }

    void SetBar(TextMeshProUGUI tmp, Image bar, float v, string text)
    {
        if (tmp) { tmp.text=text; tmp.color=CongColor(v); }
        if (bar) { bar.fillAmount=v; bar.color=CongColor(v); }
    }

    Color CongColor(float v)
    {
        if (v < 0.5f) return SMDesign.C(SMDesign.Color.StatusGreen);
        if (v < 0.7f) return SMDesign.C(SMDesign.Color.StatusYellow);
        if (v < 0.85f)return SMDesign.C(SMDesign.Color.StatusOrange);
        return SMDesign.C(SMDesign.Color.StatusRed);
    }
}
