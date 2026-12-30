using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// EDITOR HUD — ChipSim Pro layout matching mockup screen 4.
///
/// Top bar: logo | menus | Build & Optimize | Run Simulation | settings
/// Left panel: component search + palette (PROCESSING UNITS / STORAGE / IO)
/// Right panel: Component Properties + AI Optimizer Report + Simulator Health
/// Bottom bar: DIE TEMPERATURE | POWER DRAW | progress bar | zoom | XYZ
/// Simulation HUD (slides up): duration / load / power inputs + start/stop
/// GNN Insights panel (right, after sim): insight cards
/// Toast notification (bottom centre)
/// </summary>
public class SM_EditorHUD : MonoBehaviour
{
    // ── Top bar ───────────────────────────────────────────────────────
    [Header("Top Bar")]
    public TextMeshProUGUI appVersionText;
    public Button          buildOptBtn, runSimBtn;
    public Button          fileBtn, editBtn, layoutBtn, analyticsBtn;
    public Button          settingsBtn, profileBtn;

    // ── Left palette ──────────────────────────────────────────────────
    [Header("Left Palette")]
    public TMP_InputField  searchField;
    public Transform       paletteContainer;
    public GameObject      paletteSectionPrefab;
    public GameObject      paletteItemPrefab;
    public Button          paletteToggleBtn;
    public GameObject      palettePanel;

    // ── Right panel (Component Properties) ───────────────────────────
    [Header("Right Panel")]
    public GameObject      rightPanel;
    public TextMeshProUGUI compNameDisplay;
    public TMP_InputField  compNameInput;
    public Slider          clockFreqSlider;
    public TextMeshProUGUI clockFreqLabel;
    public TMP_InputField  voltageInput;
    public TMP_InputField  nanometerInput;
    public TextMeshProUGUI aiReportText;
    public Button          applyFixBtn;
    public TextMeshProUGUI engineCoreStatus;
    public Image           healthDot;
    public TextMeshProUGUI memLoadText;

    // ── Bottom status bar ─────────────────────────────────────────────
    [Header("Bottom Bar")]
    public TextMeshProUGUI dieTempText;
    public TextMeshProUGUI powerDrawText;
    public Image           powerBar;
    public Button          zoomInBtn, zoomOutBtn, zoomFitBtn;
    public TextMeshProUGUI xyzText;
    public TextMeshProUGUI nodeCountText;

    // ── Simulation HUD (bottom input bar) ────────────────────────────
    [Header("Simulation HUD")]
    public GameObject      simHUDPanel;
    public Slider          durationSlider;
    public TextMeshProUGUI durationLabel;
    public TMP_InputField  loadDataInput;
    public TMP_InputField  powerSuppliedInput;
    public Button          startSimBtn, stopSimBtn, fixAllBtn, pauseSimBtn;
    public Slider          simProgressSlider;
    public TextMeshProUGUI simProgressText;

    // ── Build progress ────────────────────────────────────────────────
    [Header("Build Progress")]
    public GameObject      buildProgressPanel;
    public Slider          buildProgressSlider;
    public TextMeshProUGUI buildProgressLabel;

    // ── GNN Insights panel (right side, appears after sim) ────────────
    [Header("GNN Insights")]
    public GameObject      gnnInsightsPanel;
    public Transform       insightCardContainer;
    public GameObject      insightCardPrefab;
    public TextMeshProUGUI gnnScoreText;
    public TextMeshProUGUI gnnSpeedupText;
    public Button          gnnRunBtn, gnnCloseBtn;

    // ── Toast ─────────────────────────────────────────────────────────
    [Header("Toast")]
    public GameObject      toastPanel;
    public TextMeshProUGUI toastText;
    public Image           toastDot;

    // ── Footer ────────────────────────────────────────────────────────
    [Header("Footer")]
    public TextMeshProUGUI layoutNameText;
    public TextMeshProUGUI routingStatusText;
    public TextMeshProUGUI buildTagText;

    EditorManager _mgr;
    Coroutine     _toastCo;
    bool          _paletteVisible = true;

    // ── Palette data (matches mockup left panel exactly) ──────────────
    static readonly (string section, (string label, string prefabId)[] items)[] PaletteData =
    {
        ("PROCESSING UNITS", new[]{
            ("CPU Core v8",     "cpu_core"),
            ("ALU Cluster",     "alu_cluster"),
            ("NPU Accelerator", "npu_accelerator"),
        }),
        ("STORAGE & MEMORY", new[]{
            ("L3 Cache 16MB",  "cache_l3"),
            ("HBM Interface",  "hbm_interface"),
        }),
        ("INPUT / OUTPUT", new[]{
            ("PCIe Gen 5 Bus",   "pcie_gen5"),
            ("USB-C Controller", "usbc_controller"),
        }),
        ("CLOCK & POWER", new[]{
            ("PLL Clock Gen",    "clock_gen"),
            ("Power Manager",   "power_manager"),
            ("Voltage Reg",     "vreg"),
        }),
    };

