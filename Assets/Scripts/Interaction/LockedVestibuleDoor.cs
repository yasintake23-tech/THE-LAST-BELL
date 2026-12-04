using UnityEngine;

namespace TheLastBell.Interaction
{
    public sealed class LockedVestibuleDoor : MonoBehaviour, IInteractable
    {
        public string GetInteractionPrompt() => "[E] - Kapıyı dene";

        public bool CanInteract() => isActiveAndEnabled;

        public void Interact(PlayerInteractor interactor) => interactor?.ShowStatusMessage("Kilitli");
    }
}
