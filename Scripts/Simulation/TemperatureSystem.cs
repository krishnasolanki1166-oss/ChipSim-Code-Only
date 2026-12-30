using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// TEMPERATURE SYSTEM
/// ==================
/// Three interlocking classes:
///
///  1. ComponentTemperatureState  — data per component (temp, power, history)
///  2. TemperatureOverlay         — colours each component mesh from cool→hot
///  3. TemperatureHUDPanel        — corner panel: live readout, hotspot list,
///                                  die-temp bar, power draw bar
///
/// All pure C# — no Python, no shaders required (uses MaterialPropertyBlock).
///
/// Colour ramp (matches mockup screen 5):
///   ≤ 40 °C  →  teal    #00c2a8
///   40–70 °C →  yellow  #f59e0b
///   70–85 °C →  orange  #ff6b35
///   > 85 °C  →  red     #ef4444
/// </summary>

// ═══════════════════════════════════════════════════════════════════════
// 1. PER-COMPONENT TEMPERATURE STATE
// ═══════════════════════════════════════════════════════════════════════
public class ComponentTemperatureState
{
    public string   instanceId;
    public string   label;
    public float    currentTemp;        // °C
    public float    maxTemp;            // from ComponentDefinition
    public float    powerDissipation;   // Watts
    public float    peakTemp;           // highest seen this sim run
    public bool     isCritical => currentTemp >= maxTemp * 0.90f;
    public bool     isWarning  => currentTemp >= maxTemp * 0.75f && !isCritical;

    // Rolling history for sparkline (last 60 samples)
    public readonly Queue<float> history = new Queue<float>();
    public void PushHistory(float t)
    {
        history.Enqueue(t);
        if (history.Count > 60) history.Dequeue();
        if (t > peakTemp) peakTemp = t;
    }

    public float NormalisedTemp => Mathf.Clamp01(currentTemp / Mathf.Max(1f, maxTemp));
}

// ═══════════════════════════════════════════════════════════════════════
// 2. TEMPERATURE OVERLAY — tints component meshes by temperature
// ═══════════════════════════════════════════════════════════════════════
public class TemperatureOverlay : MonoBehaviour
{
    public static TemperatureOverlay Instance { get; private set; }

    [Header("Mode")]
    public bool overlayActive = false;   // toggled by UI button

    [Header("Colour Ramp")]
    public Color colorCool     = new Color(0.00f, 0.76f, 0.66f); // #00c2a8 teal
    public Color colorWarm     = new Color(0.96f, 0.62f, 0.04f); // #f59e0b amber
    public Color colorHot      = new Color(1.00f, 0.42f, 0.21f); // #ff6b35 orange
    public Color colorCritical = new Color(0.94f, 0.27f, 0.27f); // #ef4444 red

    [Header("Emission")]
    public float maxEmissionIntensity = 1.2f;

    // MaterialPropertyBlock pool (avoids GC)
    private readonly Dictionary<Renderer, MaterialPropertyBlock> _mpbs = new();
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColor     = Shader.PropertyToID("_BaseColor");

    void Awake() { if (Instance!=null){Destroy(gameObject);return;} Instance=this; }

    /// <summary>
    /// Called every simulation tick with fresh temperature states.
    /// </summary>
    public void ApplyTemperatures(Dictionary<string, ComponentTemperatureState> states)
    {
        if (!overlayActive) return;

        foreach (var kvp in states)
        {
            var go = EditorManager.Instance.componentPlacer.GetObject(kvp.Key);
            if (go == null) continue;

            Color tintColor = TempToColor(kvp.Value.NormalisedTemp);
            float emission  = kvp.Value.NormalisedTemp * maxEmissionIntensity;

            foreach (var rend in go.GetComponentsInChildren<Renderer>())
            {
                if (!_mpbs.TryGetValue(rend, out var mpb))
                {
                    mpb = new MaterialPropertyBlock();
                    _mpbs[rend] = mpb;
                }
                rend.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor,     tintColor);
                mpb.SetColor(EmissionColor, tintColor * emission);
                rend.SetPropertyBlock(mpb);
            }
        }
    }

    /// <summary>
    /// Restore all component materials to default when overlay is turned off.
    /// </summary>
    public void ClearOverlay()
    {
        foreach (var kvp in _mpbs)
        {
            if (kvp.Key == null) continue;
            kvp.Key.SetPropertyBlock(null);
        }
        _mpbs.Clear();
    }

    public void SetOverlayActive(bool active)
    {
        overlayActive = active;
        if (!active) ClearOverlay();
    }

    public Color TempToColor(float t01)
    {
        if (t01 < 0.33f) return Color.Lerp(colorCool,     colorWarm,     t01 / 0.33f);
        if (t01 < 0.66f) return Color.Lerp(colorWarm,     colorHot,      (t01-0.33f)/0.33f);
                         return Color.Lerp(colorHot,      colorCritical, (t01-0.66f)/0.34f);
    }
}