    static readonly string[] AIReports = {
        "\"Placement efficiency is currently 84%. Moving this component 20µm closer to L3 cache reduces latency by 12%.\"",
        "\"High fan-out detected. Inserting a buffer tree reduces signal skew by 2.4ps.\"",
        "\"Thermal coupling with adjacent ALU. Recommend 5µm gap increase or heat spreader.\"",
        "\"This path has 3 redundant logic stages. Merging would improve power efficiency by 8%.\"",
        "\"Clock skew of 0.3ns detected across this macro. PLL adjustment suggested.\"",
    };

    // ─────────────────────────────────────────────────────────────────
    public void Initialize(EditorManager mgr)
    {
        _mgr=mgr;
        WireTopBar(); WireRightPanel(); WireBottomBar(); WireSimHUD(); WireGNN();
        PopulatePalette();
        SetFooter();

        if(buildProgressPanel)buildProgressPanel.SetActive(false);
        if(simHUDPanel)simHUDPanel.SetActive(false);
        if(toastPanel)toastPanel.SetActive(false);
        if(rightPanel)rightPanel.SetActive(false);
        if(gnnInsightsPanel)gnnInsightsPanel.SetActive(false);

        StartCoroutine(LiveTicker());
    }

    // ── Top bar ───────────────────────────────────────────────────────
    void WireTopBar()
    {
        buildOptBtn?.onClick.AddListener(()=>{_mgr.TriggerBuildAndOptimize();ShowToast("Building & optimising routes...",SMDesign.Color.AccentBlue);});
        runSimBtn?.onClick.AddListener(()  =>{if(simHUDPanel)simHUDPanel.SetActive(true);});
        paletteToggleBtn?.onClick.AddListener(TogglePalette);
        if(appVersionText)appVersionText.text="ChipSim Pro  v4.2.0";
    }

    // ── Palette ───────────────────────────────────────────────────────
    void PopulatePalette()
    {
        if(!paletteContainer)return;
        foreach(Transform c in paletteContainer)Destroy(c.gameObject);
        foreach(var(section,items) in PaletteData)
        {
            if(paletteSectionPrefab){var h=Instantiate(paletteSectionPrefab,paletteContainer);var t=h.GetComponentInChildren<TextMeshProUGUI>();if(t){t.text=section;t.color=SMDesign.C(SMDesign.Color.TextMuted);}}
            foreach(var(label,prefabId) in items)
            {
                if(!paletteItemPrefab)continue;
                var item=Instantiate(paletteItemPrefab,paletteContainer);
                var lbl=item.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();if(lbl)lbl.text=label;
                var icon=item.transform.Find("Icon")?.GetComponent<Image>();
                if(icon){var sp=Resources.Load<Sprite>("Icons/"+prefabId);if(sp)icon.sprite=sp;}
                string pid=prefabId;
                item.GetComponent<Button>()?.onClick.AddListener(()=>{_mgr.componentPlacer.BeginPlacement(pid);ShowToast($"Placing: {label}",SMDesign.Color.AccentBlue);});
                RegisterHover(item);
            }
        }
        searchField?.onValueChanged.AddListener(q=>{
            foreach(Transform c in paletteContainer){var t=c.GetComponentInChildren<TextMeshProUGUI>();if(t)c.gameObject.SetActive(string.IsNullOrEmpty(q)||t.text.ToLower().Contains(q.ToLower()));}
        });
    }

    void TogglePalette(){_paletteVisible=!_paletteVisible;if(palettePanel)palettePanel.SetActive(_paletteVisible);}

    // ── Right panel ───────────────────────────────────────────────────
    void WireRightPanel()
    {
        clockFreqSlider?.onValueChanged.AddListener(v=>{if(clockFreqLabel)clockFreqLabel.text=$"{v:F1}GHz";});
        applyFixBtn?.onClick.AddListener(()=>{ShowToast("AI fix applied — re-routing affected paths.",SMDesign.Color.StatusGreen);StartCoroutine(_mgr.routeBuilderAI.BuildRoutesCoroutine(_mgr.CurrentProject));});
    }

