using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Cinematics
{
    public sealed class AcademyArrivalPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private AcademyArrivalDirector director;
        public void Configure(AcademyArrivalDirector owner) => director=owner;
        public string GetInteractionPrompt() => "[E] Kabloları bağla";
        public bool CanInteract() => director!=null && director.CanUsePanel;
        public void Interact(PlayerInteractor actor) => director?.FocusPanel(actor);
    }
}
