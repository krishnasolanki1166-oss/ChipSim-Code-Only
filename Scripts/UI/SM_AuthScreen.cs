using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// ENGINEER PORTAL — Auth Screen
/// Split layout: left chip panel + right login/signup form.
/// Matches mockup screen 2.
/// </summary>
public class SM_AuthScreen : MonoBehaviour
{
    [Header("Scene")] public string mainMenuScene = "MainMenuScene";

    [Header("Canvas")] public CanvasGroup rootCG;

    [Header("Panels")] public GameObject loginPanel; public GameObject signupPanel;

    [Header("Tabs")]
    public Button          tabLoginBtn;
    public Button          tabSignupBtn;
    public RectTransform   tabUnderline;

    [Header("Login")]
    public TMP_InputField  engineIdField;
    public TMP_InputField  accessKeyField;
    public Toggle          rememberToggle;
    public Button          initSessionBtn;
    public Button          ssoBtn;
    public Button          cliKeyBtn;
    public TextMeshProUGUI loginErrorText;
    public Image           engineIdBorder;
    public Image           accessKeyBorder;

    [Header("Signup")]
    public TMP_InputField  signupUsernameField;
    public TMP_InputField  signupEmailField;
    public TMP_InputField  signupPasswordField;
    public TMP_InputField  signupConfirmField;
    public Button          createAccountBtn;
    public TextMeshProUGUI signupErrorText;

    [Header("Loading")]
    public GameObject      loadingOverlay;
    public TextMeshProUGUI loadingText;

    void Start()
    {
        if (rootCG) rootCG.alpha = 0;
        if (loadingOverlay) loadingOverlay.SetActive(false);
        if (loginErrorText) loginErrorText.text  = "";
        if (signupErrorText) signupErrorText.text = "";

        if (UserSession.TryAutoLogin()) { SceneManager.LoadScene(mainMenuScene); return; }

        tabLoginBtn?.onClick.AddListener(()  => SwitchTab(true));
        tabSignupBtn?.onClick.AddListener(() => SwitchTab(false));
        initSessionBtn?.onClick.AddListener(OnLogin);
        createAccountBtn?.onClick.AddListener(OnSignup);
        ssoBtn?.onClick.AddListener(()   => StartCoroutine(DemoAuth("SSO")));
        cliKeyBtn?.onClick.AddListener(() => StartCoroutine(DemoAuth("CLI Key")));
        engineIdField?.onSubmit.AddListener(_ => OnLogin());
        accessKeyField?.onSubmit.AddListener(_ => OnLogin());

        RegFocus(engineIdField,  engineIdBorder);
        RegFocus(accessKeyField, accessKeyBorder);

        SwitchTab(true);
        StartCoroutine(FadeIn(0.5f));
    }

    // ── Tabs ──────────────────────────────────────────────────────────
    void SwitchTab(bool login)
    {
        loginPanel?.SetActive(login);
        signupPanel?.SetActive(!login);
        TabColor(tabLoginBtn,  login);
        TabColor(tabSignupBtn, !login);
        if (tabUnderline) StartCoroutine(SlideUnderline(
            login ? tabLoginBtn.GetComponent<RectTransform>().anchoredPosition.x
                  : tabSignupBtn.GetComponent<RectTransform>().anchoredPosition.x));
    }

    void TabColor(Button b, bool active)
    {
        var t=b?.GetComponentInChildren<TextMeshProUGUI>(); if(!t)return;
        t.color = active ? SMDesign.C(SMDesign.Color.AccentBlue) : SMDesign.C(SMDesign.Color.TextSecondary);
    }

    IEnumerator SlideUnderline(float tx)
    {
        float sx=tabUnderline.anchoredPosition.x, el=0;
        while(el<0.2f){el+=Time.deltaTime;float p=el/0.2f,e=p<0.5f?2*p*p:-1+(4-2*p)*p;
            tabUnderline.anchoredPosition=new Vector2(Mathf.Lerp(sx,tx,e),tabUnderline.anchoredPosition.y);yield return null;}
        tabUnderline.anchoredPosition=new Vector2(tx,tabUnderline.anchoredPosition.y);
    }

    // ── Login ─────────────────────────────────────────────────────────
    void OnLogin()
    {
        if(loginErrorText)loginErrorText.text="";
        string id=engineIdField?.text.Trim()??"", key=accessKeyField?.text??"";
        if(string.IsNullOrEmpty(id))  {ShowErr(loginErrorText,"Engineering ID required."); return;}
        if(string.IsNullOrEmpty(key)) {ShowErr(loginErrorText,"Access key required.");     return;}
        StartCoroutine(DoLogin(id,key));
    }

