using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    // The legacy canvas retains its video player and serialized references. All visible
    // foreground presentation is owned by this component, shared by both platforms.
    public sealed partial class PremiumDemoMenu : MonoBehaviour
    {
        private static bool studioShown;
        private AudioSource score;
        private float scoreLevel;

        private void StartScore()
        {
            var clip = Resources.Load<AudioClip>("PremiumMenu/AfterHours");
            if (!clip) { Debug.LogError("Açılış müziği yüklenemedi."); return; }
            score = gameObject.AddComponent<AudioSource>();
            score.playOnAwake = false;
            score.loop = true;
            score.spatialBlend = 0f;
            score.clip = clip;
            SetScore(.05f);
            score.Play();
        }

        internal void SetScore(float level)
        {
            scoreLevel = level;
            if (score) score.volume = level * PlayerPrefs.GetFloat("TLB_MusicVolume", .7f);
        }

        internal void RefreshScore() => SetScore(scoreLevel);
        private MainMenuManager owner;
        private RectTransform root, safe, home, settings, credits, calibration, studio, warningAudio, warningLight;
        private bool warningAccepted;
        private CanvasGroup homeGroup, settingsGroup, creditsGroup, blackGroup;
        private Image veil, underline;
        private RectTransform navRoot;
        private TMP_FontAsset serif, sans;
        private Texture2D gradientTexture, bellTexture;
        private readonly List<MenuTextAction> nav = new List<MenuTextAction>();
        private readonly List<Texture2D> generated = new List<Texture2D>();
        private int selection;
        private bool busy, mobile, recalibrating;
        private int lastWidth, lastHeight;
        private Rect lastSafe;
        private float savedGamma, entranceTime;
        private int activeCategory;
        private Color Ink = new Color32(242, 231, 215, 255);
        private Color Muted = new Color32(166, 153, 145, 255);
        private Color Accent = new Color32(174, 83, 91, 255);
        private Color Rule = new Color32(116, 67, 72, 155);

        internal void Initialize(MainMenuManager manager)
        {
            owner = manager;
            mobile = Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-tlb-menu-mobile") >= 0;
            // Build above the existing video and its fallback, which are never deactivated here.
            foreach (Transform child in manager.transform)
                if (child.name != "BackgroundLayer") child.gameObject.SetActive(false);
            var background = manager.transform.Find("BackgroundLayer");
            if (background)
                foreach (Transform child in background)
                    if (child.name != "VideoBackgroundRawImage" && child.name != "FallbackDarkBackground")
                        child.gameObject.SetActive(false);
            var oldAtmosphere = manager.GetComponent<HorrorAtmosphere>();
            if (oldAtmosphere) oldAtmosphere.enabled = false;

            serif = LoadFont("StudioSerif");
            sans = LoadFont("MenuSans");
            root = Rect(manager.transform, "Premium_Demo_Menu", 0, 0, 1, 1);
            var canvas = manager.GetComponent<CanvasScaler>();
            if (canvas) { canvas.referenceResolution = new Vector2(1920, 1080); canvas.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; canvas.matchWidthOrHeight = mobile ? 1 : .5f; }
            gradientTexture = GradientTexture();
            var gradient = Raw(root, "CinematicGradient", 0, 0, 1, 1, gradientTexture);
            gradient.raycastTarget = false;
            veil = Image(root, "BurgundyVeil", 0, 0, 1, 1, new Color(.22f, .025f, .055f, .04f));
            veil.raycastTarget = false;
            safe = Rect(root, "SafeArea", 0, 0, 1, 1);
            BuildHome();
            BuildSettings();
            BuildCredits();
            BuildCalibration();
            BuildStudio();
            BuildWarnings();
            blackGroup = Group(Rect(root, "SceneFade", 0, 0, 1, 1));
            Image(blackGroup.transform, "Black", 0, 0, 1, 1, Color.black);
            blackGroup.alpha = 1; blackGroup.blocksRaycasts = true;
            Resize();
            StartScore();
            StartCoroutine(Startup());
        }

        private TMP_FontAsset LoadFont(string name)
        {
            var font = Resources.Load<Font>("PremiumMenu/" + name);
            return font ? TMP_FontAsset.CreateFontAsset(font) : TMP_Settings.defaultFontAsset;
        }

        private IEnumerator Startup()
        {
            busy = true;
            ShowOnly(studio);
            blackGroup.alpha = 0; blackGroup.blocksRaycasts = false;
            var title = studio.Find("StudioName").GetComponent<TMP_Text>();
            var byline = studio.Find("StudioByline").GetComponent<TMP_Text>();
            if (!studioShown)
            {
                studioShown = true;
                for (float t = 0; t < 5f; t += Time.unscaledDeltaTime)
                {
                    float end = 1f - Ease(Mathf.InverseLerp(3.8f, 5f, t));
                    SetScore(.12f + .76f * Ease(t / 2.6f) * end);
                    title.alpha = Ease(Mathf.InverseLerp(.25f, 1.55f, t)) * end;
                    byline.alpha = Ease(Mathf.InverseLerp(1.1f, 2.15f, t)) * end;
                    title.characterSpacing = Mathf.Lerp(12f, 5f, Ease(t / 2f));
                    yield return null;
                }
                SetScore(.12f);
                yield return ShowWarning(warningAudio, 7f);
                yield return ShowWarning(warningLight, 7f);
            }
            if (PlayerPrefs.GetInt(DisplayGamma.CalibratedKey, 0) == 0) OpenGamma(false);
            else RevealHome();
            busy = false;
        }

        private void BuildStudio()
        {
            studio = Rect(safe, "StudioIntroduction", 0, 0, 1, 1);
            // Fullscreen black even outside the physical safe area.
            var black = Image(studio, "Black", -1, -1, 2, 2, Color.black); black.raycastTarget = false;
            Label(studio, "StudioName", "Erneys Studio", .08f, .47f, .92f, .63f, 86, Ink, true).alpha = 0;
            Label(studio, "StudioByline", "sunar", .15f, .40f, .85f, .49f, 35, Ink, false).alpha = 0;
        }

        private void BuildWarnings()
        {
            warningAudio = BuildWarning("ContentWarningAudio", "UYARI",
                "Bu oyun yoğun gerilim, psikolojik korku, rahatsız edici görüntüler, ani ve yüksek şiddetli ses efektleri içermektedir.",
                "Daha rahat bir oyun deneyimi için ses seviyenizi uygun şekilde ayarlamanızı öneririz.");
            warningLight = BuildWarning("ContentWarningLight", "IŞIK VE GÖRSEL EFEKT UYARISI",
                "Oyun içerisinde zaman zaman ani parlak ışıklar, şimşek efektleri, hızlı aydınlatma değişimleri ve yoğun görsel efektler bulunabilir.",
                "Bu tür görsel efektlere karşı hassasiyetiniz varsa lütfen dikkatli olun.");
        }

        private RectTransform BuildWarning(string name, string heading, string body, string advisory)
        {
            var panel = Rect(safe, name, 0, 0, 1, 1);
            Image(panel, "Black", -1, -1, 2, 2, Color.black);
            var content = Rect(panel, "Content", .07f, .07f, .93f, .93f);
            Group(content);
            Label(content, "Heading", heading, .02f,.69f,.98f,.88f, 58,Ink).characterSpacing = 3;
            Image(content, "Rule", .38f,.655f,.62f,.659f,Accent).raycastTarget = false;
            var text = Label(content, "Body", body,.07f,.39f,.93f,.63f,42,Ink);
            text.textWrappingMode = TextWrappingModes.Normal;
            var note = Label(content, "Advisory", advisory,.10f,.23f,.90f,.39f,36,Muted);
            note.textWrappingMode = TextWrappingModes.Normal;
            var button = ActionText(content,"DEVAM ET",.29f,.025f,.71f,.15f,34,()=>warningAccepted=true);
            button.Button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            return panel;
        }

        private IEnumerator ShowWarning(RectTransform panel, float minimumReadingTime)
        {
            warningAccepted = false;
            ShowOnly(panel);
            var content = panel.Find("Content").GetComponent<CanvasGroup>();
            var next = content.transform.Find("DEVAM ET").GetComponent<MenuTextAction>();
            next.Button.interactable = false;
            yield return FadeGroup(content);
            yield return new WaitForSecondsRealtime(minimumReadingTime);
            next.Button.interactable = true;
            if (!mobile && EventSystem.current) EventSystem.current.SetSelectedGameObject(next.gameObject);
            while (!warningAccepted) yield return null;
            for (float t=0;t<.45f;t+=Time.unscaledDeltaTime) { content.alpha=1-Ease(t/.45f); yield return null; }
            content.alpha=0;
        }

        private void BuildHome()
        {
            home = Rect(safe, "CinematicHome", 0, 0, 1, 1);
            homeGroup = Group(home);
            var eyebrow = Label(home, "StudioSignature", "ERNEYS STUDIO", .065f, .89f, .5f, .956f, 24, Ink, false, TextAlignmentOptions.Left);
            eyebrow.characterSpacing = 9;
            var title = Label(home, "Title", "THE LAST\nBELL", .06f, .30f, .72f, .84f, 166, Ink, true, TextAlignmentOptions.Left);
            title.lineSpacing = -13; title.characterSpacing = 6; title.fontStyle = FontStyles.Normal;
            Image(home, "TitleAccent", .066f, .279f, .20f, .284f, Accent).raycastTarget = false;
            navRoot = Rect(home, "Navigation", .06f, .075f, .94f, .195f);
            underline = Image(navRoot, "TravelingUnderline", 0, .02f, .16f, .055f, Accent);
            underline.raycastTarget = false;
            string[] titles = { "YENİ OYUN", "DEVAM ET", "AYARLAR", "YAPIMCILAR", "ÇIKIŞ" };
            Action[] actions = { () => ExitTo(owner.OnNewGameClicked), () => ExitTo(owner.OnContinueClicked), OpenSettings, OpenCredits, () => ExitTo(owner.OnExitClicked) };
            for (int i = 0; i < titles.Length; i++)
            {
                int index = i;
                var button = ActionText(navRoot, titles[i], 0, 0, 1, 1, 38, () => { Select(index); actions[index](); });
                button.Focus = () => Select(index);
                nav.Add(button);
            }
            nav[1].Button.interactable = PlayerPrefs.GetInt("TLB_HasSavedGame", 0) == 1;
            if (TheLastBell.Gameplay.DeveloperTestSession.MenuEnabled)
                ActionText(home, "TEST BÖLÜMÜ", .72f, .225f, .94f, .294f, 25, () => ExitTo(owner.OpenTestLab));
            Label(home, "NavigationHint", mobile ? "SEÇMEK İÇİN DOKUN" : "A / D   SEÇİM     ENTER   ONAY", .06f, .016f, .94f, .06f, 21, Muted, false, TextAlignmentOptions.Left);
        }

        private void BuildCredits()
        {
            credits = Rect(safe, "Credits", 0, 0, 1, 1); creditsGroup = Group(credits);
            Image(credits, "DarkGlass", -1, -1, 2, 2, new Color(.025f,.015f,.023f,.88f));
            Label(credits, "Heading", "YAPIMCILAR", .08f,.76f,.92f,.91f, 70, Ink,true);
            Label(credits, "Studio", "Erneys Studio", .12f,.53f,.88f,.73f, 92,Ink,true);
            Label(credits, "Producer", "Yapımcı: Yasin", .15f,.40f,.85f,.55f, 53,Ink);
            Label(credits, "Credit", "THE LAST BELL\nOyun tasarımı ve geliştirme", .15f,.25f,.85f,.40f, 34,Muted);
            ActionText(credits, "‹  ANA MENÜ", .30f,.09f,.70f,.20f, 36, RevealHome);
        }

        public void OpenSettings()
        {
            if (busy) return;
            ShowOnly(settings); SelectCategory(activeCategory); StartCoroutine(FadeGroup(settingsGroup));
            if (!mobile && EventSystem.current) EventSystem.current.SetSelectedGameObject(categoryButtons[activeCategory].gameObject);
        }
        public void OpenCredits()
        {
            if (busy) return;
            ShowOnly(credits); StartCoroutine(FadeGroup(creditsGroup));
        }
        public void OpenGamma(bool fromSettings = true)
        {
            recalibrating = fromSettings; savedGamma = DisplayGamma.Value;
            ShowOnly(calibration); gammaSlider.SetValueWithoutNotify(savedGamma); UpdateGamma(savedGamma);
        }
        public void ConfirmGamma()
        {
            DisplayGamma.Confirm();
            if (recalibrating) OpenSettings(); else RevealHome();
        }
        private void RevealHome()
        {
            StartCoroutine(RaiseScore());
            ShowOnly(home); entranceTime = Time.unscaledTime;
            Select(selection); StartCoroutine(FadeGroup(homeGroup));
        }
        private IEnumerator RaiseScore()
        {
            float initial = scoreLevel;
            for (float t = 0; t < 2.4f && !blackGroup.blocksRaycasts; t += Time.unscaledDeltaTime)
            {
                SetScore(Mathf.Lerp(initial, .68f, Ease(t / 2.4f)));
                yield return null;
            }
        }
        private void ShowOnly(RectTransform current)
        {
            foreach (var panel in new[] {home, settings, credits, calibration, studio, warningAudio, warningLight})
                if (panel) panel.gameObject.SetActive(panel == current);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        private void Select(int i)
        {
            if (i < 0 || i >= nav.Count || !nav[i].Button.interactable) return;
            selection = i;
        }
        private void ExitTo(Action callback)
        {
            if (!busy) StartCoroutine(ExitRoutine(callback));
        }
        private IEnumerator ExitRoutine(Action callback)
        {
            float prior = scoreLevel;
            busy = true; blackGroup.blocksRaycasts = true;
            for (float t = 0; t < .65f; t += Time.unscaledDeltaTime)
            { blackGroup.alpha = Ease(t / .65f); SetScore(prior * (1 - blackGroup.alpha)); yield return null; }
            blackGroup.alpha = 1; SetScore(0);
            callback();
            // Scene load is normally synchronous. Recover if a scene was unavailable.
            yield return null;
            blackGroup.alpha = 0; blackGroup.blocksRaycasts = false; busy = false; SetScore(prior);
        }
        private IEnumerator FadeGroup(CanvasGroup group)
        {
            group.alpha = 0;
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime) { group.alpha = Ease(t/.3f); yield return null; }
            group.alpha = 1;
        }
        private void Update()
        {
            if (!root) return;
            if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe) Resize();
            veil.color = new Color(.22f,.025f,.055f,.035f + .02f * Mathf.Sin(Time.unscaledTime*.35f));
            if (busy) return;
            if (home.gameObject.activeSelf)
            {
                if (!mobile)
                {
                    int delta = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 :
                        Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? -1 : 0;
                    if (delta != 0) { int i = selection; do { i = (i + delta + nav.Count) % nav.Count; } while (!nav[i].Button.interactable); Select(i); if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null); }
                    if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && (!EventSystem.current || !EventSystem.current.currentSelectedGameObject)) nav[selection].Button.onClick.Invoke();
                }
                float ease = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f);
                for (int i = 0; i < nav.Count; i++)
                {
                    float age = Ease((Time.unscaledTime - entranceTime - i*.075f)/.35f);
                    nav[i].SetSelected(i == selection, age);
                }
                var selected = (RectTransform)nav[selection].transform;
                var u = underline.rectTransform;
                u.anchorMin = Vector2.Lerp(u.anchorMin, new Vector2(selected.anchorMin.x+.025f,selected.anchorMin.y+.045f),ease);
                u.anchorMax = Vector2.Lerp(u.anchorMax,new Vector2(selected.anchorMax.x-.025f,selected.anchorMin.y+.075f),ease);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (calibration.gameObject.activeSelf && recalibrating) { DisplayGamma.Preview(savedGamma); OpenSettings(); }
                else if (!calibration.gameObject.activeSelf) RevealHome();
            }
        }
        private void Resize()
        {
            lastWidth = Screen.width; lastHeight = Screen.height; lastSafe = Screen.safeArea;
            if (lastWidth <= 0 || lastHeight <= 0) return;
            safe.anchorMin = new Vector2(lastSafe.xMin/lastWidth,lastSafe.yMin/lastHeight);
            safe.anchorMax = new Vector2(lastSafe.xMax/lastWidth,lastSafe.yMax/lastHeight);
            bool compact = mobile || lastWidth/(float)lastHeight < 1.5f;
            var title = home.Find("Title").GetComponent<TMP_Text>();
            title.fontSizeMax = compact ? 145 : 166;
            var navRect = navRoot;
            navRect.anchorMin = new Vector2(.055f, compact ? .055f : .075f);
            navRect.anchorMax = new Vector2(.945f, compact ? .21f : .195f);
            for (int i=0;i<nav.Count;i++)
            {
                var r=(RectTransform)nav[i].transform;
                r.anchorMin=new Vector2(i/5f,0); r.anchorMax=new Vector2((i+1)/5f,1);
                nav[i].Text.fontSizeMax=compact ? 36 : 38;
            }
            // Very narrow desktop windows use two rows while mobile landscape remains horizontal.
            if (lastWidth/(float)lastHeight < 1.25f)
            {
                for (int i=0;i<nav.Count;i++)
                {
                    var r=(RectTransform)nav[i].transform; int column=i<3?i:i-3; int count=i<3?3:2;
                    r.anchorMin=new Vector2(column/(float)count,i<3?.5f:0);
                    r.anchorMax=new Vector2((column+1f)/count,i<3?1:.5f);
                }
            }
            LayoutSettings(compact);
        }

        private static float Ease(float t) { t=Mathf.Clamp01(t); return t*t*(3f-2f*t); }
        private static RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=new Vector2(x0,y0); r.anchorMax=new Vector2(x1,y1); r.offsetMin=r.offsetMax=Vector2.zero; return r;
        }
        private static CanvasGroup Group(Transform t) => t.gameObject.AddComponent<CanvasGroup>();
        private static Image Image(Transform p,string n,float x0,float y0,float x1,float y1,Color c)
        { var r=Rect(p,n,x0,y0,x1,y1); var img=r.gameObject.AddComponent<Image>(); img.color=c; return img; }
        private static RawImage Raw(Transform p,string n,float x0,float y0,float x1,float y1,Texture t)
        { var r=Rect(p,n,x0,y0,x1,y1); var img=r.gameObject.AddComponent<RawImage>(); img.texture=t; return img; }
        private TMP_Text Label(Transform p,string n,string value,float x0,float y0,float x1,float y1,float size,Color c,bool display=false,TextAlignmentOptions alignment=TextAlignmentOptions.Center)
        {
            var r=Rect(p,n,x0,y0,x1,y1); var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font=display?serif:sans; t.text=value; t.fontSize=size; t.enableAutoSizing=true; t.fontSizeMin=size*.42f; t.fontSizeMax=size;
            t.color=c; t.alignment=alignment; t.raycastTarget=false; t.textWrappingMode=TextWrappingModes.NoWrap; return t;
        }
        private MenuTextAction ActionText(Transform p,string value,float x0,float y0,float x1,float y1,float size,Action action)
        {
            var hit=Image(p,value,x0,y0,x1,y1,new Color(1,1,1,0));
            var button=hit.gameObject.AddComponent<Button>(); button.targetGraphic=hit; button.transition=Selectable.Transition.None;
            button.navigation=new Navigation { mode=Navigation.Mode.None };
            var text=Label(hit.transform,"Text",value,.025f,.02f,.975f,.98f,size,Ink);
            var anim=hit.gameObject.AddComponent<MenuTextAction>(); anim.Initialize(button,text,Ink,Muted,Accent);
            button.onClick.AddListener(()=>action()); return anim;
        }
        private Texture2D GradientTexture()
        {
            var t=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++) for(int x=0;x<64;x++)
            {
                float u=x/63f,v=y/63f;
                float left=.58f*Mathf.Pow(1-u,2.3f), bottom=.82f*Mathf.Pow(1-v,4), top=.36f*Mathf.Pow(v,6);
                t.SetPixel(x,y,new Color(.012f,.01f,.015f,Mathf.Clamp01(left+bottom+top)));
            }
            t.wrapMode=TextureWrapMode.Clamp; t.Apply(); generated.Add(t); return t;
        }
        private void OnDestroy()
        {
            foreach(var texture in generated) if(texture) Destroy(texture);
            if(serif && serif != TMP_Settings.defaultFontAsset) Destroy(serif);
            if(sans && sans != TMP_Settings.defaultFontAsset) Destroy(sans);
        }
    }

    public sealed class MenuTextAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler
    {
        public Button Button { get; private set; }
        public TMP_Text Text { get; private set; }
        public Action Focus;
        private Color ink, muted, accent;
        private bool selected, hovered, pressed;
        private float age=1;
        public void Initialize(Button b,TMP_Text t,Color i,Color m,Color a) { Button=b;Text=t;ink=i;muted=m;accent=a; }
        public void SetSelected(bool value,float entrance) { selected=value;age=entrance; }
        public void OnPointerEnter(PointerEventData e) { if(Button.interactable) { hovered=true; Focus?.Invoke(); } }
        public void OnPointerExit(PointerEventData e) { hovered=false;pressed=false; }
        public void OnPointerDown(PointerEventData e) { if(Button.interactable) { pressed=true;Focus?.Invoke(); } }
        public void OnPointerUp(PointerEventData e) { pressed=false; }
        public void OnSelect(BaseEventData e) { Focus?.Invoke(); }
        private void OnDisable() { hovered=pressed=false; }
        private void Update()
        {
            if(!Text) return;
            float k=1-Mathf.Exp(-Time.unscaledDeltaTime*13);
            bool focus=selected||hovered;
            var target=Button.interactable?(focus?Color.Lerp(ink,accent,.48f):ink):muted*.55f;
            target.a=Button.interactable?age:.45f*age;
            Text.color=Color.Lerp(Text.color,target,k);
            Text.characterSpacing=Mathf.Lerp(Text.characterSpacing,focus?4:1,k);
            float scale=pressed?.96f:focus?1.045f:1;
            Text.transform.localScale=Vector3.Lerp(Text.transform.localScale,Vector3.one*scale,k);
            Text.rectTransform.anchoredPosition=Vector2.Lerp(Text.rectTransform.anchoredPosition,new Vector2(0,-12*(1-age)),k);
        }
    }
}
