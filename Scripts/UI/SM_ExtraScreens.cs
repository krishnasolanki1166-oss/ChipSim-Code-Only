using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// ═══════════════════════════════════════════════════════════════════════
// CAUTION MARKER BILLBOARD — pulsing warning attached to component/route
// ═══════════════════════════════════════════════════════════════════════
public class CautionMarker : MonoBehaviour
{
    public TextMeshProUGUI iconText;
    public TextMeshProUGUI messageText;
    public Button          fixButton;
    public float pulseSpeed=2f, pulseAmt=0.12f;
    Camera _cam; Vector3 _baseScale;

    void Awake(){_cam=Camera.main;_baseScale=transform.localScale;if(iconText){iconText.text="⚠";iconText.color=SMDesign.C(SMDesign.Color.StatusOrange);}}

    public void SetMessage(string msg, Color32 col){if(messageText){messageText.text=msg;messageText.color=SMDesign.C(col);}}
    public void SetFixAction(System.Action fn){if(!fixButton)return;fixButton.onClick.RemoveAllListeners();if(fn!=null){fixButton.onClick.AddListener(()=>fn());fixButton.gameObject.SetActive(true);}else fixButton.gameObject.SetActive(false);}

    void LateUpdate()
    {
        if(_cam){Vector3 d=transform.position-_cam.transform.position;if(d!=Vector3.zero)transform.rotation=Quaternion.LookRotation(d);}
        transform.localScale=_baseScale*(1f+Mathf.Sin(Time.time*pulseSpeed)*pulseAmt);
    }
}

// ═══════════════════════════════════════════════════════════════════════
// GNN OPTIMIZATION REPORT SCREEN — matches mockup screen 7
// ═══════════════════════════════════════════════════════════════════════
public class SM_GNNReport : MonoBehaviour
{
    [Header("Top Bar")]
    public TextMeshProUGUI runIdText;
    public Button          exportBtn, applyAllBtn;

    [Header("Metric Cards")]
    public TextMeshProUGUI optScoreValue, optScoreDelta;
    public Image           optScoreBar;
    public TextMeshProUGUI pathLatencyValue, powerEffValue, thermalDeltaValue;

    [Header("Action Cards")]
    public Transform  actionsContainer;
    public GameObject actionCardPrefab;

    [Header("Deploy Modal")]
    public SM_ConfirmDeployModal confirmModal;

    static readonly (string title, string badge, string desc, Color32 accent)[] Actions =
    {
        ("Reroute Layer 4 Path A",        "CRITICAL",  "High congestion. Diverting through V-Channel 2 reduces latency by 4.2ps.",  new Color32(239,68,68,255)),
        ("Decrease Clock Speed Core 2",   "THERMAL",   "Throttle core 2 by 150MHz to resolve thermal hotspot at center die.",        new Color32(245,158,11,255)),
        ("Increase L3 Cache Proximity",   "LATENCY",   "Relocate L3 bank 4 closer to Core 7 to optimise memory fetch cycles.",       new Color32(29,127,229,255)),
        ("Toggle Power Gating Cluster B", "EFFICIENCY","Enable aggressive power gating on non-critical inference nodes.",              new Color32(52,211,153,255)),
    };

    void Start()
    {
        if(runIdText)runIdText.text=$"Run ID: #GNN-{Random.Range(700,800)}-X{Random.Range(80,99)}";
        exportBtn?.onClick.AddListener(()=>Debug.Log("Export report…"));
        applyAllBtn?.onClick.AddListener(()=>confirmModal?.Show(OnDeployConfirmed));

        if(optScoreValue)   optScoreValue.text  ="94%";
        if(optScoreDelta)   optScoreDelta.text  ="+12%";
        if(optScoreBar)     optScoreBar.fillAmount=0.94f;
        if(pathLatencyValue)pathLatencyValue.text="-18.4 ps";
        if(powerEffValue)   powerEffValue.text  ="+22 %";
        if(thermalDeltaValue)thermalDeltaValue.text="-14 °C";

        if(actionsContainer&&actionCardPrefab)
        {
            foreach(Transform c in actionsContainer)Destroy(c.gameObject);
            foreach(var(title,badge,desc,accent) in Actions)
            {
                var card=Instantiate(actionCardPrefab,actionsContainer);
                Set(card,"TitleText",title); Set(card,"DescText",desc);
                var bar=card.transform.Find("AccentBar")?.GetComponent<Image>();if(bar)bar.color=SMDesign.C(accent);
                var pill=card.transform.Find("BadgePill"); if(pill){var img=pill.GetComponent<Image>();if(img)img.color=SMDesign.C(accent);Set(pill.gameObject,"BadgeText",badge);}
            }
        }
    }

    void OnDeployConfirmed()=>SceneManager.LoadScene("SuccessScene");
    void Set(GameObject go,string name,string text){var t=go.transform.Find(name)?.GetComponent<TextMeshProUGUI>();if(t)t.text=text;}
}