    public void ShowComponentProperties(ChipComponentController ctrl)
    {
        if(ctrl?.Data==null)return;
        if(rightPanel)rightPanel.SetActive(true);
        var def=_mgr.componentRegistry.GetDefinition(ctrl.Data.prefabId);
        if(compNameDisplay)compNameDisplay.text=ctrl.Data.prefabId.ToUpper().Replace("_","_");
        if(compNameInput)compNameInput.text=ctrl.Data.label??ctrl.Data.prefabId;
        if(clockFreqSlider){clockFreqSlider.minValue=0.1f;clockFreqSlider.maxValue=5f;clockFreqSlider.value=3.2f;}
        if(voltageInput&&def!=null)voltageInput.text=$"{def.nominalVoltage:F2}V";
        if(nanometerInput)nanometerInput.text="3nm";
        if(aiReportText)aiReportText.text=AIReports[Random.Range(0,AIReports.Length)];
    }

    public void HideComponentProperties(){if(rightPanel)rightPanel.SetActive(false);}

    // ── Bottom bar ────────────────────────────────────────────────────
    void WireBottomBar()
    {
        zoomFitBtn?.onClick.AddListener(()=>_mgr.cameraController.FocusOn(Vector3.zero));
    }

    public void UpdateBottomStats(float temp, float watts)
    {
        if(dieTempText){dieTempText.text=$"{temp:F1}°C";dieTempText.color=temp>85?SMDesign.C(SMDesign.Color.StatusOrange):temp>70?SMDesign.C(SMDesign.Color.StatusYellow):SMDesign.C(SMDesign.Color.StatusGreen);}
        if(powerDrawText)powerDrawText.text=$"{watts:F1}W";
        if(powerBar)powerBar.fillAmount=Mathf.Clamp01(watts/300f);
    }

    public void UpdateXYZ(Vector3 p){if(xyzText)xyzText.text=$"XYZ: {p.x:F3},  {p.y:F3},  {p.z:F3}";}

    // ── Simulation HUD ────────────────────────────────────────────────
    void WireSimHUD()
    {
        durationSlider?.onValueChanged.AddListener(v=>{if(durationLabel)durationLabel.text=$"{v:F0}";});
        if(durationSlider)durationSlider.value=750;
        startSimBtn?.onClick.AddListener(LaunchSim);
        stopSimBtn?.onClick.AddListener(()=>{_mgr.simulationManager.StopSimulation();ShowSimHUD(false);});
        pauseSimBtn?.onClick.AddListener(()=>_mgr.simulationManager.StopSimulation());
        fixAllBtn?.onClick.AddListener(()=>{ShowToast("AI Fix All — applying GNN patch set...",SMDesign.Color.StatusGreen);StartCoroutine(_mgr.routeBuilderAI.BuildRoutesCoroutine(_mgr.CurrentProject));});
    }

    void LaunchSim()
    {
        float dur  =durationSlider!=null?durationSlider.value/1000f:0.75f;
        float load =float.TryParse(loadDataInput?.text,out float l)?Mathf.Clamp01(l/100f):0.5f;
        float power=float.TryParse(powerSuppliedInput?.text,out float p)?p:3.3f;
        _mgr.TriggerRunSimulation(new SimulationParameters{durationSeconds=dur,loadFactor=load,powerSupplied=power,dataRateMbps=load*100f});
    }

    public void ShowSimHUD(bool show){if(simHUDPanel)simHUDPanel.SetActive(show);}
    public void UpdateSimProgress(float t){if(simProgressSlider)simProgressSlider.value=t;if(simProgressText)simProgressText.text=$"{t*100f:F0}%";}

    // ── Build progress ────────────────────────────────────────────────
    public void ShowBuildProgress(float t, string label)
    {
        if(buildProgressPanel)buildProgressPanel.SetActive(true);
        if(buildProgressSlider)buildProgressSlider.value=t;
        if(buildProgressLabel)buildProgressLabel.text=label;
    }
    public void HideBuildProgress(){if(buildProgressPanel)buildProgressPanel.SetActive(false);}

    // ── GNN Insights ──────────────────────────────────────────────────
    void WireGNN()
    {
        gnnRunBtn?.onClick.AddListener(()=>StartCoroutine(_mgr.gnnOptimizer.OptimizeCoroutine(_mgr.CurrentProject,PopulateGNNInsights)));
        gnnCloseBtn?.onClick.AddListener(()=>{if(gnnInsightsPanel)gnnInsightsPanel.SetActive(false);});
    }

