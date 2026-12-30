using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// LIVE DASHBOARD — matches mockup screen 6
/// ==========================================
/// Shows real-time performance trends, fleet metrics (throughput,
/// power efficiency, thermal stability, uptime) and AI Production
/// Insights cards exactly as shown in the mockup.
///
/// Attach to DashboardPanel in EditorHUDCanvas.
/// Activated from the Analytics menu button.
///
/// Hierarchy:
///   DashboardPanel (Image, BgPrimary, full-screen or large overlay)
///     TopBar
///       ProductionStatusBadge (Image+TMP) "● PRODUCTION STATUS: LIVE"
///       SystemHealthBadge     (Image+TMP) "System Health: 98%"
///       CloseBtn
///     MetricCards (HLayout, 4 cards)
///       FleetThroughputCard
///       PowerEfficiencyCard
///       ThermalStabilityCard
///       UptimeCard
///     BottomRow (HLayout)
///       PerformanceTrendCard (left, large)
///         Title "Real-Time Performance Trends"
///         Subtitle "Combined GFLOPS across all clusters"
///         TimeRangeBtn "Last 60 mins"
///         TrendChartImage (RawImage) ← trend chart rendered here
///       AIInsightsCard (right)
///         Title "AI Production Insights"
///         InsightsList (VLayout) ← 3 insight items
/// </summary>
public class LiveDashboardPanel : MonoBehaviour
{
    [Header("Top badges")]
    public TextMeshProUGUI productionStatusText;
    public Image           productionStatusDot;
    public TextMeshProUGUI systemHealthText;
    public Button          closeBtn;

    [Header("Metric cards")]
    public TextMeshProUGUI fleetThroughputValue;
    public TextMeshProUGUI fleetThroughputDelta;
    public TextMeshProUGUI powerEffValue;
    public TextMeshProUGUI powerEffDelta;
    public TextMeshProUGUI thermalStabilityValue;
    public TextMeshProUGUI thermalStabilityStatus;
    public TextMeshProUGUI uptimeValue;
    public TextMeshProUGUI uptimeTarget;

    [Header("Trend chart")]
    public RawImage  trendChartImage;
    public int       chartW = 540, chartH = 200;

    [Header("AI Insights")]
    public Transform  aiInsightsList;
    public GameObject aiInsightItemPrefab;

    private Texture2D _chart;
    private readonly List<float> _trendSamples = new List<float>();
    private Coroutine _liveUpdateCo;

    // Static AI insight content (matches mockup)
    static readonly (string tag, string tagColor, string title, string desc, bool hasBtn)[] Insights =
    {
        ("OPTIMIZATION SUGGESTION", "#1d7fe5",
         "Cluster Delta showing 12% power leakage.",
         "Suggest migrating non-critical simulations to Cluster Alpha.",
         true),
        ("THERMAL FORECAST", "#ff6b35",
         "Ambient temperature rising in Zone B.",
         "Auto-adjusting fan speeds for Clusters Gamma and Zeta in 10 mins.",
         false),
        ("EFFICIENCY MILESTONE", "#00c2a8",
         "System-wide power efficiency new peak: 94.2%.",
         "Achieved via neural-node balancing.",
         false),
    };

    void Awake()
    {
        _chart = new Texture2D(chartW, chartH, TextureFormat.RGBA32, false);
        _chart.filterMode = FilterMode.Bilinear;
        if (trendChartImage) trendChartImage.texture = _chart;
        ClearChart();

        closeBtn?.onClick.AddListener(() => gameObject.SetActive(false));
        gameObject.SetActive(false);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        BuildAIInsights();
        if (_liveUpdateCo != null) StopCoroutine(_liveUpdateCo);
        _liveUpdateCo = StartCoroutine(LiveUpdate());
    }

