using TheLastBell.Gameplay;
using TheLastBell.Cinematics;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Interaction
{
    public sealed partial class HattesTerminal
    {
        private enum MatenPage { Menu, System, Information, Password }
        private static readonly string[] MatenOptions = { "Sistem Bilgisi", "Maten Bilgisi", "Maten Aktifleştirme" };
        private static readonly string[] Keypad = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "Sil", "0", "Onayla", "Geri" };
        private static readonly Color MatenGreen = new(.57f, .89f, .65f);
        private static readonly Color MatenInk = new(.085f, .16f, .13f, .95f);
        [SerializeField] private MatenLighting matenLighting;
        [SerializeField] private MatenFirstContact firstContact;
        private readonly MatenActivation maten = new();
        private MatenPage matenPage;
        private int matenSelection;
        private bool matenDisplayed, matenExitPending, matenRejected;
        private string matenDigits = "";
        private Text matenSlots, matenPercent;
        private Image[] matenChoices;
        private Image matenFill;
        private int displayedPercent;
        public void ConfigureMaten(MatenLighting lighting, MatenFirstContact contact)
        {
            matenLighting = lighting;
            firstContact = contact;
        }

        private bool IsMaten => !IsMetroTerminal && !IsUpgrade && MatenActivation.Available;

        private void UpdateMatenObjective()
        {
            if (player == null || !FacilityLift.ReceptionEnteredThisSession || nextRoute == null ||
                (firstContact != null && firstContact.OwnsObjective)) return;
            Vector3 local = nextRoute.transform.InverseTransformPoint(player.position);
            if (!MatenActivation.Available && Mathf.Abs(local.x) < 13.85f && local.z > .2f && local.z < 25.95f &&
                local.y > -.25f && local.y < 3f)
            {
                HattesProgress.Commit(MatenActivation.Reception);
                ShowMaten();
            }
            string task = !MatenActivation.Available ? "Resepsiyona dön." :
                HattesProgress.Has(MatenActivation.Lighting) ? "Tesisi keşfet." : "Resepsiyondaki bilgisayarı incele.";
            if (lastObjective == task) return;
            lastObjective = task;
            objectives?.SetFinaleObjective(task);
        }

        private void RefreshMatenState()
        {
            maten.Restore(MatenActivation.SavedPhase);
            matenPage = MatenPage.Menu;
            matenSelection = 0;
            matenDigits = "";
            matenRejected = matenExitPending = false;
        }

        private void ShowMaten()
        {
            matenDisplayed = true;
            ClearArena();
            headline.text = "HARPUT YERALTI TESİSİ  /  MATEN";
            status.color = MatenGreen;
            status.text = "";
            matenChoices = null;
            if (maten.Current != MatenActivation.Phase.Ready && matenPage == MatenPage.Password)
            {
                DrawMatenActivation();
                return;
            }
            switch (matenPage)
            {
                case MatenPage.Menu:
                    matenChoices = new Image[3];
                    for (int i = 0; i < MatenOptions.Length; i++)
                    {
                        int index = i;
                        float y = .68f - i * .29f;
                        matenChoices[i] = Button(arena, MatenOptions[i], new(.11f,y), new(.89f,y+.24f), () => SelectMaten(index));
                    }
                    PaintSelection();
                    break;
                case MatenPage.System:
                    ReadMaten("SİSTEM BİLGİSİ", "Kurum: Eğitim Bakım Merkezi\nÜye öğrenci sayısı: 650\nÜye görevli sayısı: 300\nSon aktifleştirme: 4 yıl 8 ay 2 gün 8 saat");
                    break;
                case MatenPage.Information:
                    ReadMaten("MATEN BİLGİSİ", "Sürüm: v7.4.6\n\nBilgilendirme:\nMaten, teknolojimizi daha iyi kullanmak ve öğrencilerimize daha çok yardımcı olmak için yapılan y.a.e.z. çalışmasıdır.");
                    break;
                case MatenPage.Password:
                    DrawKeypad();
                    break;
            }
        }

        private void ReadMaten(string title, string body)
        {
            headline.text = title;
            var info = Label(arena, body, new(.04f,.22f), new(.96f,1f), 29);
            info.alignment = TextAnchor.MiddleLeft;
            Button(arena, "Geri", new(.34f,0f), new(.66f,.19f), ReturnMatenMenu);
        }

        private void SelectMaten(int index)
        {
            if (controls == null) return;
            matenPage = (MatenPage)(index + 1);
            matenSelection = 0;
            SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Confirm, .42f);
            ShowMaten();
        }

        private void ReturnMatenMenu()
        {
            if (controls == null) return;
            matenPage = MatenPage.Menu;
            matenSelection = 0;
            ShowMaten();
        }

        private void DrawKeypad()
        {
            headline.text = "MATEN AKTİFLEŞTİRME";
            var instruction = Label(arena, "4 haneli doğrulama şifresini giriniz.", new(.02f,.75f), new(.51f,.99f), 27);
            instruction.alignment = TextAnchor.MiddleLeft;
            matenSlots = Label(arena, "", new(.03f,.49f), new(.49f,.74f), 43);
            var note = Label(arena, "Sistem şifreyi insan olduğunuzu doğrulamak için her an yeniden oluşturur.",
                new(.02f,.20f), new(.50f,.46f), 21);
            note.alignment = TextAnchor.MiddleLeft;
            matenChoices = new Image[Keypad.Length];
            for (int i = 0; i < Keypad.Length - 1; i++)
            {
                int key = i;
                int column = i % 3, row = i / 3;
                Vector2 at = new(.54f + column * .153f, .785f - row * .206f);
                matenChoices[i] = Button(arena, Keypad[i], at, at + new Vector2(.139f,.172f), () => PressMatenKey(key));
            }
            matenChoices[Keypad.Length - 1] = Button(arena, "Geri", new(.02f,0f), new(.33f,.17f), ReturnMatenMenu);
            UpdateMatenDigits();
            PaintSelection();
        }

        private void UpdateMatenDigits()
        {
            string slots = matenDigits.PadRight(4, '_');
            matenSlots.text = $"{slots[0]}    {slots[1]}    {slots[2]}    {slots[3]}";
            status.text = matenRejected ? "DOĞRULAMA BAŞARISIZ" : "";
            status.color = matenRejected ? new Color(.98f,.42f,.34f) : MatenGreen;
        }

        private void PressMatenKey(int key)
        {
            if (controls == null || maten.Current != MatenActivation.Phase.Ready) return;
            if (key == 12) { ReturnMatenMenu(); return; }
            if (key == 11)
            {
                if (!MatenActivation.IsCorrect(matenDigits))
                {
                    matenDigits = "";
                    matenRejected = true;
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Reject);
                    UpdateMatenDigits();
                    return;
                }
                maten.Restore(MatenActivation.Phase.Loading);
                MatenActivation.Save(maten.Current);
                SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Connect);
                ShowMaten();
                return;
            }
            matenRejected = false;
            if (key == 9 && matenDigits.Length > 0) matenDigits = matenDigits[..^1];
            else if (key != 9 && matenDigits.Length < 4) matenDigits += Keypad[key];
            SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Select, .33f);
            UpdateMatenDigits();
        }

        private void PaintSelection()
        {
            for (int i = 0; i < matenChoices.Length; i++)
            {
                var graphic = matenChoices[i];
                graphic.GetComponent<Button>().targetGraphic = null;
                graphic.color = Color.white;
                graphic.CrossFadeColor(i == matenSelection ? new Color(.22f,.42f,.29f) : MatenInk,
                    .12f, true, true);
            }
        }

        private void NavigateMaten(int direction)
        {
            if (matenChoices == null) return;
            matenSelection = (matenSelection + direction + matenChoices.Length) % matenChoices.Length;
            PaintSelection();
            SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Select, .38f);
        }

        private void ConfirmMaten()
        {
            if (matenPage == MatenPage.Menu) SelectMaten(matenSelection);
            else if (matenPage != MatenPage.Password) ReturnMatenMenu();
            else if (maten.Current == MatenActivation.Phase.Ready) PressMatenKey(matenSelection);
            else if (maten.Current == MatenActivation.Phase.Complete) ReturnMatenMenu();
        }

        private void DrawMatenActivation()
        {
            headline.text = "MATEN AKTİFLEŞTİRİLİYOR...";
            status.text = maten.Current switch
            {
                MatenActivation.Phase.Locked => "HATA!\nSİSTEM KİLİTLENDİ",
                MatenActivation.Phase.Corrected => "KİLİTLEME MANÜEL OLARAK DÜZELTİLDİ",
                _ => ""
            };
            bool locked = maten.Current == MatenActivation.Phase.Locked;
            if (locked) { headline.text = "HATA!"; status.text = "SİSTEM KİLİTLENDİ"; }
            else if (maten.Current == MatenActivation.Phase.Complete) headline.text = "MATEN AKTİFLEŞTİRİLDİ";
            status.color = locked ? new Color(.98f,.42f,.34f) : MatenGreen;
            matenPercent = Label(arena, "", new(.19f,.39f), new(.81f,.86f), 79);
            var track = Rect(arena, new(.12f,.22f), new(.88f,.32f), "MATEN ilerleme");
            track.gameObject.AddComponent<Image>().color = MatenInk;
            matenFill = Rect(track, Vector2.zero, Vector2.one, "Dolum").gameObject.AddComponent<Image>();
            matenFill.color = status.color;
            if (maten.Current == MatenActivation.Phase.Complete)
                Button(arena, "Geri", new(.36f,0f), new(.64f,.16f), ReturnMatenMenu);
            displayedPercent = -1;
            PaintMatenProgress();
        }

        private void PaintMatenProgress()
        {
            if (matenPercent == null || matenFill == null) return;
            int percent = maten.Percentage;
            if (percent != displayedPercent)
            {
                displayedPercent = percent;
                matenPercent.text = $"%{percent}";
            }
            matenFill.rectTransform.anchorMax = new Vector2(maten.Progress / 100f, 1f);
        }

        private void TickMaten()
        {
            if (maten.Current == MatenActivation.Phase.Ready || maten.Current == MatenActivation.Phase.Complete) return;
            int previous = maten.Percentage;
            if (maten.Tick(Time.deltaTime))
            {
                MatenActivation.Save(maten.Current);
                if (matenPage == MatenPage.Password) ShowMaten();
                if (maten.Current == MatenActivation.Phase.Locked)
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Reject, .72f);
                else if (maten.Current == MatenActivation.Phase.Complete)
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Complete);
                else if (maten.Current == MatenActivation.Phase.Resuming)
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Connect, .4f);
            }
            else
            {
                if (matenPage == MatenPage.Password) PaintMatenProgress();
                if (previous / 10 != maten.Percentage / 10)
                    SecurityTerminalAudio.Play(audioSource, SecurityTerminalAudio.Cue.Scan, .22f);
            }
        }
    }
}