// ═══════════════════════════════════════════════════════════════════════
// 3. TEMPERATURE HUD PANEL (corner overlay during simulation)
// ═══════════════════════════════════════════════════════════════════════
/// <summary>
/// Attach to the TempHUDPanel in EditorHUDCanvas.
///
/// Hierarchy:
///   TempHUDPanel (Image, BgPanel, rounded 8, 280px wide)
///     Header (HLayout)
///       Title "THERMAL MONITOR" (TMP 11, TextMuted)
///       OverlayToggleBtn (Button, TMP 11) "Show Heat Map"
///     DieTempRow
///       DieTempLabel (TMP 10, TextMuted) "DIE TEMP"
///       DieTempValue (TMP JetBrains 22, white) ← dieTempValue
///       DieTempBar (Image, Filled Horiz, 200×4) ← dieTempBar
///     PowerRow
///       PowerLabel (TMP 10, TextMuted) "POWER DRAW"
///       PowerValue (TMP JetBrains 22, white) ← powerValue
///       PowerBar   (Image, Filled Horiz, 200×4) ← powerBar
///     HotspotHeader (TMP 10, TextMuted) "HOTSPOTS"
///     HotspotList (VLayout, spacing 4) ← hotspotList
///       [HotspotRow prefabs spawned here]
///     SparklineImage (RawImage, 260×50) ← sparklineImage
/// </summary>
public class TemperatureHUDPanel : MonoBehaviour
{
    [Header("Die Temp")]
    public TextMeshProUGUI dieTempValue;
    public Image           dieTempBar;

    [Header("Power")]
    public TextMeshProUGUI powerValue;
    public Image           powerBar;

    [Header("Hotspot list")]
    public Transform  hotspotList;
    public GameObject hotspotRowPrefab;

    [Header("Sparkline (avg temp over time)")]
    public RawImage sparklineImage;
    public int      sparkW = 260, sparkH = 50;

    [Header("Overlay toggle")]
    public Button overlayToggleBtn;
    public TextMeshProUGUI overlayToggleLabel;

    [Header("Max scale")]
    public float maxDisplayTemp  = 120f;
    public float maxDisplayPower = 300f;

    private Texture2D _spark;
    private readonly Queue<float> _avgHistory = new Queue<float>();
    private bool _overlayOn = false;

    void Awake()
    {
        _spark = new Texture2D(sparkW, sparkH, TextureFormat.RGBA32, false);
        _spark.filterMode = FilterMode.Bilinear;
        if (sparklineImage) sparklineImage.texture = _spark;
        ClearSpark();

        overlayToggleBtn?.onClick.AddListener(ToggleOverlay);
        gameObject.SetActive(false);
    }

    // ── Public update called each sim tick ────────────────────────────
    public void UpdateDisplay(Dictionary<string, ComponentTemperatureState> states)
    {
        if (states == null || states.Count == 0) return;

        // Aggregate
        float maxTemp = 0f, totalPower = 0f;
        var hotspots = new List<ComponentTemperatureState>();

        foreach (var s in states.Values)
        {
            if (s.currentTemp > maxTemp)     maxTemp = s.currentTemp;
            totalPower += s.powerDissipation;
            if (s.isWarning || s.isCritical) hotspots.Add(s);
        }

        // Sort hotspots hottest first
        hotspots.Sort((a,b) => b.currentTemp.CompareTo(a.currentTemp));

        // Die temp
        if (dieTempValue)
        {
            dieTempValue.text = $"{maxTemp:F1}°C";
            dieTempValue.color = TempColor(maxTemp);
        }
        if (dieTempBar)
        {
            dieTempBar.fillAmount = Mathf.Clamp01(maxTemp / maxDisplayTemp);
            dieTempBar.color      = TempColor(maxTemp);
        }

        // Power draw
        if (powerValue)  powerValue.text = $"{totalPower:F1}W";
        if (powerBar)    powerBar.fillAmount = Mathf.Clamp01(totalPower / maxDisplayPower);

        // Hotspot rows
        if (hotspotList != null && hotspotRowPrefab != null)
        {
            foreach (Transform c in hotspotList) Destroy(c.gameObject);
            int shown = 0;
            foreach (var s in hotspots)
            {
                if (shown++ >= 4) break;
                var row = Instantiate(hotspotRowPrefab, hotspotList);
                SetRowData(row, s);
            }
        }

        // Sparkline
        float avgTemp = 0f;
        foreach (var s in states.Values) avgTemp += s.currentTemp;
        avgTemp /= states.Count;
        _avgHistory.Enqueue(avgTemp);
        if (_avgHistory.Count > sparkW) _avgHistory.Dequeue();
        DrawSparkline();

        // Apply mesh overlay
        if (_overlayOn) TemperatureOverlay.Instance?.ApplyTemperatures(states);
    }

