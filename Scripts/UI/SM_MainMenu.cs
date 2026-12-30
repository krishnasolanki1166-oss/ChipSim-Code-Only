using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// NEW PROJECT SCREEN — hero card + 6 template cards with badges and tags.
/// Matches mockup screen 3.
/// </summary>
public class SM_MainMenu : MonoBehaviour
{
    [Header("Scene")]    public string editorScene = "EditorScene";
    [Header("Canvas")]   public CanvasGroup rootCG;
    [Header("Top Bar")]  public TextMeshProUGUI welcomeText;
    [Header("Hero")]
    public Button createScratchBtn;
    public Button importConfigBtn;
    [Header("Templates")]
    public Transform  templateGrid;
    public GameObject templateCardPrefab;

    // ── Template definitions ──────────────────────────────────────────
    static readonly SMTemplateInfo[] Templates =
    {
        new("RISC-V Core",        "A 32-bit single-issue in-order core implementing the RV32IMC instruction set.",
            ChipTemplate.CPU,    new[]{"32-bit","Open Source"}, "INDUSTRY STD", BadgeKind.Industry),
        new("Memory Controller",  "High-bandwidth DDR5 controller with integrated ECC and low-latency interface.",
            ChipTemplate.Memory, new[]{"DDR5","ECC"},           "",              BadgeKind.None),
        new("AI Accelerator",     "Systolic array optimised for INT8 matrix multiplication and tensor processing.",
            ChipTemplate.Neural, new[]{"Systolic","TPU-like"},  "TRENDING",      BadgeKind.Trending),
        new("IoT SoC",            "Ultra-low power SoC with integrated Bluetooth 5.0 and RF frontend.",
            ChipTemplate.IoT,    new[]{"BLE 5.0","LPWA"},       "",              BadgeKind.None),
        new("High-Power GPU",     "Massively parallel architecture with 2048 compute units for rendering.",
            ChipTemplate.GPU,    new[]{"SIMD","Compute"},       "",              BadgeKind.None),
        new("Custom ASIC",        "Application-specific hardware for specialised encryption or signal processing.",
            ChipTemplate.Custom, new[]{"HDL-Ready","Verilog"},  "",              BadgeKind.None),
    };

    void Start()
    {
        if (rootCG) rootCG.alpha = 0;
        StartCoroutine(FadeIn(0.4f));
        if (welcomeText && UserSession.Current != null)
            welcomeText.text = $"Welcome, {UserSession.Current.username}";
        createScratchBtn?.onClick.AddListener(() => Launch(null));
        importConfigBtn?.onClick.AddListener(()  => Launch(null));
        PopulateGrid();
    }

    void PopulateGrid()
    {
        if (!templateGrid || !templateCardPrefab) return;
        foreach (Transform c in templateGrid) Destroy(c.gameObject);
        foreach (var t in Templates)
        {
            var card = Instantiate(templateCardPrefab, templateGrid);
            var ctrl = card.GetComponent<SM_TemplateCard>() ?? card.AddComponent<SM_TemplateCard>();
            SMTemplateInfo captured = t;
            ctrl.Initialize(t, () => Launch(captured));
        }
    }

    void Launch(SMTemplateInfo info)
    {
        EditorContext.SelectedTemplate = info == null
            ? new TemplateData("Blank","",ChipTemplate.Blank,"")
            : new TemplateData(info.name, info.description, info.template, "");
        StartCoroutine(FadeLoad(editorScene));
    }

    IEnumerator FadeIn(float d){if(!rootCG)yield break;float t=0;while(t<d){t+=Time.deltaTime;rootCG.alpha=t/d;yield return null;}rootCG.alpha=1;}
    IEnumerator FadeLoad(string s){if(rootCG){float t=0;while(t<0.3f){t+=Time.deltaTime;rootCG.alpha=1-t/0.3f;yield return null;}}SceneManager.LoadScene(s);}
}

// ─── Template info ────────────────────────────────────────────────────
public enum BadgeKind { None, Industry, Trending }
public class SMTemplateInfo
{
    public string name, description; public ChipTemplate template;
    public string[] tags; public string badgeText; public BadgeKind badge;
    public SMTemplateInfo(string n,string d,ChipTemplate t,string[]tags,string bt,BadgeKind bk)
    {name=n;description=d;template=t;this.tags=tags;badgeText=bt;badge=bk;}
}

// ─── Template card ────────────────────────────────────────────────────
/// <summary>
/// Attach to TemplateCard prefab.
/// Prefab: CardBg(Image) | BadgePill(Image+TMP) | ThumbImage | NameText | DescText | TagsRow | BorderHighlight
/// </summary>
public class SM_TemplateCard : MonoBehaviour
{
    public Image           cardBg, borderHighlight, thumbImage;
    public GameObject      badgePill;
    public TextMeshProUGUI badgeLabel, nameText, descText;
    public Transform       tagsRow;
    public GameObject      tagPillPrefab;

    System.Action _action;

    public void Initialize(SMTemplateInfo info, System.Action onSelect)
    {
        _action = onSelect;
        if (nameText) nameText.text = info.name;
        if (descText) descText.text = info.description;

        if (badgePill)
        {
            bool has = !string.IsNullOrEmpty(info.badgeText);
            badgePill.SetActive(has);
            if (has)
            {
                if (badgeLabel) badgeLabel.text = info.badgeText;
                var img = badgePill.GetComponent<Image>();
                if (img) img.color = info.badge == BadgeKind.Trending
                    ? SMDesign.C(SMDesign.Color.StatusYellow)
                    : SMDesign.C(SMDesign.Color.StatusGreen);
            }
        }

        if (tagsRow && tagPillPrefab)
        {
            foreach (Transform c in tagsRow) Destroy(c.gameObject);
            foreach (var tag in info.tags)
            {
                var pill = Instantiate(tagPillPrefab, tagsRow);
                var t = pill.GetComponentInChildren<TextMeshProUGUI>();
                if (t) t.text = tag;
            }
        }

        GetComponent<Button>()?.onClick.AddListener(() => _action?.Invoke());
        if (borderHighlight) borderHighlight.color = SMDesign.C(SMDesign.Color.BorderSubtle);

        var et = GetComponent<UnityEngine.EventSystems.EventTrigger>()
              ?? gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        AddET(et, UnityEngine.EventSystems.EventTriggerType.PointerEnter, _=>Hover(true));
        AddET(et, UnityEngine.EventSystems.EventTriggerType.PointerExit,  _=>Hover(false));
    }

    void Hover(bool on)
    {
        if (borderHighlight) borderHighlight.color = on ? SMDesign.C(SMDesign.Color.AccentBlue) : SMDesign.C(SMDesign.Color.BorderSubtle);
        StopAllCoroutines(); StartCoroutine(Scale(on?1.02f:1f));
    }

    IEnumerator Scale(float tgt){Vector3 s=transform.localScale,e=Vector3.one*tgt;float t=0;while(t<0.1f){t+=Time.deltaTime;transform.localScale=Vector3.Lerp(s,e,t/0.1f);yield return null;}transform.localScale=e;}

    void AddET(UnityEngine.EventSystems.EventTrigger et, UnityEngine.EventSystems.EventTriggerType type,
        UnityEngine.Events.UnityAction<UnityEngine.EventSystems.BaseEventData> cb)
    {
        var e=new UnityEngine.EventSystems.EventTrigger.Entry{eventID=type};
        e.callback.AddListener(cb); et.triggers.Add(e);
    }
}
