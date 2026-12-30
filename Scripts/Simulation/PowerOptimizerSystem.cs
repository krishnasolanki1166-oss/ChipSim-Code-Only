using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// POWER OPTIMIZER SYSTEM
/// ======================
/// Tracks power consumption per component, models voltage droop,
/// identifies inefficient components, and suggests power gating.
///
/// Classes:
///   PowerState          — per-component power data
///   PowerModel          — computes power dissipation from sim params
///   PowerOptimizerPanel — full right-panel UI (matches mockup screen 6)
///   PowerTraceGraph     — real-time power trace line graph
/// </summary>

// ═══════════════════════════════════════════════════════════════════════
// POWER STATE
// ═══════════════════════════════════════════════════════════════════════
public class PowerState
{
    public string instanceId;
    public string label;
    public float  staticPower;        // Watts (leakage)
    public float  dynamicPower;       // Watts (switching)
    public float  totalPower => staticPower + dynamicPower;
    public float  voltage;            // V
    public float  voltageDropPercent; // % drop from nominal
    public bool   isPowerGated;       // AI-gated this component
    public bool   isInefficient;      // flagged by power model
    public readonly Queue<float> history = new Queue<float>();

    public void Push(float p)
    {
        history.Enqueue(p);
        if (history.Count > 60) history.Dequeue();
    }
}

// ═══════════════════════════════════════════════════════════════════════
// POWER MODEL — pure C# power estimation
// ═══════════════════════════════════════════════════════════════════════
public static class PowerModel
{
    /// <summary>
    /// Estimates power states for all components each simulation tick.
    /// Uses a simplified CMOS dynamic power model:
    ///   P_dynamic = alpha * C * V^2 * f
    ///   P_static  = Ileak * V
    /// </summary>
    public static Dictionary<string, PowerState> ComputePowerStates(
        ChipProject project,
        ComponentRegistry registry,
        SimulationParameters simParams,
        float simTime)
    {
        var states = new Dictionary<string, PowerState>();
        float V    = simParams.powerSupplied;
        float load = simParams.loadFactor;

        foreach (var comp in project.components)
        {
            var def = registry.GetDefinition(comp.prefabId);
            float nomV    = def != null ? def.nominalVoltage    : 1.0f;
            float nomI_mA = def != null ? def.nominalCurrentMa  : 500f;

            // Activity factor varies with Perlin noise per component
            float alpha = 0.5f * load + 0.3f * Mathf.PerlinNoise(simTime * 0.4f, comp.instanceId.GetHashCode() * 0.002f);

            // Dynamic power: alpha * C_eff * V^2 * f  (simplified)
            float freq_GHz  = 3.2f;   // nominal
            float C_eff     = nomI_mA / 1000f / (nomV * freq_GHz * 1e9f);  // approx
            float dynPower  = alpha * C_eff * V * V * freq_GHz * 1e9f;
            dynPower        = Mathf.Clamp(dynPower, 0.01f, 50f);

            // Static (leakage) power
            float I_leak    = nomI_mA * 0.02f / 1000f;  // 2% of nominal as leakage
            float statPower = I_leak * V;

            // Voltage droop under load
            float droop     = load * 0.05f * (dynPower / 10f);  // 0–5% droop
            float actualV   = V * (1f - droop);

            var ps = new PowerState
            {
                instanceId         = comp.instanceId,
                label              = string.IsNullOrEmpty(comp.label) ? comp.prefabId : comp.label,
                staticPower        = statPower,
                dynamicPower       = dynPower,
                voltage            = actualV,
                voltageDropPercent = droop * 100f,
                isPowerGated       = false,
                isInefficient      = alpha < 0.15f && dynPower > 2f  // low activity, high power = wasteful
            };
            ps.Push(ps.totalPower);
            states[comp.instanceId] = ps;
        }
        return states;
    }

    /// <summary>
    /// Applies AI power gating: marks low-activity components as gated,
    /// reducing their dynamic power to near-zero.
    /// </summary>
    public static void ApplyPowerGating(Dictionary<string, PowerState> states, float activityThreshold = 0.2f)
    {
        foreach (var ps in states.Values)
        {
            if (ps.isInefficient)
            {
                ps.isPowerGated  = true;
                ps.dynamicPower *= 0.05f;   // 95% reduction
            }
        }
    }
}

