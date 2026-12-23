using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public sealed partial class PremiumDemoMenu
    {
        private RectTransform tabs, settingsViewport, rows;
        private CanvasGroup rowGroup;
        private ScrollRect scroll;
        private readonly List<MenuTextAction> categoryButtons = new List<MenuTextAction>();
        private Slider gammaSlider;
        private TMP_Text gammaValue;
        private RawImage[] bells;
        private readonly float[] bellLevels = { .012f, .045f, .16f };
        private static readonly string[] Categories = { "EKRAN", "GRAFİK", "SES", "KONTROLLER", "ERİŞİLEBİLİRLİK" };

        private void BuildSettings()
        {
            settings=Rect(safe,"SettingsFullscreen",0,0,1,1); settingsGroup=Group(settings);
            Image(settings,"DarkGlass",-1,-1,2,2,new Color(.025f,.015f,.023f,.84f));
            Label(settings,"Title","AYARLAR",.07f,.785f,.62f,.95f,92,Ink,true,TextAlignmentOptions.Left);
            Label(settings,"Section","THE LAST BELL",.60f,.87f,.94f,.95f,24,Muted,false,TextAlignmentOptions.Right);
            Image(settings,"HeaderRule",.07f,.78f,.94f,.783f,Rule).raycastTarget=false;
            tabs=Rect(settings,"Categories",.07f,.15f,.25f,.75f);
            for(int i=0;i<Categories.Length;i++)
            {
                int category=i;
                var b=ActionText(tabs,Categories[i],0,1-(i+1)/5f,1,1-i/5f,32,()=>SelectCategory(category));
                b.Button.navigation=new Navigation {mode=Navigation.Mode.Automatic};
                categoryButtons.Add(b);
            }
            settingsViewport=Rect(settings,"SettingsViewport",.29f,.13f,.94f,.75f);
            var bg=settingsViewport.gameObject.AddComponent<Image>();bg.color=new Color(.07f,.045f,.055f,.42f);
            settingsViewport.gameObject.AddComponent<RectMask2D>();
            scroll=settingsViewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=settingsViewport;scroll.horizontal=false;scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            rows=Rect(settingsViewport,"Rows",0,1,1,1);rows.pivot=new Vector2(.5f,1);rows.anchoredPosition=Vector2.zero;
            var layout=rows.gameObject.AddComponent<VerticalLayoutGroup>();layout.padding=new RectOffset(24,24,12,12);layout.spacing=3;
            layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            rows.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            rowGroup=Group(rows);scroll.content=rows;
            ActionText(settings,"‹  ANA MENÜ",.065f,.025f,.32f,.115f,32,RevealHome).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            Label(settings,"Saved","AYARLAR OTOMATİK KAYDEDİLİR",.48f,.025f,.94f,.115f,23,Muted,false,TextAlignmentOptions.Right);
        }
        private void LayoutSettings(bool compact)
        {
            if(!tabs) return;
            tabs.anchorMin=compact?new Vector2(.055f,.66f):new Vector2(.055f,.15f);
            tabs.anchorMax=compact?new Vector2(.945f,.777f):new Vector2(.26f,.75f);
            settingsViewport.anchorMin=compact?new Vector2(.055f,.13f):new Vector2(.29f,.13f);
            settingsViewport.anchorMax=compact?new Vector2(.945f,.65f):new Vector2(.945f,.75f);
            for(int i=0;i<categoryButtons.Count;i++)
            {
                var r=(RectTransform)categoryButtons[i].transform;
                r.anchorMin=compact?new Vector2(i/5f,0):new Vector2(0,1-(i+1)/5f);
                r.anchorMax=compact?new Vector2((i+1)/5f,1):new Vector2(1,1-i/5f);
            }
        }
        private void SelectCategory(int category)
        {
            activeCategory=category;
            for(int i=0;i<categoryButtons.Count;i++) categoryButtons[i].SetSelected(i==category,1);
            foreach(Transform child in rows) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            scroll.StopMovement();
            bool pc=!mobile;
            switch(category)
            {
                case 0:
                    if(pc)
                    {
                        var resolutions=Screen.resolutions;
                        var labels=new string[Mathf.Max(1,resolutions.Length)];
                        if(resolutions.Length==0) labels[0]="Varsayılan";
                        for(int i=0;i<resolutions.Length;i++) labels[i]=$"{resolutions[i].width} × {resolutions[i].height} / {resolutions[i].refreshRateRatio.value:0} Hz";
                        int currentResolution=Array.FindIndex(resolutions,r=>r.width==Screen.width && r.height==Screen.height);
                        Choice("Ekran çözünürlüğü",labels,Int(DesktopGraphicsSettings.ResolutionPref,Mathf.Max(0,currentResolution)),i=>DesktopGraphicsSettings.ApplyResolution(i,Int(DesktopGraphicsSettings.DisplayModePref,1)));
                        Choice("Ekran modu",new[]{"Tam ekran","Kenarlıksız","Pencereli"},Int(DesktopGraphicsSettings.DisplayModePref,1),i=>DesktopGraphicsSettings.ApplyResolution(Int(DesktopGraphicsSettings.ResolutionPref,Mathf.Max(0,currentResolution)),i));
                        Choice("FPS sınırı",new[]{"30","60","120","144","Sınırsız"},Int(DesktopGraphicsSettings.FpsPref,1),i=>DesktopGraphicsSettings.ApplyFrameRate(i,Int(DesktopGraphicsSettings.VsyncPref,0)));
                        Switch("Dikey senkronizasyon",Int(DesktopGraphicsSettings.VsyncPref,0)!=0,b=>DesktopGraphicsSettings.ApplyFrameRate(Int(DesktopGraphicsSettings.FpsPref,1),b?1:0));
                    }
                    else Choice("Hedef FPS",new[]{"30","60","120"},Int("TLB_TargetFPS",1),owner.SetFPS);
                    Command("Gamma kalibrasyonu","AYARLA ›",()=>OpenGamma());
                    break;
                case 1:
                    if(pc)
                    {
                        Choice("Grafik kalitesi",DesktopGraphicsSettings.QualityNames,Int(DesktopGraphicsSettings.QualityPref,1),i=>{DesktopGraphicsSettings.ApplyPreset(i,true);DesktopGraphicsSettings.ApplyIndividualSettings();});
                        Choice("Gölge kalitesi",new[]{"Kapalı","Orta","Yüksek","Ultra"},Int(DesktopGraphicsSettings.ShadowPref,1),i=>GraphicsInt(DesktopGraphicsSettings.ShadowPref,i));
                        Range("Gölge mesafesi",15,150,Float(DesktopGraphicsSettings.ShadowDistancePref,45), "0",v=>{Save(DesktopGraphicsSettings.ShadowDistancePref,v);DesktopGraphicsSettings.ApplyIndividualSettings();});
                        Choice("Doku kalitesi",DesktopGraphicsSettings.QualityNames,Int(DesktopGraphicsSettings.TexturePref,1),i=>GraphicsInt(DesktopGraphicsSettings.TexturePref,i));
                        int[] aa={0,2,4,8}; int aaIndex=Array.IndexOf(aa,Int(DesktopGraphicsSettings.AntiAliasingPref,2));
                        Choice("Kenar yumuşatma",new[]{"Kapalı","2x MSAA","4x MSAA","8x MSAA"},Mathf.Max(0,aaIndex),i=>GraphicsInt(DesktopGraphicsSettings.AntiAliasingPref,aa[i]));
                        Switch("Ortam gölgelendirmesi",Int(DesktopGraphicsSettings.AoPref,1)!=0,b=>{Save(DesktopGraphicsSettings.AoPref,b?1:0);Shader.SetGlobalFloat("_TLB_AmbientOcclusion",b?1:0);});
                        Switch("Yansımalar",Int(DesktopGraphicsSettings.ReflectionPref,1)!=0,b=>GraphicsInt(DesktopGraphicsSettings.ReflectionPref,b?1:0));
                        Choice("Görüş mesafesi",DesktopGraphicsSettings.QualityNames,Int(DesktopGraphicsSettings.LodPref,1),i=>GraphicsInt(DesktopGraphicsSettings.LodPref,i));
                        Range("Görüş açısı (FOV)",55,95,Float(DesktopGraphicsSettings.FovPref,60),"0",DesktopGraphicsSettings.ApplyFov);
                    }
                    else Choice("Grafik kalitesi",new[]{"Çok düşük","Düşük","Orta","Yüksek","Çok yüksek","Ultra"},Int("TLB_QualityLevel",QualitySettings.GetQualityLevel()),owner.SetQuality);
                    break;
                case 2:
                    Range("Genel ses",0,1,Float("TLB_MasterVolume",.8f),"0%",owner.SetMasterVolume);
                    Range("Müzik",0,1,Float("TLB_MusicVolume",.7f),"0%",owner.SetMusicVolume);
                    Range("Korku ve efektler",0,1,Float("TLB_SFXVolume",.9f),"0%",owner.SetSFXVolume);
                    Range("Diyalog",0,1,Float("DialogueVolume",1),"0%",v=>Save("DialogueVolume",v));
                    break;
                case 3:
                    if(pc)
                    {
                        Range("Fare hassasiyeti",.2f,6,Float("TLB_PC_MouseSensitivity",2),"0.00",v=>Save("TLB_PC_MouseSensitivity",v));
                        Switch("Y eksenini ters çevir",Int("TLB_PC_InvertY",0)!=0,b=>Save("TLB_PC_InvertY",b?1:0));
                        Choice("Çömelme",new[]{"Basılı tut","Aç / kapa"},Int("TLB_PC_CrouchToggle",1),i=>Save("TLB_PC_CrouchToggle",i));
                        Choice("Koşma",new[]{"Basılı tut","Aç / kapa"},Int("TLB_PC_SprintToggle",0),i=>DesktopInputRouter.SetSprintToggle(i==1));
                        Info("WASD: Hareket  •  E: Etkileşim  •  F: Fener  •  TAB: Çanta  •  ESC: Duraklat");
                    }
                    else
                    {
                        Range("Bakış hassasiyeti",.05f,.50f,Float(TouchLookZone.PREF_LOOK_SENSITIVITY,.18f),"0.00",v=>Save(TouchLookZone.PREF_LOOK_SENSITIVITY,v));
                        Switch("Titreşim",Int("TLB_Haptics",1)!=0,owner.SetHaptics);
                        Info("Sol kontrol alanı: hareket  •  Sağ ekran: bakış  •  Ekrandaki eylem düğmeleri");
                    }
                    break;
                case 4:
                    Switch("Altyazılar",Int("DialogueSubtitles",1)!=0,b=>Save("DialogueSubtitles",b?1:0));
                    Switch("Açılışta azaltılmış ışık efektleri",Int("TLB_ReducedOpeningFlash",1)!=0,b=>Save("TLB_ReducedOpeningFlash",b?1:0));
                    Switch("FPS sayacı",PlayerHUD.ShowFPS,PlayerHUD.SetShowFPS);
                    Command("Görüntü kalibrasyonu","AYARLA ›",()=>OpenGamma());
                    break;
            }
            Canvas.ForceUpdateCanvases(); scroll.verticalNormalizedPosition=1;
            StartCoroutine(FadeGroup(rowGroup));
        }
        private static int Int(string k,int d)=>PlayerPrefs.GetInt(k,d);
        private static float Float(string k,float d)=>PlayerPrefs.GetFloat(k,d);
        private static void Save(string k,int v){PlayerPrefs.SetInt(k,v);PlayerPrefs.Save();}
        private static void Save(string k,float v){PlayerPrefs.SetFloat(k,v);PlayerPrefs.Save();}
        private static void GraphicsInt(string k,int v){Save(k,v);DesktopGraphicsSettings.ApplyIndividualSettings();}
        private RectTransform Row(string title,float height=78)
        {
            var r=Rect(rows,title,0,0,1,1);
            r.gameObject.AddComponent<LayoutElement>().preferredHeight=mobile?height+10:height;
            Label(r,"Label",title,.015f,.06f,.49f,.94f,33,Ink,false,TextAlignmentOptions.Left);
            Image(r,"Divider",0,0,1,.015f,Rule).raycastTarget=false;return r;
        }
        private void Choice(string title,string[] options,int index,Action<int> apply)
        {
            var r=Row(title); int current=Mathf.Clamp(index,0,options.Length-1);
            var label=Label(r,"Value",options[current],.56f,.06f,.88f,.94f,32,Ink);
            void Change(int step){current=(current+step+options.Length)%options.Length;label.text=options[current];apply(current);}
            ActionText(r,"‹",.48f,.035f,.575f,.965f,46,()=>Change(-1)).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            ActionText(r,"›",.875f,.035f,.99f,.965f,46,()=>Change(1)).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
        }
        private void Switch(string title,bool state,Action<bool> apply)
        {
            var r=Row(title);
            var b=ActionText(r,state?"AÇIK":"KAPALI",.55f,.04f,.99f,.96f,32,()=>{});
            var rail=Image(r,"SwitchTrack",.56f,.36f,.65f,.64f,new Color(.25f,.15f,.18f,1));rail.raycastTarget=false;
            var knob=Image(rail.transform,"SwitchKnob",state?.57f:.06f,.12f,state?.94f:.43f,.88f,state?Accent:Muted);knob.raycastTarget=false;
            b.Text.rectTransform.anchorMin=new Vector2(.28f,0);
            b.Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            b.Button.onClick.AddListener(()=>{state=!state; b.Text.text=state?"AÇIK":"KAPALI";knob.rectTransform.anchorMin=new Vector2(state?.57f:.06f,.12f);knob.rectTransform.anchorMax=new Vector2(state?.94f:.43f,.88f);knob.color=state?Accent:Muted;apply(state);});
        }
        private void Range(string title,float min,float max,float val,string format,Action<float> apply)
        {
            var r=Row(title);
            var number=Label(r,"Value",val.ToString(format),.86f,.05f,.99f,.95f,29,Muted);
            SliderControl(r,.50f,.12f,.85f,.88f,min,max,val,v=>{number.text=v.ToString(format);apply(v);});
        }
        private void Command(string title,string command,Action action)
        { var r=Row(title); ActionText(r,command,.5f,.04f,.99f,.96f,32,action).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic}; }
        private void Info(string text)
        {
            var r=Rect(rows,"Help",0,0,1,1);r.gameObject.AddComponent<LayoutElement>().preferredHeight=100;
            var label=Label(r,"Instructions",text,.01f,.04f,.99f,.96f,29,Muted);label.textWrappingMode=TextWrappingModes.Normal;
        }

        private Slider SliderControl(Transform parent,float x0,float y0,float x1,float y1,float min,float max,float initial,Action<float> change)
        {
            var hit=Image(parent,"Slider",x0,y0,x1,y1,new Color(1,1,1,0));
            var slider=hit.gameObject.AddComponent<Slider>(); slider.transition=Selectable.Transition.None;slider.targetGraphic=hit;
            var track=Image(hit.transform,"Track",.04f,.46f,.96f,.54f,new Color(.30f,.24f,.26f,1));track.raycastTarget=false;
            var fill=Image(track.transform,"Fill",0,0,1,1,Accent);fill.raycastTarget=false;slider.fillRect=fill.rectTransform;
            var area=Rect(hit.transform,"HandleArea",.04f,0,.96f,1);
            var handle=Image(area,"Knob",0,.25f,0,.75f,Ink);handle.rectTransform.sizeDelta=new Vector2(16,0);handle.raycastTarget=false;
            slider.handleRect=handle.rectTransform;slider.minValue=min;slider.maxValue=max;slider.SetValueWithoutNotify(Mathf.Clamp(initial,min,max));slider.onValueChanged.AddListener(v=>change(v));return slider;
        }

        private void BuildCalibration()
        {
            calibration=Rect(safe,"GammaCalibration",0,0,1,1);
            Image(calibration,"Black",-1,-1,2,2,Color.black);
            Label(calibration,"Label","ERNEYS STUDIO  /  EKRAN",.12f,.89f,.88f,.96f,24,Muted).characterSpacing=5;
            Label(calibration,"Title","EKRAN KALİBRASYONU",.05f,.75f,.95f,.89f,74,Ink,true);
            Label(calibration,"Instructions","Ortadaki zil zar zor görünene kadar gama değerini ayarlayın.",.07f,.66f,.93f,.75f,34,Ink);
            bellTexture=MakeBell();
            bells=new RawImage[3];
            for(int i=0;i<3;i++)
            {
                float x=.20f+i*.20f;
                var frame=Image(calibration,"BellCard"+i,x,.35f,x+.20f,.64f,new Color(.008f,.008f,.008f,1));frame.raycastTarget=false;
                bells[i]=Raw(frame.transform,"Bell",.18f,.12f,.82f,.93f,bellTexture);bells[i].raycastTarget=false;
                var fitter=bells[i].gameObject.AddComponent<AspectRatioFitter>();fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fitter.aspectRatio=1;
            }
            gammaValue=Label(calibration,"GammaValue","GAMA  1.00",.29f,.25f,.71f,.345f,33,Ink);
            gammaSlider=SliderControl(calibration,.20f,.17f,.80f,.26f,.65f,1.65f,1,UpdateGamma);
            ActionText(calibration,"VARSAYILAN",.15f,.045f,.44f,.14f,33,()=>gammaSlider.value=1).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            ActionText(calibration,"ONAYLA  ›",.55f,.045f,.85f,.14f,35,ConfirmGamma).Button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
        }
        private void UpdateGamma(float value)
        {
            DisplayGamma.Preview(value); gammaValue.text="GAMA  "+value.ToString("0.00");
            for(int i=0;i<bells.Length;i++)
            {float luminance=DisplayGamma.Correct(bellLevels[i]);bells[i].color=new Color(luminance,luminance,luminance,1);}
        }
        private Texture2D MakeBell()
        {
            const int n=160;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1;
                // Tapered bell body, rolled lip, crown and hanging clapper.
                float width=.29f+.24f*Mathf.Pow(Mathf.Clamp01((.28f-v)/.78f),2);
                bool body=v>=-.47f&&v<=.38f&&Mathf.Abs(u)<width;
                bool dome=v>.28f&&Mathf.Pow(u/.30f,2)+Mathf.Pow((v-.28f)/.28f,2)<1;
                bool lip=v>=-.55f&&v<=-.43f&&Mathf.Abs(u)<.59f;
                bool crown=u*u+(v-.63f)*(v-.63f)<.075f*.075f;
                bool clapper=u*u+(v+.64f)*(v+.64f)<.115f*.115f;
                t.SetPixel(x,y,new Color(1,1,1,body||dome||lip||crown||clapper?1:0));
            }
            t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;t.Apply();generated.Add(t);return t;
        }
    }
}
