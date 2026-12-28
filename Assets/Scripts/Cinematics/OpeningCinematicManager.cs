using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TheLastBell.UI;

namespace TheLastBell.Cinematics
{
    /// <summary>Plays the authored 3D room and drive in Unity, with one loaded shot
    /// at a time. Missing assets require an explicit retry or skip. No movie decoder.</summary>
    public class OpeningCinematicManager : MonoBehaviour
    {
        public const string ReducedFlashKey = "TLB_ReducedOpeningFlash";
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private RawImage videoDisplay;
        [SerializeField] private CanvasGroup videoCanvasGroup;
        // Retain scene bindings to the old title/jingle assets, but they are not played by this sequence.
        [SerializeField] private Image titleDisplayImage;
        [SerializeField] private CanvasGroup titleCanvasGroup;
        [SerializeField] private RectTransform titleRectTransform;
        [SerializeField] private CanvasGroup blackFadeOverlay;
        [SerializeField] private CanvasGroup skipCanvasGroup;
        [SerializeField] private Image skipRadialFillImage;
        [SerializeField] private TextMeshProUGUI skipPromptText;
        [SerializeField] private float requiredHoldDuration = 4f;
        [SerializeField] private float skipFadeSpeed = 4f;
        [SerializeField] private AudioSource horrorAudioSource;
        [SerializeField] private AudioClip horrorJingleClip;
        [SerializeField] private string nextSceneName = "AbandonedSchool";
        [SerializeField] private float videoFadeOutDuration = .8f;
        private GameObject tapSkipOverlay;
        private RectTransform tapSkipRect;
        private bool tapSkipPressed, failed, finishing, paused, unfocused;
        private float holdTimer;
        private TextMeshProUGUI subtitle;
        private TMP_FontAsset subtitleFont;
        private GameObject failurePanel;
        private Text failureMessage;
        private bool retryRequested;
        private RealtimeOpeningShot shot;
        private AudioSource academyAmbienceSource;
        private string playbackError;

        private void Awake()
        {
            if (blackFadeOverlay) blackFadeOverlay.alpha = 1;
            if (titleCanvasGroup) titleCanvasGroup.gameObject.SetActive(false);
            if (videoCanvasGroup) videoCanvasGroup.gameObject.SetActive(false);
            if (skipCanvasGroup) skipCanvasGroup.alpha = 0;
            if (skipRadialFillImage) skipRadialFillImage.fillAmount = 0;
            if (horrorAudioSource) horrorAudioSource.Stop();
            var ambience=Resources.Load<AudioClip>("Room_Rain_Telephone_36s") ?? Resources.Load<AudioClip>("Academy_Rain_Ambience_30s");
            if (ambience != null)
            {
                academyAmbienceSource=gameObject.AddComponent<AudioSource>();
                academyAmbienceSource.clip=ambience; academyAmbienceSource.loop=true;
                academyAmbienceSource.volume=.42f; academyAmbienceSource.spatialBlend=0f;
                academyAmbienceSource.Play();
            }
            if (!videoPlayer) videoPlayer=GetComponent<VideoPlayer>();
            if (videoPlayer) { videoPlayer.Stop(); videoPlayer.playOnAwake=false; videoPlayer.clip=null; videoPlayer.targetTexture=null; videoPlayer.enabled=false; }
            var background=GameObject.Find("Background_SolidBlack");
            if(background)background.SetActive(false);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            BuildTapSkipButton();
            BuildSubtitle();
            StartCoroutine(PlayOpening());
        }