// ═══════════════════════════════════════════════════════════════════════
// POWER OPTIMIZER PANEL  (matches mockup screen 6 right panel)
// ═══════════════════════════════════════════════════════════════════════
/// <summary>
/// Attach to PowerOptimizerPanel in EditorHUDCanvas.
///
/// Hierarchy:
///   PowerOptimizerPanel (Image, BgPanel, 300px wide)
///     Header (HLayout)
///       Title (TMP 11, TextMuted) "POWER OPTIMIZER"
///       ApplyGatingBtn (Button, AccentBlue, TMP 11) "Apply Gating"
///     TotalPowerRow
///       Label "TOTAL POWER DRAW" (TMP 10, TextMuted)
///       TotalPowerValue (TMP JetBrains 28, white) ← totalPowerValue
///       TotalPowerBar (Image, Filled, 260×4) ← totalPowerBar
///     EfficiencyRow
///       Label "POWER EFFICIENCY"
///       EfficiencyValue (TMP JetBrains 20, StatusGreen) ← efficiencyValue
///     VddRow
///       Label "Vdd ACTUAL"
///       VddValue (TMP JetBrains 16, white) ← vddValue
///       VddDropValue (TMP 12, StatusOrange) ← vddDropValue
///     Divider
///     ComponentBreakdownHeader "COMPONENT BREAKDOWN" (TMP 10, TextMuted)
///     BreakdownList (VLayout, spacing 2) ← breakdownList
///     Divider
///     AIInsightsHeader "AI POWER INSIGHTS" (TMP 10, AccentBlue)
///     AIInsightsList (VLayout, spacing 8) ← aiInsightsList
///     PowerTraceGraph (RawImage, 260×80) ← powerTrace component
/// </summary>
public class PowerOptimizerPanel : MonoBehaviour
{
    [Header("Summary")]
    public TextMeshProUGUI totalPowerValue;
    public Image           totalPowerBar;
    public TextMeshProUGUI efficiencyValue;
    public TextMeshProUGUI vddValue;
    public TextMeshProUGUI vddDropValue;

    [Header("Breakdown list")]
    public Transform  breakdownList;
    public GameObject breakdownRowPrefab;

    [Header("AI Insights")]
    public Transform  aiInsightsList;
    public GameObject aiInsightCardPrefab;
    public Button     applyGatingBtn;

    [Header("Graph")]
    public PowerTraceGraph powerTrace;

    [Header("Scale")]
    public float maxPowerW = 300f;

    private Dictionary<string, PowerState> _lastStates;

    void Awake()
    {
        applyGatingBtn?.onClick.AddListener(OnApplyGating);
        gameObject.SetActive(false);
    }

    // ── Called each sim tick ──────────────────────────────────────────
    public void UpdateDisplay(Dictionary<string, PowerState> states, float simTime)
    {
        _lastStates = states;
        if (states == null || states.Count == 0) return;

        float total = 0f, staticTotal = 0f;
        float vddSum = 0f, dropSum = 0f;
        int gatedCount = 0;

        foreach (var ps in states.Values)
        {
            total       += ps.totalPower;
            staticTotal += ps.staticPower;
            vddSum      += ps.voltage;
            dropSum     += ps.voltageDropPercent;
            if (ps.isPowerGated) gatedCount++;
        }

        float avgVdd    = vddSum   / states.Count;
        float avgDrop   = dropSum  / states.Count;
        float dynTotal  = total - staticTotal;
        float efficiency= Mathf.Clamp01(1f - (staticTotal / Mathf.Max(total, 0.001f))) * 100f;

        // Summary
        if (totalPowerValue) { totalPowerValue.text = $"{total:F1}W"; totalPowerValue.color = PowerColor(total / maxPowerW); }
        if (totalPowerBar)   { totalPowerBar.fillAmount = Mathf.Clamp01(total/maxPowerW); totalPowerBar.color = PowerColor(total/maxPowerW); }
        if (efficiencyValue) { efficiencyValue.text = $"{efficiency:F1}%"; efficiencyValue.color = efficiency>80f?SMDesign.C(SMDesign.Color.StatusGreen):SMDesign.C(SMDesign.Color.StatusOrange); }
        if (vddValue)        vddValue.text = $"{avgVdd:F3}V";
        if (vddDropValue)    { vddDropValue.text = $"↓{avgDrop:F2}%"; vddDropValue.color = avgDrop>3f?SMDesign.C(SMDesign.Color.StatusOrange):SMDesign.C(SMDesign.Color.TextSecondary); }

        // Breakdown rows (top 5 power consumers)
        var sorted = new List<PowerState>(states.Values);
        sorted.Sort((a,b) => b.totalPower.CompareTo(a.totalPower));
        if (breakdownList != null && breakdownRowPrefab != null)
        {
            foreach (Transform c in breakdownList) Destroy(c.gameObject);
            int shown = 0;
            foreach (var ps in sorted)
            {
                if (shown++ >= 5) break;
                var row = Instantiate(breakdownRowPrefab, breakdownList);
                SetBreakdownRow(row, ps, total);
            }
        }

        // AI insights
        BuildAIInsights(states, total, efficiency, gatedCount);

        // Graph
        powerTrace?.AddSample(simTime, total);
    }

