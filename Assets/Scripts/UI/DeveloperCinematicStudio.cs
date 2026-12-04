using System;
using System.Linq;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    [DisallowMultipleComponent]
    internal sealed class DeveloperCinematicStudio : MonoBehaviour
    {
        private static readonly int[] ShotStages = { 0, 1, 2, 4, 7, 8, 20, 26, 28, 30, 15, 16 };
        private readonly DeveloperCaptureCamera.Shot?[] savedShots = new DeveloperCaptureCamera.Shot?[3];
        private DeveloperCaptureCamera.Shot? start, end;
        private DeveloperCaptureCamera cameraRig;
        private CanvasGroup gameplayHud;
        private ChapterDialogue dialogue;
        private DeveloperDestination[] destinations;
        private Func<DeveloperDestination, bool> jump;
        private GameObject surface, letterbox;
        private RectTransform controls, panel, safe;
        private Text message, viewButton, fovLabel;
        private Slider fovControl;
        private CinematicTouchPad movePad, lookPad;
        private float hudAlpha, speed = 3f, sensitivity = 135f, duration = 5f, cleanExitHold;
        private bool hudRaycasts, hudInteractable, showHud, showSubtitles, clean, up, down;
        private bool ownsPresentation, hudSnapshot, closing;

        internal bool Begin(Canvas hud, Transform player, DeveloperDestination[] anchors,
            Func<DeveloperDestination,bool> travel)
        {
            if (DeveloperCaptureCamera.Active || hud == null || player == null) return false;
            cameraRig ??= gameObject.GetComponent<DeveloperCaptureCamera>() ?? gameObject.AddComponent<DeveloperCaptureCamera>();
            if (!cameraRig.Begin(Camera.main, player)) return false;
            destinations = anchors;
            jump = travel;
            dialogue = FindFirstObjectByType<ChapterDialogue>();
            gameplayHud = hud.GetComponent<CanvasGroup>() ?? hud.gameObject.AddComponent<CanvasGroup>();
            hudAlpha = gameplayHud.alpha;
            hudInteractable = gameplayHud.interactable;
            hudRaycasts = gameplayHud.blocksRaycasts;
            hudSnapshot = true;
            gameplayHud.interactable = false;
            gameplayHud.blocksRaycasts = false;
            ownsPresentation = true;
            try
            {
                Build(hud);
                RefreshPresentation();
                SetRate(0f,"Sahne donduruldu · Sol alan hareket · Sağ alan bakış");
                enabled = true;
                return true;
            }
            catch
            {
                End();
                throw;
            }
        }

        private void Build(Canvas hud)
        {
            surface = new GameObject("Sinema Stüdyosu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas = surface.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = surface.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = hud.GetComponent<CanvasScaler>()?.referenceResolution ?? new Vector2(1920f,1080f);
            scaler.matchWidthOrHeight = .5f;
            var matte = FacilityUI.Region(surface.transform,"Sinema şeritleri",Vector2.zero,Vector2.one);
            FacilityUI.Surface(FacilityUI.Region(matte,"Üst şerit",new(0,.915f),Vector2.one).gameObject,Color.black);
            FacilityUI.Surface(FacilityUI.Region(matte,"Alt şerit",Vector2.zero,new(1,.085f)).gameObject,Color.black);
            letterbox = matte.gameObject;
            letterbox.SetActive(false);
            safe = FacilityUI.Region(surface.transform,"Güvenli alan",Vector2.zero,Vector2.one);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            controls = FacilityUI.Region(safe,"Çekim kontrolleri",Vector2.zero,Vector2.one);

            movePad = MakePad("HAREKET", new(.025f,.095f),new(.46f,.83f),false);
            lookPad = MakePad("BAKIŞ", new(.54f,.095f),new(.975f,.83f),true);
            Hold("YÜKSEL", new(.375f,.035f), new(.492f,.15f), state => up = state);
            Hold("ALÇAL", new(.508f,.035f), new(.625f,.15f), state => down = state);

            var bar = FacilityUI.Region(controls,"Stüdyo araçları", new(.025f,.857f),new(.975f,.985f));
            FacilityUI.Surface(bar.gameObject,FacilityUI.Frame,true);
            Text title = FacilityUI.Text(bar,"Başlık","SİNEMATİK\nSTÜDYO",new(.024f,.04f),new(.195f,.96f),31);
            title.color = FacilityUI.Accent;
            LabelButton(bar,"GÖRÜNÜM",new(.205f,.13f),new(.355f,.87f),() => OpenPanel("Görünüm",BuildView));
            LabelButton(bar,"KAMERA YOLU",new(.365f,.13f),new(.526f,.87f),() => OpenPanel("Kamera yolu",BuildPath));
            LabelButton(bar,"KONUMLAR",new(.536f,.13f),new(.683f,.87f),() => OpenPanel("Çekim konumları",BuildLocations));
            LabelButton(bar,"TEMİZ ÇEKİM",new(.693f,.13f),new(.858f,.87f),() => ToggleClean(true));
            LabelButton(bar,"ÇIKIŞ",new(.868f,.13f),new(.985f,.87f),End);
            message = FacilityUI.Text(controls,"Durum","Sol alan hareket · Sağ alan bakış",
                new(.022f,.005f),new(.38f,.09f),24);
            message.color = FacilityUI.Muted;
        }

        private CinematicTouchPad MakePad(string title, Vector2 min, Vector2 max, bool look)
        {
            var pad = FacilityUI.Region(controls,title,min,max);
            FacilityUI.Surface(pad.gameObject,new Color(.10f,.17f,.17f,.09f),true);
            FacilityUI.Text(pad,title,title,new(.04f,.01f),new(.96f,.13f),25,TextAnchor.MiddleCenter).color = FacilityUI.Muted;
            var input = pad.gameObject.AddComponent<CinematicTouchPad>();
            input.IsLookPad = look;
            return input;
        }

        private void Hold(string title, Vector2 min, Vector2 max, Action<bool> callback)
        {
            var label = LabelButton(controls,title,min,max,null);
            var hold = label.transform.parent.gameObject.AddComponent<MobileHoldButton>();
            hold.onPointerDown = () => callback(true);
            hold.onPointerUp = () => callback(false);
        }

        private void OpenPanel(string title, Action<RectTransform> fill)
        {
            if (panel != null && panel.name == title) { ClosePanel(); return; }
            ClosePanel();
            panel = FacilityUI.Region(controls,title,new(.545f,.16f),new(.975f,.835f));
            FacilityUI.Surface(panel.gameObject,FacilityUI.Frame,true);
            FacilityUI.Text(panel,"Bölüm",title,new(.045f,.87f),new(.70f,.98f),36);
            LabelButton(panel,"KAPAT",new(.73f,.855f),new(.97f,.98f),ClosePanel);
            FillPanel(fill);
        }

        private void FillPanel(Action<RectTransform> fill) =>
            fill(FacilityUI.Scroll(panel,"Ayarlar",new(.035f,.025f),new(.968f,.83f)));

        private void ClosePanel()
        {
            if (panel == null) return;
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
            fovControl = null;
            fovLabel = viewButton = null;
        }

        private void BuildView(RectTransform list)
        {
            viewButton = Row(list,HudLabel(),() =>
            {
                showHud = !showHud;
                RefreshPresentation();
            });
            ToggleRow(list,"Altyazılar",showSubtitles, value => { showSubtitles = value; RefreshPresentation(); });
            ToggleRow(list,"Oyuncu ve eller",cameraRig.PlayerVisible, value => cameraRig.PlayerVisible = value);
            ToggleRow(list,"Sinema şeritleri",letterbox.activeSelf,value => letterbox.SetActive(value));
            var cleanHint = FacilityUI.Text(list,"Temiz çekim ipucu","Temiz çekimden dönmek için iki parmağınızı basılı tutun.",
                Vector2.zero,Vector2.one,24);
            cleanHint.color = FacilityUI.Muted;
            cleanHint.gameObject.AddComponent<LayoutElement>().preferredHeight = 45f;
            (fovControl,fovLabel) = Value(list,"Görüş açısı",20f,100f,cameraRig.Current.fov,"°",cameraRig.SetFov);
            Value(list,"Kamera hızı",.35f,16f,speed," m/sn", value => speed = value);
            Value(list,"Bakış hassasiyeti",45f,270f,sensitivity,"°", value => sensitivity = value);
            Row(list,"Zamanı Dondur",() => SetRate(0f,"Sahne donduruldu."));
            Row(list,"Yavaş Çekim  ·  %25",() => SetRate(.25f,"Yavaş çekim etkin."));
            Row(list,"Normal Hız",() => SetRate(1f,"Normal hız etkin."));
            Row(list,"Oynanış Kadrajına Dön",() => { cameraRig.MatchGameplay(); SyncFov(); });
        }

        private void BuildPath(RectTransform list)
        {
            Row(list,"Başlangıç Noktasını Kaydet",() => { start = cameraRig.Current; Say("Başlangıç noktası kaydedildi."); });
            Row(list,"Bitiş Noktasını Kaydet",() => { end = cameraRig.Current; Say("Bitiş noktası kaydedildi."); });
            Value(list,"Hareket süresi",1f,30f,duration," sn", value => duration = value);
            Row(list,"Kamera Yolunu Oynat",() => PlayPath(false));
            Row(list,"Temiz Çekimde Oynat",() => PlayPath(true));
            Row(list,"Kamera Yolunu Durdur",() => { cameraRig.StopPath(); Say("Kamera yolu durduruldu."); });
            for (int i = 0; i < savedShots.Length; i++)
            {
                int slot = i;
                Row(list,$"Kamera Noktası {i+1} · Kaydet",() => { savedShots[slot] = cameraRig.Current; Say($"Nokta {slot+1} kaydedildi."); });
                Row(list,$"Kamera Noktası {i+1} · Yükle",() =>
                {
                    if (!savedShots[slot].HasValue) { Say("Bu kamera noktası boş."); return; }
                    cameraRig.Frame(savedShots[slot].Value);
                    SyncFov();
                });
            }
        }

        private void PlayPath(bool cleanShot)
        {
            if (!start.HasValue || !end.HasValue) { Say("Önce iki uç noktayı kaydet."); return; }
            ClosePanel();
            if (cleanShot) ToggleClean(true);
            cameraRig.Play(start.Value,end.Value,duration);
            Say("Kamera yolu oynuyor.");
        }

        private void BuildLocations(RectTransform list)
        {
            var note = FacilityUI.Text(list,"Çekim oturumu","Konum seçimi, geçici bir geliştirici oturumu hazırlar.",
                Vector2.zero,Vector2.one,25);
            note.gameObject.AddComponent<LayoutElement>().preferredHeight = 65f;
            foreach (int stage in ShotStages)
            {
                var destination = destinations.FirstOrDefault(anchor => anchor.Stage == stage);
                if (destination == null) continue;
                string title = stage switch
                {
                    0 => "Dış Giriş",
                    2 => "İlk Koridor",
                    20 => "Resepsiyon",
                    26 => "MATEN Koridoru",
                    28 => "ANA MERKEZ Kapısı",
                    30 => "Metro İstasyonu",
                    _ => destination.Label
                };
                Row(list,title,() =>
                {
                    if (!jump(destination)) Say("Işınlanmak için etkin etkileşimi veya sekansı bitir.");
                });
            }
        }

        private static Text Row(RectTransform list, string title, Action action)
        {
            var label = LabelButton(list,title,Vector2.zero,Vector2.one,action);
            label.transform.parent.gameObject.AddComponent<LayoutElement>().preferredHeight = 70f;
            return label;
        }

        private static void ToggleRow(RectTransform list, string title, bool value, Action<bool> change)
        {
            Text label = null;
            string Caption() => title + (value ? " · Açık" : " · Kapalı");
            label = Row(list,Caption(),() => { value = !value; change(value); label.text = Caption(); });
        }

        private static (Slider,Text) Value(RectTransform list, string title, float min, float max, float initial,
            string unit, Action<float> change)
        {
            var row = FacilityUI.Region(list,title,Vector2.zero,Vector2.one);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 100f;
            var caption = FacilityUI.Text(row,"Değer","",new(.025f,.54f),new(.975f,1f),29);
            var root = FacilityUI.Region(row,"Ayar",new(.035f,.04f),new(.965f,.53f));
            var slider = root.gameObject.AddComponent<Slider>();
            var rail = FacilityUI.Region(root,"Ray",new(0,.38f),new(1,.66f));
            FacilityUI.Surface(rail.gameObject,FacilityUI.Control,true);
            var area = FacilityUI.Region(root,"Tutamak alanı",new(.02f,0),new(.98f,1));
            var handle = FacilityUI.Region(area,"Tutamak",new(0,.13f),new(0,.87f));
            handle.sizeDelta = new Vector2(34f,0f);
            slider.targetGraphic = FacilityUI.Surface(handle.gameObject,FacilityUI.Accent,true);
            slider.handleRect = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(initial);
            void SetCaption(float value) => caption.text = $"{title}   {value:0.#}{unit}";
            SetCaption(initial);
            slider.onValueChanged.AddListener(value => { SetCaption(value); change(value); });
            return (slider,caption);
        }

        private static Text LabelButton(RectTransform host, string title, Vector2 min, Vector2 max, Action action)
        {
            var rect = FacilityUI.Region(host,title,min,max);
            var button = FacilityUI.Button(rect,FacilityUI.Control);
            if (action != null) button.onClick.AddListener(() => action());
            var label = FacilityUI.Text(rect,"Etiket",title,new(.04f,.055f),new(.96f,.945f),30,TextAnchor.MiddleCenter);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 20;
            label.resizeTextMaxSize = 30;
            return label;
        }

        private void SetRate(float rate, string text)
        {
            cameraRig.SetSceneRate(rate);
            Say(text);
        }

        private void LateUpdate()
        {
            if (!ownsPresentation) return;
            float dt = Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (clean) ToggleClean(false);
                else if (panel != null) ClosePanel();
                else End();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F9)) ToggleClean(!clean);
            if (clean)
            {
                cleanExitHold = Input.touchCount >= 2 ? cleanExitHold + dt : 0f;
                if (cleanExitHold >= .55f) ToggleClean(false);
                cameraRig.Advance(Vector3.zero,Vector2.zero,0f,dt);
                return;
            }
            Vector2 movement = movePad.Move;
            movement.x += Axis(KeyCode.A,KeyCode.D);
            movement.y += Axis(KeyCode.S,KeyCode.W);
            float height = (up ? 1f : 0f) - (down ? 1f : 0f) + Axis(KeyCode.Q,KeyCode.E);
            var drag = lookPad.TakeLook() * sensitivity;
            if (Input.GetMouseButton(1))
                drag += new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")) * (sensitivity*.024f);
            float speedFactor = Input.GetKey(KeyCode.LeftShift) ? 2.25f : Input.GetKey(KeyCode.LeftControl) ? .25f : 1f;
            cameraRig.Advance(new Vector3(movement.x,height,movement.y),drag,speed*speedFactor,dt);
            if (fovControl != null) SyncFov();
        }

        private static float Axis(KeyCode negative, KeyCode positive) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);

        private void SyncFov()
        {
            if (fovControl == null || Mathf.Abs(fovControl.value-cameraRig.Current.fov) < .05f) return;
            fovControl.SetValueWithoutNotify(cameraRig.Current.fov);
            fovLabel.text = $"Görüş açısı   {cameraRig.Current.fov:0.#}°";
        }

        private void ToggleClean(bool value)
        {
            if (value) ClosePanel();
            clean = value;
            cleanExitHold = 0f;
            controls.gameObject.SetActive(!clean);
            RefreshPresentation();
            if (!clean) Say("Sol alan hareket · Sağ alan bakış");
        }

        private string HudLabel() => showHud ? "Arayüzü Gizle" : "Arayüzü Göster";

        private void RefreshPresentation()
        {
            // A zero parent CanvasGroup can cull the independent subtitle group.
            if (gameplayHud != null)
                gameplayHud.alpha = showHud && !clean ? hudAlpha : showSubtitles ? .00001f : 0f;
            if (viewButton != null) viewButton.text = HudLabel();
            dialogue?.SetCaptureSubtitles(showSubtitles);
        }

        private void Say(string value)
        {
            if (message != null) message.text = value;
        }

        internal void End()
        {
            if (!ownsPresentation || closing) return;
            closing = true;
            cameraRig.End();
            if (hudSnapshot && gameplayHud != null)
            {
                gameplayHud.alpha = hudAlpha;
                gameplayHud.interactable = hudInteractable;
                gameplayHud.blocksRaycasts = hudRaycasts;
            }
            dialogue?.SetCaptureSubtitles(null);
            if (surface != null)
            {
                surface.SetActive(false);
                Destroy(surface);
            }
            surface = null;
            panel = null;
            fovControl = null;
            fovLabel = viewButton = null;
            clean = up = down = false;
            ownsPresentation = closing = hudSnapshot = false;
            enabled = false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused || !ownsPresentation) return;
            movePad?.Clear();
            lookPad?.Clear();
            up = down = false;
            cleanExitHold = 0f;
        }

        private void OnDisable() => End();
    }
}
