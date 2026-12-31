using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TheLastBell.UI;

namespace TheLastBell.QA
{
    [DefaultExecutionOrder(-200)]
    public sealed class MenuQARunner : MonoBehaviour
    {
        private string output;
        private bool failed;
        private void Awake()
        {
            output = Environment.GetEnvironmentVariable("TLB_MENU_QA_OUTPUT");
            Directory.CreateDirectory(output);
            PlayerPrefs.DeleteKey(DisplayGamma.CalibratedKey);
            PlayerPrefs.DeleteKey(DisplayGamma.ValueKey);
            PlayerPrefs.DeleteKey(DesktopGraphicsSettings.ResolutionPref);
            DisplayGamma.Preview(1);
            // Linux QA only. The production MP4 stays in both release players.
            var background = FindAnyObjectByType<VideoPlayer>();
            if (background)
            {
                background.source = VideoSource.Url;
                background.url = Path.Combine(Application.streamingAssetsPath, "MenuLinuxQA.webm");
            }
        }
        private IEnumerator Start()
        {
            yield return null;
            var menu = FindAnyObjectByType<PremiumDemoMenu>();
            if (!menu) { Fail("Menu not initialized"); Finish(); yield break; }
            yield return new WaitForSecondsRealtime(2.6f);
            Check(GameObject.Find("StudioName")?.GetComponent<TMP_Text>().alpha > .90f == true, "Studio introduction fully visible");
            yield return Capture("01-studio");
            foreach (var name in new[]{"ContentWarningAudio","ContentWarningLight"})
            {
                yield return new WaitUntil(()=>GameObject.Find(name)!=null);
                yield return new WaitForSecondsRealtime(.6f);
                yield return Capture(name);
                var next = GameObject.Find(name).GetComponentInChildren<Button>();
                Check(!next.interactable,"Warning has protected reading time");
                yield return new WaitUntil(()=>next.interactable);
                next.onClick.Invoke();
            }
            yield return new WaitUntil(() => GameObject.Find("GammaCalibration") != null);
            yield return Capture("02-gamma");
            var slider = GameObject.Find("GammaCalibration").GetComponentInChildren<Slider>();
            slider.value = 1.2f;
            Check(Mathf.Abs(DisplayGamma.Value - 1.2f) < .01f, "Gamma slider changes live render parameter");
            menu.ConfirmGamma();
            Check(PlayerPrefs.GetInt(DisplayGamma.CalibratedKey) == 1 && Mathf.Abs(PlayerPrefs.GetFloat(DisplayGamma.ValueKey)-1.2f)<.01f, "Gamma saved");
            var video = FindAnyObjectByType<VideoPlayer>();
            float deadline = Time.realtimeSinceStartup + 15;
            while (video && !video.isPlaying && Time.realtimeSinceStartup < deadline) yield return null;
            Check(video && video.isPlaying && video.isLooping, "Linux VP8 copy running and looping");
            yield return new WaitForSecondsRealtime(1);
            yield return Capture("03-main-menu");
            menu.OpenCredits();
            yield return new WaitForSecondsRealtime(.6f);
            Check(GameObject.Find("Producer")?.GetComponent<TMP_Text>().text == "Yapımcı: Yasin","Producer credit");
            yield return Capture("05-credits");
            long frame = video ? video.frame : -1;
            menu.OpenSettings();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Capture("04-settings");
            Check(video && video.isPlaying && video.frame != frame, "Video continues in settings");
            menu.OpenGamma();
            Check(GameObject.Find("GammaCalibration") != null, "Recalibration opens");
            menu.ConfirmGamma();
            Check(GameObject.Find("SettingsFullscreen") != null, "Recalibration returns to settings");
            Finish();
        }
        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(output,name+".png");
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup+5;
            while ((!File.Exists(path) || new FileInfo(path).Length<1000) && Time.realtimeSinceStartup<until) yield return null;
            Check(File.Exists(path) && new FileInfo(path).Length>1000, "Screenshot "+name+" ("+Screen.width+"x"+Screen.height+")");
        }
        private void Check(bool value,string text) { if(!value) Fail(text); else Report("PASS "+text); }
        private void Fail(string text) { failed=true;Report("FAIL "+text); }
        private void Report(string text) { Debug.Log("[MENU QA] "+text); File.AppendAllText(Path.Combine(output,"report.txt"),text+"\n"); }
        private void Finish(){ Application.Quit(failed?1:0); }
    }
}
