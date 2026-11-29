using TheLastBell.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.UI
{
    public static class ReportTutorial
    {
        public static bool Pending => !HattesProgress.Has(HattesProgress.Tutorial) &&
            PlayerPrefs.GetInt("CollectedDocument." + CollectedDocument.ReceptionId) == 1;

        public static void Highlight(Button button, bool visible)
        {
            if (button == null) return;
            var outline = button.GetComponent<Outline>();
            if (outline == null && visible)
            {
                outline = button.gameObject.AddComponent<Outline>();
                outline.effectDistance = new Vector2(2.5f, 2.5f);
                outline.effectColor = new Color(.97f,.73f,.39f,.8f);
            }
            if (outline != null) outline.enabled = visible;
        }
    }
}