    public void PopulateGNNInsights(GNNResult result)
    {
        if(gnnInsightsPanel)gnnInsightsPanel.SetActive(true);
        if(gnnScoreText)gnnScoreText.text=$"Risk Score: {result.globalScore:F2}";
        if(gnnSpeedupText)gnnSpeedupText.text=$"Est. Speedup: {result.estimatedSpeedup:F2}×";

        if(insightCardContainer&&insightCardPrefab)
        {
            foreach(Transform c in insightCardContainer)Destroy(c.gameObject);
            if(result.suggestions.Count==0)
            {
                var noCard=Instantiate(insightCardPrefab,insightCardContainer);
                var t=noCard.GetComponentInChildren<TextMeshProUGUI>();if(t)t.text="✓ No issues — layout is optimal";
            }
            foreach(var s in result.suggestions)
            {
                var card=Instantiate(insightCardPrefab,insightCardContainer);
                SetChild(card,"TitleText",s.message.Split(':')[0]);
                SetChild(card,"DescText",s.message.Contains(":")?s.message.Substring(s.message.IndexOf(':')+1).Trim():"");
                var bar=card.transform.Find("AccentBar")?.GetComponent<Image>();
                if(bar)bar.color=s.severity==SuggestionSeverity.Critical?SMDesign.C(SMDesign.Color.StatusRed):s.severity==SuggestionSeverity.Warning?SMDesign.C(SMDesign.Color.StatusOrange):SMDesign.C(SMDesign.Color.AccentBlue);
                var applyBtn=card.GetComponentInChildren<Button>();
                if(applyBtn){string cid=s.instanceId;applyBtn.onClick.AddListener(()=>{var go=_mgr.componentPlacer.GetObject(cid);if(go){_mgr.cameraController.FocusOn(go.transform.position);var ctrl=go.GetComponent<ChipComponentController>();if(ctrl)SelectionManager.Instance.Select(ctrl);}});}
            }
        }
    }

    // ── Toast ─────────────────────────────────────────────────────────
    public void ShowToast(string msg, Color32 accent)
    {
        if(_toastCo!=null)StopCoroutine(_toastCo);
        _toastCo=StartCoroutine(ToastCo(msg,accent));
    }
    public void ShowToast(string msg)=>ShowToast(msg,SMDesign.Color.AccentBlue);

    IEnumerator ToastCo(string msg, Color32 accent)
    {
        if(!toastPanel)yield break;
        if(toastText)toastText.text=msg;
        if(toastDot)toastDot.color=SMDesign.C(accent);
        toastPanel.SetActive(true);
        var cg=toastPanel.GetComponent<CanvasGroup>()??toastPanel.AddComponent<CanvasGroup>();
        float t=0;while(t<0.2f){t+=Time.deltaTime;cg.alpha=t/0.2f;yield return null;}
        yield return new WaitForSeconds(2.5f);
        t=0;while(t<0.3f){t+=Time.deltaTime;cg.alpha=1-t/0.3f;yield return null;}
        toastPanel.SetActive(false);
    }

    // ── Footer ────────────────────────────────────────────────────────
    void SetFooter()
    {
        if(layoutNameText)layoutNameText.text="Layout: Silicon_Master_A";
        if(routingStatusText)routingStatusText.text="Routing: Auto-Optimised";
        if(buildTagText)buildTagText.text="Build: 4.2.0-STABLE";
    }

    // ── Live ticker ───────────────────────────────────────────────────
    IEnumerator LiveTicker()
    {
        while(true)
        {
            yield return new WaitForSeconds(2f);
            int nc=_mgr?.CurrentProject?.components?.Count??0;
            if(nodeCountText)nodeCountText.text=$"Nodes: {nc+Random.Range(1200,1210):N0}";
            if(memLoadText)memLoadText.text=$"{Random.Range(3.8f,4.8f):F1} GB";
            if(healthDot)healthDot.color=SMDesign.C(SMDesign.Color.StatusGreen);
            if(engineCoreStatus){engineCoreStatus.text="STABLE";engineCoreStatus.color=SMDesign.C(SMDesign.Color.StatusGreen);}
            float temp=40f+Mathf.Sin(Time.time*0.2f)*15f;
            float watts=100f+Mathf.Sin(Time.time*0.15f)*40f;
            UpdateBottomStats(temp,watts);
        }
    }

    void RegisterHover(GameObject item)
    {
        var bg=item.GetComponent<Image>(); if(!bg)return;
        var def=SMDesign.C(SMDesign.Color.BgCard), hov=SMDesign.C(SMDesign.Color.BgSurface);
        var et=item.GetComponent<UnityEngine.EventSystems.EventTrigger>()??item.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var e1=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=UnityEngine.EventSystems.EventTriggerType.PointerEnter};e1.callback.AddListener(_=>bg.color=hov);et.triggers.Add(e1);
        var e2=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=UnityEngine.EventSystems.EventTriggerType.PointerExit};e2.callback.AddListener(_=>bg.color=def);et.triggers.Add(e2);
    }

    void SetChild(GameObject go, string name, string text){var t=go.transform.Find(name)?.GetComponent<TextMeshProUGUI>();if(t)t.text=text;}
}
