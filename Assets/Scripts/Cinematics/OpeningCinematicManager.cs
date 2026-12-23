using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TheLastBell.UI;

namespace TheLastBell.Cinematics
{
    /// <summary>Plays the authored offline phone and driving masters in order. The old AI clip is
    /// never used as a fallback. The gameplay scene remains sole owner of the arrival actor/camera.
    /// A missing candidate media bundle skips the opening with a diagnostic, not a broken save.</summary>
    public class OpeningCinematicManager : MonoBehaviour
    {
        public const string RoomMovie = "Cinematics/OpeningRoom.mp4";
        public const string ReducedRoomMovie = "Cinematics/OpeningRoomReduced.mp4";
        public const string DriveMovie = "Cinematics/OpeningDrive.mp4";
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
        [SerializeField] private float prepareTimeoutSeconds = 15f;
        private GameObject tapSkipOverlay;
        private RectTransform tapSkipRect;
        private bool tapSkipPressed, prepared, ended, failed, finishing, paused;
        private float holdTimer;
        private RenderTexture runtimeRT;
        private TextMeshProUGUI subtitle;
        private TMP_FontAsset subtitleFont;

        private void Awake()
        {
            if (!videoPlayer) videoPlayer = GetComponent<VideoPlayer>();
            if (blackFadeOverlay) blackFadeOverlay.alpha = 1;
            if (titleCanvasGroup) titleCanvasGroup.alpha = 0;
            if (videoCanvasGroup) videoCanvasGroup.alpha = 0;
            if (skipCanvasGroup) skipCanvasGroup.alpha = 0;
            if (skipRadialFillImage) skipRadialFillImage.fillAmount = 0;
            if (horrorAudioSource) horrorAudioSource.Stop();
            if (!videoPlayer) return;
            videoPlayer.Stop();
            videoPlayer.playOnAwake = false;
            videoPlayer.clip = null;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = "";
            videoPlayer.isLooping = false;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = true;
            var audio = GetComponent<AudioSource>();
            if (audio)
            {
                videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
                videoPlayer.controlledAudioTrackCount = 1;
                videoPlayer.SetTargetAudioSource(0,audio);
            }
            else videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            // Single bounded render texture reused through the two videos; avoid a second 1080p buffer.
            runtimeRT = new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32) {
                name="TLB_AuthoredOpening_RT", useMipMap=false, autoGenerateMips=false, filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp
            };
            runtimeRT.Create();
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = runtimeRT;
            if (videoDisplay) { videoDisplay.texture=runtimeRT;videoDisplay.color=Color.white; }
            videoPlayer.prepareCompleted += Prepared;
            videoPlayer.loopPointReached += Ended;
            videoPlayer.errorReceived += Error;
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
            if (!videoDisplay) return;
            var rect=new GameObject("AuthoredOpeningSubtitle",typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(videoDisplay.rectTransform,false);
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
            string room=PlayerPrefs.GetInt(ReducedFlashKey,1)!=0?ReducedRoomMovie:RoomMovie;
            // All masters are produced together. On desktop, check both before entering playback.
            if (!videoPlayer || (!Application.isMobilePlatform &&
                (!File.Exists(Path.Combine(Application.streamingAssetsPath,room)) ||
                 !File.Exists(Path.Combine(Application.streamingAssetsPath,DriveMovie)))))
            {
                Debug.LogWarning("[Opening] Authored cinematic media not installed. Continuing to the existing playable arrival; old AI video is inactive.");
                yield return Finish();
                yield break;
            }
            yield return PlaySegment(room,true);
            if (!failed && !finishing) yield return PlaySegment(DriveMovie,false);
            if (!finishing) yield return Finish();
        }