        private void BuildSubtitle()
        {
            if (!tapSkipOverlay) return;
            var rect=new GameObject("AuthoredOpeningSubtitle",typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(tapSkipOverlay.transform,false);
            rect.anchorMin=new Vector2(.06f,.045f);rect.anchorMax=new Vector2(.94f,.16f);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            subtitle=rect.gameObject.AddComponent<TextMeshProUGUI>();
            var font=Resources.Load<Font>("PremiumMenu/MenuSans");
            if(font) subtitleFont=TMP_FontAsset.CreateFontAsset(font);
            subtitle.font=subtitleFont?subtitleFont:TMP_Settings.defaultFontAsset;
            subtitle.alignment=TextAlignmentOptions.Center;
            subtitle.fontSize=36; subtitle.enableAutoSizing=true;subtitle.fontSizeMin=22;subtitle.fontSizeMax=40;
            subtitle.color=new Color(.98f,.96f,.91f);
            subtitle.outlineColor=Color.black;subtitle.outlineWidth=.23f;
            subtitle.raycastTarget=false;
            subtitle.text="";
        }

        private IEnumerator PlayOpening()
        {
            foreach(string name in new[]{"Room","Drive"})
            {
                while(!finishing)
                {
                    yield return PlaySegment(name);
                    if(finishing)yield break;
                    if(!failed)break;
                    ShowFailure(playbackError);
                    retryRequested=false;
                    while(!retryRequested&&!finishing)yield return null;
                    if(failurePanel)failurePanel.SetActive(false);
                }
                if(finishing)yield break;
            }
            yield return Finish();
        }

        private void ReleaseShot()
        {
            if(shot){ shot.End(); shot.gameObject.SetActive(false); Destroy(shot.gameObject); shot=null; }
        }

        private void ShowFailure(string message)
        {
            Debug.LogError("[Opening] "+message);
            if(blackFadeOverlay)blackFadeOverlay.alpha=1;
            if(videoCanvasGroup)videoCanvasGroup.alpha=0;
            if(subtitle)subtitle.text="";
            if(!failurePanel)
            {
                var rect=new GameObject("OpeningSceneError",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
                rect.SetParent(tapSkipOverlay.transform,false);
                rect.anchorMin=new Vector2(.12f,.21f);rect.anchorMax=new Vector2(.88f,.79f);rect.offsetMin=rect.offsetMax=Vector2.zero;
                rect.GetComponent<Image>().color=new Color(.035f,.035f,.04f,.98f);
                failurePanel=rect.gameObject;
                failureMessage=ErrorLabel(rect,new Vector2(.08f,.36f),new Vector2(.92f,.88f),32);
                ErrorButton(rect,"Tekrar dene",new Vector2(.08f,.08f),new Vector2(.46f,.27f),()=>retryRequested=true);
                ErrorButton(rect,"Sinematiği atla",new Vector2(.54f,.08f),new Vector2(.92f,.27f),SkipOpening);
            }
            failureMessage.text="SİNEMATİK AÇILAMADI\n\n"+message+"\n\nTekrar deneyebilir veya isteyerek oyuna geçebilirsin.";
            failurePanel.SetActive(true);
        }

        private static Text ErrorLabel(RectTransform parent,Vector2 min,Vector2 max,int size)
        {
            var label=new GameObject("Message",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(parent,false);label.rectTransform.anchorMin=min;label.rectTransform.anchorMax=max;
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=16;label.resizeTextMaxSize=size;
            label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.95f,.92f,.87f);label.raycastTarget=false;
            return label;
        }

        private static void ErrorButton(RectTransform parent,string text,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action)
        {
            var rect=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=rect.GetComponent<Image>();image.color=new Color(.25f,.10f,.12f,1);
            var button=rect.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            ErrorLabel(rect,Vector2.zero,Vector2.one,26).text=text;
        }

        private IEnumerator PlaySegment(string name)
        {
            failed=false;
            if(blackFadeOverlay)blackFadeOverlay.alpha=1;
            if(subtitle)subtitle.text="";
            ResourceRequest request=Resources.LoadAsync<GameObject>("GeneratedOpening/"+name);
            while(!request.isDone&&!finishing)yield return null;
            if(finishing)yield break;
            var prefab=request.asset as GameObject;
            if(!prefab){failed=true;playbackError="3B sahne bulunamadı: "+name;yield break;}
            GameObject instance=null;
            try{
                instance=Instantiate(prefab);
                shot=instance.GetComponent<RealtimeOpeningShot>();
                if(!shot)throw new System.InvalidOperationException("Sahne animasyonu eksik.");
                var camera=Camera.main;
                if(!camera)camera=FindAnyObjectByType<Camera>();
                shot.Begin(camera,PlayerPrefs.GetInt(ReducedFlashKey,1)!=0,Application.isMobilePlatform);
            }
            catch(System.Exception ex){ if(instance&&!shot)Destroy(instance);ReleaseShot();failed=true;playbackError=ex.Message; }
            if(failed)yield break;
            string previous="";
            float time=0;
            while(!finishing&&time<shot.duration)
            {
                shot.Sample(time);
                float startFade=1-Mathf.SmoothStep(0,1,time/.65f);
                float endFade=Mathf.SmoothStep(0,1,(time-(shot.duration-(name=="Room"?2f:.75f)))/(name=="Room"?2f:.75f));
                if(blackFadeOverlay)blackFadeOverlay.alpha=Mathf.Max(startFade,endFade);
                string current=name=="Room"&&PlayerPrefs.GetInt("DialogueSubtitles",1)!=0?Caption(time):"";
                if(subtitle&&current!=previous)subtitle.text=current;
                previous=current;
                yield return null;
                if(!paused&&!unfocused)time+=Mathf.Min(Time.unscaledDeltaTime,.15f);
            }
            if(finishing)yield break;
            if(blackFadeOverlay)blackFadeOverlay.alpha=1;
            if(subtitle)subtitle.text="";
            ReleaseShot();
            prefab=null;request=null;
            yield return null;
            yield return Resources.UnloadUnusedAssets();
        }

        // Dialog cues match the Blender timeline and separate cue sheet; replace durations only
        // after the owner's recordings are actually timed.
        public static string Caption(double t)
        {
            if(t>=8&&t<11)return "Evet biliyorum ama yapmalıyım";
            if(t>=14&&t<18)return "Hayır bak dinle. bunun başka bir yolu yok.";
            if(t>=22&&t<25)return "YETER KAPAT ŞU TELEFONU.";
            return "";
        }

        private void OnApplicationPause(bool state){paused=state;holdTimer=0;}
        private void OnApplicationFocus(bool focus){unfocused=!focus;holdTimer=0;}

        private void Update()
        {
            if(finishing||paused||unfocused)return;
            if(tapSkipRect)tapSkipRect.localScale=Vector3.Lerp(tapSkipRect.localScale,Vector3.one*(tapSkipPressed ? .95f : 1f),1-Mathf.Exp(-19f*Time.unscaledDeltaTime));
            if(Application.isMobilePlatform)return;
            bool holding=Input.GetKey(KeyCode.Space);
            holdTimer=holding?holdTimer+Time.unscaledDeltaTime:0;
            if(skipCanvasGroup)skipCanvasGroup.alpha=Mathf.MoveTowards(skipCanvasGroup.alpha,holding?1:0,skipFadeSpeed*Time.unscaledDeltaTime);
            if(skipRadialFillImage)skipRadialFillImage.fillAmount=Mathf.Clamp01(holdTimer/Mathf.Max(.1f,requiredHoldDuration));
            if(holdTimer>=requiredHoldDuration)SkipOpening();
        }

        private IEnumerator FadeBlack(float seconds)
        {
            float start=blackFadeOverlay?blackFadeOverlay.alpha:1;
            for(float t=0;t<seconds;t+=Time.unscaledDeltaTime)
            { if(blackFadeOverlay)blackFadeOverlay.alpha=Mathf.Lerp(start,1,Mathf.SmoothStep(0,1,t/seconds));yield return null; }
            if(blackFadeOverlay)blackFadeOverlay.alpha=1;
        }

        private void SkipOpening(){if(!finishing)StartCoroutine(Finish());}

        private IEnumerator Finish()
        {
            if(finishing)yield break;
            finishing=true;
            if(tapSkipOverlay)tapSkipOverlay.SetActive(false);
            if(skipCanvasGroup)skipCanvasGroup.alpha=0;
            if(subtitle)subtitle.text="";
            yield return FadeBlack(videoFadeOutDuration);
            if(videoPlayer)videoPlayer.Stop();
            if(academyAmbienceSource) academyAmbienceSource.Stop();
            // Keep the New Game handoff explicit so AbandonedSchool cannot skip the arrival interaction.
            TheLastBell.Gameplay.MetroCheckpoint.MarkAcademyArrivalPending();
            ReleaseShot();
            if(videoCanvasGroup)videoCanvasGroup.alpha=0;
            yield return new WaitForSecondsRealtime(.28f);
            if (Application.CanStreamedLevelBeLoaded(nextSceneName)) SceneManager.LoadScene(nextSceneName);
            else Debug.LogError("[Opening] Missing gameplay scene "+nextSceneName);
        }
        private void OnDestroy()
        {
            ReleaseShot();
            if(subtitleFont)Destroy(subtitleFont);
        }

        private void BuildTapSkipButton()
        {
            MobileControlManager.EnsureEventSystemExists();
            var overlay = new GameObject("Opening_TapSkip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            tapSkipOverlay = overlay;
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var safe = new GameObject("Skip_SafeArea", typeof(RectTransform), typeof(SafeAreaFitter)).GetComponent<RectTransform>();
            safe.SetParent(overlay.transform, false);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var button = new GameObject("Opening_SkipButton", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
            var rect = (RectTransform)button.transform;
            rect.SetParent(safe, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-24f, -22f);
            rect.sizeDelta = new Vector2(124f, 56f);
            tapSkipRect = rect;
            var backdrop = button.GetComponent<Image>();
            backdrop.color = new Color(0.08f, 0.09f, 0.09f, 0.67f);
            button.targetGraphic = backdrop;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
            colors.pressedColor = new Color(0.77f, 0.74f, 0.68f, 0.86f);
            colors.fadeDuration = 0.13f;
            button.colors = colors;
            var input = button.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => tapSkipPressed = true);
            input.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => tapSkipPressed = false);
            input.triggers.Add(up);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => tapSkipPressed = false);
            input.triggers.Add(exit);

            var accent = new GameObject("Skip_Underline", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            accent.transform.SetParent(rect, false);
            accent.rectTransform.anchorMin = accent.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            accent.rectTransform.sizeDelta = new Vector2(96f, 1.5f);
            accent.rectTransform.anchoredPosition = Vector2.up * 5f;
            accent.color = new Color(0.74f, 0.66f, 0.50f, 0.65f);
            accent.raycastTarget = false;
            var label = new GameObject("Atla", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(rect, false);
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            label.text = "Atla";
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 22;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.94f, 0.88f, 0.75f);
            label.raycastTarget = false;
            button.onClick.AddListener(SkipOpening);
        }

        public void ConfigureSkipUI(CanvasGroup cg, Image fillImg, TMPro.TextMeshProUGUI text)
        {
            skipCanvasGroup = cg;
            skipRadialFillImage = fillImg;
            skipPromptText = text;
        }

        /// <summary>
        /// Sahne oluşturucu tarafından bileşenlerin temiz ve güvenli bağlanması için.
        /// </summary>
        public void ConfigureComponents(
            VideoPlayer vp, RawImage vDisplay, CanvasGroup vCg,
            Image tDisplay, CanvasGroup tCg, RectTransform tRect,
            CanvasGroup blackFade, AudioSource audioSrc, AudioClip jingleClip,
            string targetScene)
        {
            videoPlayer = vp;
            videoDisplay = vDisplay;
            videoCanvasGroup = vCg;
            titleDisplayImage = tDisplay;
            titleCanvasGroup = tCg;
            titleRectTransform = tRect;
            blackFadeOverlay = blackFade;
            horrorAudioSource = audioSrc;
            horrorJingleClip = jingleClip;
            nextSceneName = targetScene;
        }
    }
}