    // ── Live update loop ──────────────────────────────────────────────
    IEnumerator LiveUpdate()
    {
        float baseVal = 1.1f;
        while (gameObject.activeSelf)
        {
            // Simulated live metrics
            float throughput = baseVal + Mathf.Sin(Time.time * 0.1f) * 0.15f;
            float powerEff   = 94.2f  + Mathf.Sin(Time.time * 0.05f) * 1.5f;
            float dietemp    = 42.5f  + Mathf.Sin(Time.time * 0.08f) * 3f;
            float uptime     = 99.99f;

            // Top badges
            if (productionStatusText) productionStatusText.text = "PRODUCTION STATUS: LIVE";
            if (productionStatusDot)  productionStatusDot.color = SMDesign.C(SMDesign.Color.StatusGreen);
            float health = Mathf.Clamp(100f - (100f - powerEff) * 0.5f, 90f, 100f);
            if (systemHealthText)     systemHealthText.text = $"System Health: {health:F0}%";

            // Metric cards
            if (fleetThroughputValue) fleetThroughputValue.text = $"{throughput:F1}M ops/s";
            if (fleetThroughputDelta) { fleetThroughputDelta.text = "+5.2% from last hour"; fleetThroughputDelta.color = SMDesign.C(SMDesign.Color.StatusGreen); }
            if (powerEffValue)        powerEffValue.text = $"{powerEff:F1}%";
            if (powerEffDelta)        { powerEffDelta.text = "-1.1% from baseline"; powerEffDelta.color = SMDesign.C(SMDesign.Color.StatusRed); }
            if (thermalStabilityValue){ thermalStabilityValue.text = $"{dietemp:F1}°C"; }
            if (thermalStabilityStatus){ thermalStabilityStatus.text = "Within nominal range"; thermalStabilityStatus.color = SMDesign.C(SMDesign.Color.StatusGreen); }
            if (uptimeValue)          uptimeValue.text = $"{uptime:F2}%";
            if (uptimeTarget)         uptimeTarget.text = "Target: 99.999%";

            // Trend chart
            _trendSamples.Add(throughput);
            if (_trendSamples.Count > chartW) _trendSamples.RemoveAt(0);
            DrawTrendChart();

            yield return new WaitForSeconds(0.5f);
        }
    }

    // ── Trend chart rendering ─────────────────────────────────────────
    void DrawTrendChart()
    {
        ClearChart();
        int n = _trendSamples.Count; if (n < 2) { _chart.Apply(); return; }

        float minV = float.MaxValue, maxV = float.MinValue;
        foreach (var s in _trendSamples) { if(s<minV)minV=s; if(s>maxV)maxV=s; }
        float range = Mathf.Max(maxV - minV, 0.01f);

        // Grid lines
        for (int g = 1; g < 4; g++)
        {
            int gy = g * chartH / 4;
            for (int x = 0; x < chartW; x++) BlendPx(x, gy, SMDesign.C(SMDesign.Color.BgSurface));
        }

        // Fill + smooth bezier-style curve using line segments
        int px0=0, py0=0;
        var lineColor = SMDesign.C(SMDesign.Color.AccentBlue);
        var fillColor = new Color(0.11f, 0.50f, 0.90f, 0.15f);

        for (int i = 0; i < n; i++)
        {
            int px = Mathf.RoundToInt((float)i / (n - 1) * (chartW - 1));
            int py = Mathf.RoundToInt((_trendSamples[i] - minV) / range * (chartH - 1) * 0.8f + chartH * 0.1f);

            for (int y = 0; y < py; y++) BlendPx(px, y, fillColor);
            if (i > 0) Bresenham(px0, py0, px, py, lineColor, 2);
            px0 = px; py0 = py;
        }

        // Time labels (simulated)
        // (Actual text rendering on Texture2D requires font baking — use TMP overlays instead)

        _chart.Apply();
    }

    void ClearChart()
    {
        var px = new Color[chartW * chartH];
        var bg = SMDesign.C(SMDesign.Color.BgCard);
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        _chart.SetPixels(px);
    }