        private IEnumerator PlaySegment(string file,bool phone)
        {
            prepared=ended=failed=false;
            if (blackFadeOverlay) blackFadeOverlay.alpha=1;
            if (videoCanvasGroup) videoCanvasGroup.alpha=0;
            if (subtitle) subtitle.text="";
            videoPlayer.Stop();
            videoPlayer.url=Application.streamingAssetsPath.TrimEnd('/')+"/"+file;
            videoPlayer.Prepare();
            float wait=0;
            while(!prepared&&!failed&&!finishing&&wait<prepareTimeoutSeconds)
            { if(!paused)wait+=Time.unscaledDeltaTime;yield return null; }
            if(finishing) yield break;
            if(!prepared || failed) { failed=true; Debug.LogWarning("[Opening] Could not prepare "+file);yield break; }
            if(videoPlayer.audioTrackCount>0 && videoPlayer.audioOutputMode==VideoAudioOutputMode.AudioSource)
                videoPlayer.EnableAudioTrack(0,true);
            videoPlayer.Play();
            while(paused&&!finishing)yield return null;
            // Wait for the first decoded frame with a bounded watchdog.
            float first=0;
            while(videoPlayer.frame<0&&!failed&&!finishing&&first<prepareTimeoutSeconds)
            { if(!paused)first+=Time.unscaledDeltaTime;yield return null; }
            if(finishing)yield break;
            if(failed||videoPlayer.frame<0){failed=true;Debug.LogWarning("[Opening] No first frame for "+file);yield break;}
            if(videoCanvasGroup)videoCanvasGroup.alpha=1;
            for(float t=0;t<.45f&&!finishing&&!failed;t+=paused?0:Time.unscaledDeltaTime)
            { if(blackFadeOverlay)blackFadeOverlay.alpha=1-Mathf.SmoothStep(0,1,t/.45f);yield return null; }
            if(finishing)yield break;
            if(blackFadeOverlay)blackFadeOverlay.alpha=0;
            double last=videoPlayer.time; float stalled=0;
            while(!ended&&!failed&&!finishing)
            {
                double time=videoPlayer.time;
                if (subtitle) subtitle.text=phone&&PlayerPrefs.GetInt("DialogueSubtitles",1)!=0?Caption(time):"";
                if (!paused)
                {
                    stalled=Mathf.Abs((float)(time-last))>.001f?0:stalled+Time.unscaledDeltaTime;
                    if(videoPlayer.frameCount>2&&videoPlayer.frame>=(long)videoPlayer.frameCount-2)ended=true;
                    if(stalled>12){failed=true;Debug.LogWarning("[Opening] Playback stalled: "+file);}
                }
                last=time;yield return null;
            }
            if(finishing)yield break;
            if(subtitle)subtitle.text="";
            yield return FadeBlack(.55f);
            videoPlayer.Stop();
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

        private void Prepared(VideoPlayer p)=>prepared=true;
        private void Ended(VideoPlayer p)=>ended=true;
        private void Error(VideoPlayer p,string message){failed=true;Debug.LogWarning("[Opening] "+message);}
        private void OnApplicationPause(bool state)
        {
            paused=state;
            if(!videoPlayer||!videoPlayer.isPrepared||finishing)return;
            if(state)videoPlayer.Pause();else if(!ended&&!failed)videoPlayer.Play();
        }

        private void Update()
        {
            if(finishing)return;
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
            if(videoCanvasGroup)videoCanvasGroup.alpha=0;
            yield return new WaitForSecondsRealtime(.28f);
            if (Application.CanStreamedLevelBeLoaded(nextSceneName)) SceneManager.LoadScene(nextSceneName);
            else Debug.LogError("[Opening] Missing gameplay scene "+nextSceneName);
        }
        private void OnDestroy()
        {
            if(videoPlayer){videoPlayer.prepareCompleted-=Prepared;videoPlayer.loopPointReached-=Ended;videoPlayer.errorReceived-=Error;videoPlayer.targetTexture=null;}
            if(runtimeRT){runtimeRT.Release();Destroy(runtimeRT);}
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