    public void ResetDisplay()
    {
        if (totalPowerValue) totalPowerValue.text = "—";
        if (efficiencyValue) efficiencyValue.text = "—";
        if (vddValue)        vddValue.text        = "—";
        if (breakdownList != null) foreach (Transform c in breakdownList) Destroy(c.gameObject);
        if (aiInsightsList != null) foreach (Transform c in aiInsightsList) Destroy(c.gameObject);
        powerTrace?.Reset();
    }

    // ── Breakdown row ─────────────────────────────────────────────────
    void SetBreakdownRow(GameObject row, PowerState ps, float total)
    {
        // Row prefab:
        //   HLayout: NameText | DynBar (Filled Image) | TotalText | GatedPill
        var name  = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        var dynBar= row.transform.Find("DynBar")?.GetComponent<Image>();
        var val   = row.transform.Find("TotalText")?.GetComponent<TextMeshProUGUI>();
        var gated = row.transform.Find("GatedPill")?.gameObject;

        if (name)   name.text  = ps.label.Length > 12 ? ps.label.Substring(0,12) : ps.label;
        if (dynBar) { dynBar.fillAmount = Mathf.Clamp01(ps.totalPower/maxPowerW*3f); dynBar.color = PowerColor(ps.totalPower/20f); }
        if (val)    { val.text = $"{ps.totalPower:F1}W"; val.color = PowerColor(ps.totalPower/20f); }
        if (gated != null) gated.SetActive(ps.isPowerGated);
    }

    // ── AI insights ───────────────────────────────────────────────────
    void BuildAIInsights(Dictionary<string, PowerState> states, float total, float efficiency, int gated)
    {
        if (aiInsightsList == null || aiInsightCardPrefab == null) return;
        foreach (Transform c in aiInsightsList) Destroy(c.gameObject);

        var insights = new List<(string title, string desc, Color32 accent)>();

        // Identify power leakage
        float leakRatio = 0f;
        foreach (var ps in states.Values) leakRatio += ps.staticPower;
        leakRatio /= Mathf.Max(total, 0.001f);
        if (leakRatio > 0.15f)
            insights.Add(("Power Leakage Detected", $"Static leakage is {leakRatio*100f:F1}% of total. Suggest migrating non-critical simulations.", SMDesign.Color.StatusOrange));

        // Low efficiency
        if (efficiency < 75f)
            insights.Add(("Low Power Efficiency", $"Efficiency at {efficiency:F1}%. Enable power gating on idle nodes to recover.", SMDesign.Color.StatusYellow));

        // Voltage droop warning
        foreach (var ps in states.Values)
            if (ps.voltageDropPercent > 3f)
            {
                insights.Add(($"Vdd Droop on {ps.label}", $"Voltage drop of {ps.voltageDropPercent:F2}% detected. Add decoupling capacitors.", SMDesign.Color.StatusOrange));
                break;
            }

        // Efficiency milestone
        if (efficiency > 90f)
            insights.Add(("Efficiency Milestone", $"System-wide power efficiency reached {efficiency:F1}% due to neural-node balancing.", SMDesign.Color.StatusGreen));

        foreach (var (title, desc, accent) in insights)
        {
            var card = Instantiate(aiInsightCardPrefab, aiInsightsList);
            var accentBar = card.transform.Find("AccentBar")?.GetComponent<Image>();
            var titleTmp  = card.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            var descTmp   = card.transform.Find("DescText")?.GetComponent<TextMeshProUGUI>();
            if (accentBar) accentBar.color = SMDesign.C(accent);
            if (titleTmp)  titleTmp.text   = title;
            if (descTmp)   descTmp.text    = desc;
        }

        // "Apply Optimization" button text
        applyGatingBtn?.GetComponentInChildren<TextMeshProUGUI>()?.SetText(
            gated > 0 ? $"Gating {gated} nodes active" : "Apply Power Gating");
    }