    void Bresenham(int x0, int y0, int x1, int y1, Color c, int thickness = 1)
    {
        int dx=Mathf.Abs(x1-x0), sx=x0<x1?1:-1;
        int dy=Mathf.Abs(y1-y0), sy=y0<y1?1:-1;
        int err=(dx>dy?dx:-dy)/2, e2;
        while (true)
        {
            for(int tx=-thickness+1;tx<thickness;tx++)
                for(int ty=-thickness+1;ty<thickness;ty++)
                    SetPx(x0+tx, y0+ty, c);
            if (x0==x1 && y0==y1) break;
            e2=err;
            if(e2>-dx){err-=dy;x0+=sx;}
            if(e2< dy){err+=dx;y0+=sy;}
        }
    }

    void BlendPx(int x, int y, Color src) { if(x<0||x>=chartW||y<0||y>=chartH)return; Color d=_chart.GetPixel(x,y); Color b=Color.Lerp(d,src,src.a); b.a=1; _chart.SetPixel(x,y,b); }
    void SetPx(int x, int y, Color c)     { if(x>=0&&x<chartW&&y>=0&&y<chartH) _chart.SetPixel(x,y,c); }

    // ── AI Insights builder ───────────────────────────────────────────
    void BuildAIInsights()
    {
        if (aiInsightsList == null || aiInsightItemPrefab == null) return;
        foreach (Transform c in aiInsightsList) Destroy(c.gameObject);

        foreach (var (tag, tagHex, title, desc, hasBtn) in Insights)
        {
            var item = Instantiate(aiInsightItemPrefab, aiInsightsList);

            var tagTmp   = item.transform.Find("TagText")?.GetComponent<TextMeshProUGUI>();
            var titleTmp = item.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            var descTmp  = item.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
            var accentBar= item.transform.Find("AccentBar")?.GetComponent<Image>();
            var applyBtn = item.transform.Find("ApplyBtn")?.gameObject;

            if (tagTmp)   tagTmp.text  = tag;
            if (titleTmp) titleTmp.text= title;
            if (descTmp)  descTmp.text = desc;

            // Parse hex colour for accent bar
            if (accentBar && ColorUtility.TryParseHtmlString(tagHex, out Color col))
                accentBar.color = col;

            if (applyBtn) applyBtn.SetActive(hasBtn);
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════
// SIMULATION LEGEND OVERLAY (top of 3D viewport)
// ═══════════════════════════════════════════════════════════════════════
/// <summary>
/// Small legend showing route/component colour meanings during simulation.
/// Matches the legend in mockup screen 5 top-right corner.
/// Attach to SimLegendPanel (auto-shown when simulation starts).
/// </summary>
public class SimulationLegend : MonoBehaviour
{
    [System.Serializable]
    public struct LegendEntry
    {
        public Color32             color;
        public string              label;
    }

    public List<LegendEntry> entries = new List<LegendEntry>
    {
        new LegendEntry { color = new Color32(239,68,68,255),   label = "High Congestion"   },
        new LegendEntry { color = new Color32(255,107,53,255),  label = "Thermal Critical"  },
        new LegendEntry { color = new Color32(29,127,229,255),  label = "Optimised Path"    },
    };

    public Transform  legendContainer;
    public GameObject legendRowPrefab;

    void Start() => BuildLegend();

    void BuildLegend()
    {
        if (legendContainer == null || legendRowPrefab == null) return;
        foreach (Transform c in legendContainer) Destroy(c.gameObject);

        foreach (var entry in entries)
        {
            var row = Instantiate(legendRowPrefab, legendContainer);
            var dot = row.transform.Find("Dot")?.GetComponent<Image>();
            var lbl = row.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (dot) dot.color = SMDesign.C(entry.color);
            if (lbl) lbl.text  = entry.label;
        }
    }
}