    public void ResetDisplay()
    {
        _avgHistory.Clear(); ClearSpark();
        if (dieTempValue)  dieTempValue.text  = "—";
        if (powerValue)    powerValue.text     = "—";
        if (dieTempBar)    dieTempBar.fillAmount = 0;
        if (powerBar)      powerBar.fillAmount   = 0;
        if (hotspotList != null) foreach (Transform c in hotspotList) Destroy(c.gameObject);
    }

    // ── Hotspot row ───────────────────────────────────────────────────
    void SetRowData(GameObject row, ComponentTemperatureState s)
    {
        // Row prefab structure:
        //   HotspotRow (HLayout)
        //     DotImage (Image, 6×6, circle)
        //     NameText (TMP 12, white)
        //     TempText (TMP 12, JetBrains, right-aligned)
        //     SeverityPill (Image + TMP 10)

        var dot  = row.transform.Find("DotImage")?.GetComponent<Image>();
        var name = row.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        var temp = row.transform.Find("TempText")?.GetComponent<TextMeshProUGUI>();
        var pill = row.transform.Find("SeverityPill");

        if (dot)  dot.color  = TempColor(s.currentTemp);
        if (name) name.text  = string.IsNullOrEmpty(s.label) ? s.instanceId.Substring(0,8) : s.label;
        if (temp) { temp.text = $"{s.currentTemp:F0}°C"; temp.color = TempColor(s.currentTemp); }

        if (pill != null)
        {
            var pillImg = pill.GetComponent<Image>();
            var pillTxt = pill.GetComponentInChildren<TextMeshProUGUI>();
            if (s.isCritical)
            {
                if (pillImg) pillImg.color = SMDesign.C(SMDesign.Color.StatusRed);
                if (pillTxt) pillTxt.text  = "CRITICAL";
            }
            else
            {
                if (pillImg) pillImg.color = SMDesign.C(SMDesign.Color.StatusOrange);
                if (pillTxt) pillTxt.text  = "WARNING";
            }
        }
    }

    // ── Sparkline ─────────────────────────────────────────────────────
    void DrawSparkline()
    {
        ClearSpark();
        var arr = new List<float>(_avgHistory);
        int n = arr.Count;
        if (n < 2) { _spark.Apply(); return; }

        int prevX = 0, prevY = 0;
        for (int i = 0; i < n; i++)
        {
            int px = Mathf.RoundToInt((float)i/(n-1)*(sparkW-1));
            int py = Mathf.RoundToInt(Mathf.Clamp01(arr[i]/maxDisplayTemp)*(sparkH-1));
            if (i > 0) Bresenham(prevX, prevY, px, py, TempColor(arr[i]));
            prevX = px; prevY = py;
        }
        _spark.Apply();
    }

    void ClearSpark()
    {
        var px = new Color[sparkW*sparkH];
        var bg = SMDesign.C(SMDesign.Color.BgSecondary);
        for (int i=0;i<px.Length;i++) px[i]=bg;
        _spark.SetPixels(px);
    }

    void Bresenham(int x0,int y0,int x1,int y1,Color c)
    {
        int dx=Mathf.Abs(x1-x0),sx=x0<x1?1:-1,dy=Mathf.Abs(y1-y0),sy=y0<y1?1:-1,err=(dx>dy?dx:-dy)/2,e2;
        while(true){Set(x0,y0,c);if(x0==x1&&y0==y1)break;e2=err;if(e2>-dx){err-=dy;x0+=sx;}if(e2<dy){err+=dx;y0+=sy;}}
    }
    void Set(int x,int y,Color c){if(x>=0&&x<sparkW&&y>=0&&y<sparkH)_spark.SetPixel(x,y,c);}

    // ── Overlay toggle ────────────────────────────────────────────────
    void ToggleOverlay()
    {
        _overlayOn = !_overlayOn;
        TemperatureOverlay.Instance?.SetOverlayActive(_overlayOn);
        if (overlayToggleLabel) overlayToggleLabel.text = _overlayOn ? "Hide Heat Map" : "Show Heat Map";
    }

    Color TempColor(float temp)
    {
        float t01 = Mathf.Clamp01(temp / maxDisplayTemp);
        if (t01 < 0.35f) return SMDesign.C(SMDesign.Color.StatusGreen);
        if (t01 < 0.65f) return SMDesign.C(SMDesign.Color.StatusYellow);
        if (t01 < 0.85f) return SMDesign.C(SMDesign.Color.StatusOrange);
        return SMDesign.C(SMDesign.Color.StatusRed);
    }
}