    IEnumerator DoLogin(string id, string key)
    {
        SetLoading(true,"Authenticating session...");
        yield return new WaitForSeconds(0.9f);
        string stored=PlayerPrefs.GetString("sm_"+id+"_key","");
        if (!string.IsNullOrEmpty(stored) && stored==Hash(key))
        {
            UserSession.Login(System.Guid.NewGuid().ToString(),
                PlayerPrefs.GetString("sm_"+id+"_name","Engineer"), id, "token");
            SetLoading(false,""); yield return FadeOut(0.3f);
            SceneManager.LoadScene(mainMenuScene);
        }
        else { SetLoading(false,""); ShowErr(loginErrorText,"Invalid ID or key."); yield return Shake(loginPanel?.GetComponent<RectTransform>()); }
    }

    // ── Signup ────────────────────────────────────────────────────────
    void OnSignup()
    {
        if(signupErrorText)signupErrorText.text="";
        string u=signupUsernameField?.text.Trim()??"", e=signupEmailField?.text.Trim()??"",
               p=signupPasswordField?.text??"", c=signupConfirmField?.text??"";
        if(string.IsNullOrEmpty(u)||string.IsNullOrEmpty(e)||string.IsNullOrEmpty(p)||string.IsNullOrEmpty(c))
            {ShowErr(signupErrorText,"All fields required."); return;}
        if(!e.Contains("@"))       {ShowErr(signupErrorText,"Invalid email."); return;}
        if(p.Length<6)             {ShowErr(signupErrorText,"Password 6+ chars."); return;}
        if(p!=c)                   {ShowErr(signupErrorText,"Passwords don't match."); return;}
        StartCoroutine(DoSignup(u,e,p));
    }

    IEnumerator DoSignup(string username, string email, string pass)
    {
        SetLoading(true,"Creating engineering profile...");
        yield return new WaitForSeconds(0.9f);
        if (!string.IsNullOrEmpty(PlayerPrefs.GetString("sm_"+email+"_key","")))
            {SetLoading(false,""); ShowErr(signupErrorText,"Account exists."); yield break;}
        PlayerPrefs.SetString("sm_"+email+"_key", Hash(pass));
        PlayerPrefs.SetString("sm_"+email+"_name", username);
        PlayerPrefs.Save();
        UserSession.Login(System.Guid.NewGuid().ToString(), username, email, "token");
        SetLoading(false,""); yield return FadeOut(0.3f);
        SceneManager.LoadScene(mainMenuScene);
    }

    IEnumerator DemoAuth(string method)
    {
        SetLoading(true,$"Connecting via {method}...");
        yield return new WaitForSeconds(1f);
        UserSession.Login(System.Guid.NewGuid().ToString(),"Demo Engineer","demo@siliconmind.ai","demo");
        SetLoading(false,""); yield return FadeOut(0.3f);
        SceneManager.LoadScene(mainMenuScene);
    }

    // ── Helpers ───────────────────────────────────────────────────────
    void ShowErr(TextMeshProUGUI t, string msg) { if(t)t.text=msg; }
    void SetLoading(bool on, string msg)
    {
        if(loadingOverlay)loadingOverlay.SetActive(on);
        if(loadingText&&!string.IsNullOrEmpty(msg))loadingText.text=msg;
        if(initSessionBtn)initSessionBtn.interactable=!on;
        if(createAccountBtn)createAccountBtn.interactable=!on;
    }
    void RegFocus(TMP_InputField f, Image b)
    {
        if(!f||!b)return;
        b.color=SMDesign.C(SMDesign.Color.BorderSubtle);
        f.onSelect.AddListener(_=>b.color=SMDesign.C(SMDesign.Color.BorderFocus));
        f.onDeselect.AddListener(_=>b.color=SMDesign.C(SMDesign.Color.BorderSubtle));
    }
    IEnumerator FadeIn(float d){if(!rootCG)yield break;float t=0;while(t<d){t+=Time.deltaTime;rootCG.alpha=t/d;yield return null;}rootCG.alpha=1;}
    IEnumerator FadeOut(float d){if(!rootCG)yield break;float t=0;while(t<d){t+=Time.deltaTime;rootCG.alpha=1-t/d;yield return null;}rootCG.alpha=0;}
    IEnumerator Shake(RectTransform rt)
    {
        if(!rt)yield break; var o=rt.localPosition;
        float[]offs={-10,10,-7,7,-4,4,0};
        foreach(var f in offs){rt.localPosition=o+new Vector3(f,0,0);yield return new WaitForSeconds(0.04f);}
        rt.localPosition=o;
    }
    string Hash(string s){int h=31;foreach(char c in s)h=h*17+c;return h.ToString("X8");}
}