    void OnApplyGating()
    {
        if (_lastStates == null) return;
        PowerModel.ApplyPowerGating(_lastStates);
        EditorManager.Instance.editorUI.ShowToast("AI Power Gating applied — idle nodes gated.", SMDesign.Color.StatusGreen);
    }

    Color PowerColor(float t01)
    {
        if (t01 < 0.5f) return SMDesign.C(SMDesign.Color.StatusGreen);
        if (t01 < 0.75f)return SMDesign.C(SMDesign.Color.StatusYellow);
        if (t01 < 0.9f) return SMDesign.C(SMDesign.Color.StatusOrange);
        return SMDesign.C(SMDesign.Color.StatusRed);
    }
}

// ═══════════════════════════════════════════════════════════════════════
// POWER TRACE GRAPH — smooth area chart
// ═══════════════════════════════════════════════════════════════════════
public class PowerTraceGraph : MonoBehaviour
{
    public RawImage graphImage;
    public int texW = 260, texH = 80, maxSamples = 120;
    public float maxPower = 300f;

    Texture2D    _tex;
    List<float>  _samples = new();

    void Awake()
    {
        _tex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
        _tex.filterMode = FilterMode.Bilinear;
        if (graphImage) graphImage.texture = _tex;
        Clear();
    }

    public void Reset()   { _samples.Clear(); Clear(); _tex.Apply(); }

    public void AddSample(float time, float power)
    {
        _samples.Add(power);
        if (_samples.Count > maxSamples) _samples.RemoveAt(0);
        Redraw();
    }

    void Redraw()
    {
        Clear();
        int n = _samples.Count; if (n < 2) { _tex.Apply(); return; }
        int px0=0, py0=0;

        for (int i = 0; i < n; i++)
        {
            int px = Mathf.RoundToInt((float)i/(maxSamples-1)*(texW-1));
            int py = Mathf.RoundToInt(Mathf.Clamp01(_samples[i]/maxPower)*(texH-1));

            // Fill below line
            Color fillCol = new Color(0.11f, 0.50f, 0.90f, 0.20f);
            for (int y = 0; y < py; y++) BlendPx(px, y, fillCol);

            if (i > 0) Bresenham(px0, py0, px, py, SMDesign.C(SMDesign.Color.AccentBlue));
            if (i == n-1) for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++) SetPx(px+dx,py+dy,SMDesign.C(SMDesign.Color.AccentBlueBright));

            px0=px; py0=py;
        }
        _tex.Apply();
    }

    void Clear()
    {
        var p=new Color[texW*texH]; var bg=SMDesign.C(SMDesign.Color.BgSecondary);
        for(int i=0;i<p.Length;i++)p[i]=bg; _tex.SetPixels(p);
    }

    void Bresenham(int x0,int y0,int x1,int y1,Color c){int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=(dx>dy?dx:-dy)/2,e2;while(true){SetPx(x0,y0,c);if(x0==x1&&y0==y1)break;e2=err;if(e2>-dx){err-=dy;x0+=sx;}if(e2<dy){err+=dx;y0+=sy;}}}
    void BlendPx(int x,int y,Color src){if(x<0||x>=texW||y<0||y>=texH)return;Color d=_tex.GetPixel(x,y);Color b=Color.Lerp(d,src,src.a);b.a=1;_tex.SetPixel(x,y,b);}
    void SetPx(int x,int y,Color c){if(x>=0&&x<texW&&y>=0&&y<texH)_tex.SetPixel(x,y,c);}

    // Expose color references
    static Color AccentBlueBright => SMDesign.C(SMDesign.Color.AccentBlueBright);
}
