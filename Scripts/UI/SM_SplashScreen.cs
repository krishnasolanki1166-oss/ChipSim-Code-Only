using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// SPLASH SCREEN — SiliconMind AI
/// Dark navy + chip icon + scan ring + animated progress bar
/// Matches mockup screen 1.
/// </summary>
public class SM_SplashScreen : MonoBehaviour
{
    [Header("Scene")] public string nextScene = "AuthScene";
    public float totalDuration = 5f;

    [Header("Logo")]
    public RectTransform scanRing;
    public Image         chipIcon;
    public Image         crosshairH;
    public Image         crosshairV;

    [Header("Title")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;

    [Header("Progress")]
    public Image           statusDot;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI subStatusText;
    public Image           progressFill;
    public TextMeshProUGUI percentText;

    [Header("Badge")]
    public GameObject      versionBadge;

    [Header("Fade")]
    public Image fadeOverlay;

    static readonly string[] StatusMessages = {
        "Initializing Neural Architecture...",
        "Loading Simulation Engine kernels",
        "Calibrating GNN inference nodes",
        "Mounting silicon board modules",
        "Establishing quantum routing table",
        "Verifying thermal sensor arrays",
        "System ready — launching portal",
    };
    static readonly string[] SubMessages = {
        "Loading Simulation Engine kernels",
        "Allocating GPU compute buffers",
        "Linking cross-layer path solver",
        "Populating component registry",
        "Handshaking AI co-processor",
        "Running POST diagnostics",
        "All systems nominal",
    };

    void Start()
    {
        if (fadeOverlay) fadeOverlay.color = SMDesign.C(SMDesign.Color.BgPrimary);
        if (progressFill) progressFill.fillAmount = 0f;
        if (versionBadge) versionBadge.SetActive(false);
        SetAlpha(titleText,0); SetAlpha(subtitleText,0);
        SetAlpha(statusText,0); SetAlpha(subStatusText,0); SetAlpha(percentText,0);
        if (chipIcon) SetIA(chipIcon,0);
        if (scanRing) { var cg=scanRing.GetComponent<CanvasGroup>(); if(cg) cg.alpha=0; }
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return FadeImg(fadeOverlay,1,0,0.6f);
        yield return RevealChip();
        yield return new WaitForSeconds(0.2f);
        StartCoroutine(RotateScanRing());
        yield return FadeT(titleText,0.5f);
        yield return FadeT(subtitleText,0.4f);
        yield return new WaitForSeconds(0.3f);
        yield return FadeT(statusText,0.3f);
        yield return FadeT(subStatusText,0.25f);
        yield return FadeT(percentText,0.25f);
        if (versionBadge)
        {
            versionBadge.SetActive(true);
            var cg=versionBadge.GetComponent<CanvasGroup>()??versionBadge.AddComponent<CanvasGroup>();
            cg.alpha=0; yield return FadeCG(cg,0.4f);
        }
        StartCoroutine(BlinkDot());
        float elapsed=0, dur=totalDuration-2f; int mi=0; float nextMsg=0;
        while (elapsed<dur)
        {
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/dur);
            float e=t<0.5f?2*t*t:-1+(4-2*t)*t;
            if(progressFill) progressFill.fillAmount=e;
            if(percentText)  percentText.text=$"{Mathf.RoundToInt(e*100f)}%";
            if (elapsed>=nextMsg && mi<StatusMessages.Length)
            {
                if(statusText)    statusText.text=StatusMessages[mi];
                if(subStatusText&&mi<SubMessages.Length) subStatusText.text=SubMessages[mi];
                mi++; nextMsg=elapsed+(dur/StatusMessages.Length);
            }
            yield return null;
        }
        if(progressFill) progressFill.fillAmount=1; if(percentText) percentText.text="100%";
        yield return new WaitForSeconds(0.5f);
        yield return FadeImg(fadeOverlay,0,1,0.6f);
        SceneManager.LoadScene(nextScene);
    }

    IEnumerator RevealChip()
    {
        if (!chipIcon) yield break;
        chipIcon.transform.localScale=Vector3.one*0.5f;
        float t=0;
        while(t<0.5f) { t+=Time.deltaTime; float e=1-Mathf.Pow(1-t/0.5f,3); SetIA(chipIcon,e); chipIcon.transform.localScale=Vector3.one*Mathf.Lerp(0.5f,1f,e); yield return null; }
        SetIA(chipIcon,1); chipIcon.transform.localScale=Vector3.one;
    }

    IEnumerator RotateScanRing()
    {
        if (!scanRing) yield break;
        var cg=scanRing.GetComponent<CanvasGroup>()??scanRing.gameObject.AddComponent<CanvasGroup>();
        float t=0; while(t<0.5f){t+=Time.deltaTime;cg.alpha=t/0.5f;yield return null;} cg.alpha=1;
        while(true){scanRing.Rotate(0,0,8*Time.deltaTime);yield return null;}
    }

    IEnumerator BlinkDot()
    {
        if (!statusDot) yield break;
        while(true){yield return FadeI2(statusDot,1,0.2f,0.5f);yield return FadeI2(statusDot,0.2f,1,0.5f);}
    }

    IEnumerator FadeImg(Image img, float f, float t, float d)
    {
        if(!img)yield break; float el=0; var c=img.color;
        while(el<d){el+=Time.deltaTime;img.color=new UnityEngine.Color(c.r,c.g,c.b,Mathf.Lerp(f,t,el/d));yield return null;}
        img.color=new UnityEngine.Color(c.r,c.g,c.b,t);
    }
    IEnumerator FadeI2(Image img,float f,float t,float d){if(!img)yield break;float el=0;var c=img.color;while(el<d){el+=Time.deltaTime;img.color=new UnityEngine.Color(c.r,c.g,c.b,Mathf.Lerp(f,t,el/d));yield return null;}}
    IEnumerator FadeT(TextMeshProUGUI tmp,float d){if(!tmp)yield break;float t=0;while(t<d){t+=Time.deltaTime;tmp.alpha=t/d;yield return null;}tmp.alpha=1;}
    IEnumerator FadeCG(CanvasGroup cg,float d){float t=0;while(t<d){t+=Time.deltaTime;cg.alpha=t/d;yield return null;}cg.alpha=1;}
    void SetAlpha(TextMeshProUGUI tmp,float a){if(tmp)tmp.alpha=a;}
    void SetIA(Image img,float a){if(!img)return;var c=img.color;c.a=a;img.color=c;}
}