// ═══════════════════════════════════════════════════════════════════════
// CONFIRM DEPLOY MODAL — matches mockup screen 8
// ═══════════════════════════════════════════════════════════════════════
public class SM_ConfirmDeployModal : MonoBehaviour
{
    public CanvasGroup     modalCG;
    public Button          cancelBtn, confirmBtn;
    public TextMeshProUGUI latencyValue, efficiencyValue;

    System.Action _onConfirm;

    void Awake()
    {
        gameObject.SetActive(false);
        cancelBtn?.onClick.AddListener(()=>StartCoroutine(FadeOut(0.2f,()=>gameObject.SetActive(false))));
        confirmBtn?.onClick.AddListener(()=>{StartCoroutine(FadeOut(0.2f,()=>{gameObject.SetActive(false);_onConfirm?.Invoke();}));});
    }

    public void Show(System.Action onConfirm)
    {
        _onConfirm=onConfirm;
        if(latencyValue)latencyValue.text="12.4%";
        if(efficiencyValue)efficiencyValue.text="5.2%";
        gameObject.SetActive(true);
        StartCoroutine(FadeIn(0.2f));
    }

    IEnumerator FadeIn(float d){if(!modalCG)yield break;modalCG.alpha=0;float t=0;while(t<d){t+=Time.deltaTime;modalCG.alpha=t/d;yield return null;}modalCG.alpha=1;}
    IEnumerator FadeOut(float d,System.Action done){if(!modalCG){done?.Invoke();yield break;}float t=0;while(t<d){t+=Time.deltaTime;modalCG.alpha=1-t/d;yield return null;}done?.Invoke();}
}

// ═══════════════════════════════════════════════════════════════════════
// SUCCESS SCREEN — matches mockup screen 9
// ═══════════════════════════════════════════════════════════════════════
public class SM_SuccessScreen : MonoBehaviour
{
    [Header("UI")]
    public CanvasGroup     rootCG;
    public Image           checkCircle;

    [Header("Fields")]
    public TextMeshProUGUI iterationIdText, environmentText, clockSpeedText;
    public TextMeshProUGUI powerDrawText, validationText, timestampText;

    [Header("Buttons")]
    public Button dashboardBtn, logsBtn;

    [Header("Marquee")]
    public TextMeshProUGUI marqueeText;

    void Start()
    {
        if(rootCG)rootCG.alpha=0;
        dashboardBtn?.onClick.AddListener(()=>SceneManager.LoadScene("MainMenuScene"));
        logsBtn?.onClick.AddListener(()=>Debug.Log("Opening production logs…"));
        PopulateFields();
        StartCoroutine(Reveal());
        StartCoroutine(Marquee());
    }

    void PopulateFields()
    {
        string id=$"#VER-{Random.Range(8000,9999)}-BETA";
        if(iterationIdText){iterationIdText.text=id;iterationIdText.color=SMDesign.C(SMDesign.Color.AccentBlue);}
        if(environmentText) environmentText.text ="Production Cluster Alpha";
        if(clockSpeedText)  clockSpeedText.text  ="4.2 GHz (Stable)";
        if(powerDrawText)   powerDrawText.text   ="1.2V per core";
        if(validationText)  {validationText.text ="✓  100% Passed";validationText.color=SMDesign.C(SMDesign.Color.StatusGreen);}
        if(timestampText)   timestampText.text   =System.DateTime.UtcNow.ToString("MMM dd, yyyy — HH:mm:ss UTC");
    }

    IEnumerator Reveal()
    {
        yield return new WaitForSeconds(0.1f);
        if(checkCircle)
        {
            checkCircle.transform.localScale=Vector3.zero;
            float t=0; while(t<0.5f){t+=Time.deltaTime;float e=1-Mathf.Pow(1-t/0.5f,3);checkCircle.transform.localScale=Vector3.one*Mathf.Lerp(0,1.08f,e);yield return null;}
            t=0; while(t<0.15f){t+=Time.deltaTime;checkCircle.transform.localScale=Vector3.one*Mathf.Lerp(1.08f,1,t/0.15f);yield return null;}
            checkCircle.transform.localScale=Vector3.one;
        }
        if(rootCG){float t=0;while(t<0.4f){t+=Time.deltaTime;rootCG.alpha=t/0.4f;yield return null;}rootCG.alpha=1;}
    }

    IEnumerator Marquee()
    {
        if(!marqueeText)yield break;
        const string txt="ARCHITECTURE VISUALISED  •  SYSTEM LIVE  •  ALL NODES ACTIVE  •  ";
        int offset=0;
        while(true){marqueeText.text=(txt+txt).Substring(offset%txt.Length,Mathf.Min(60,txt.Length));offset++;yield return new WaitForSeconds(0.08f);}
    }
}
