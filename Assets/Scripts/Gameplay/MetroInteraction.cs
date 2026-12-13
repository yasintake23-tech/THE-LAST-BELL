using System.Collections;
using TheLastBell.Interaction;
using UnityEngine;

namespace TheLastBell.Gameplay
{
    public enum MetroAction
    {
        OpenControlRoom, UseControl, OpenEnergyRoom, PickUpCable, ConnectCable, OpenDistributionRoom,
        OpenFusePanel, TakeSpareFuse, WithdrawFuse, InsertFuse, LightingSwitch, SecuritySwitch, LineSwitch,
        RemoveAccessPanel, OpenService, InspectCamera, OperateBarrier, ReleaseBarrierLock, OpenRouteRoom,
        SelectService, SelectStorage, SelectMainCenter, EnableFirstTerminal, CollectModule, InstallModule,
        EnableSecondTerminal
    }

    [RequireComponent(typeof(InteractionTarget))]
    public sealed class MetroInteraction : MonoBehaviour, IInteractable
    {
        [SerializeField] private MetroExpansion metro;
        [SerializeField] private MetroAction action;
        [SerializeField] private string prompt;
        private PhysicalContact contact;
        private Player.CameraModeController closeCamera;

        public void Configure(MetroExpansion owner, MetroAction kind, string text)
        {
            metro = owner;
            action = kind;
            prompt = text;
        }

        public bool UsesDirect => action is MetroAction.OpenControlRoom or MetroAction.OpenEnergyRoom or MetroAction.OpenDistributionRoom
                or MetroAction.OpenRouteRoom or MetroAction.OpenService or MetroAction.UseControl or MetroAction.OperateBarrier
                or MetroAction.SelectService or MetroAction.SelectStorage or MetroAction.SelectMainCenter
                or MetroAction.InspectCamera or MetroAction.LightingSwitch
                or MetroAction.SecuritySwitch or MetroAction.LineSwitch or MetroAction.EnableFirstTerminal
                or MetroAction.EnableSecondTerminal or MetroAction.TakeSpareFuse or MetroAction.CollectModule
                or MetroAction.InsertFuse or MetroAction.InstallModule or MetroAction.WithdrawFuse
                or MetroAction.OpenFusePanel;

        public string GetInteractionPrompt() => prompt;
        public bool CanInteract() => metro != null && metro.isActiveAndEnabled && contact == null && !metro.Busy && metro.Available(action);

        public void Interact(PlayerInteractor interactor)
        {
            if (!metro.Available(action))
            {
                interactor.ShowStatusMessage(metro.Unavailable(action));
                return;
            }
            if (UsesDirect)
            {
                metro.TryUseDirect(action,interactor);
                return;
            }
            var target = GetComponent<InteractionTarget>();
            if (action == MetroAction.ConnectCable)
            {
                // A carried connector already owns the left hand. The right-hand
                // Feştek presentation cannot invalidate a legitimate socket action.
                metro.TrySeatCable(interactor, target);
                return;
            }
            var animation = interactor.GetComponentInChildren<Player.ProtagonistAnimationController>(true);
            if (animation != null && animation.IsHoldingFestek)
            {
                interactor.ShowStatusMessage("Ellerini kullanmak için Feştek’i cebine koy.");
                return;
            }
            contact = PhysicalContact.TryBegin(interactor.gameObject, target, this);
            if (contact == null)
            {
                if (TryFallback(interactor, target)) return;
                interactor.ShowStatusMessage("Etkileşim için hedefe yaklaş ve önünü açık tut.");
                return;
            }
            if (action == MetroAction.PickUpCable)
            {
                closeCamera = interactor.GetComponent<Player.CameraModeController>();
                closeCamera?.SetCloseContactCamera(true);
            }
            StartCoroutine(Execute(interactor));
        }

        private IEnumerator Execute(PlayerInteractor interactor)
        {
            while (!contact.Ready && !contact.Failed)
            {
                contact.Step(Time.deltaTime);
                yield return null;
            }
            if (!contact.Failed)
            {
                contact.BeginExecution();
                yield return metro.Execute(action, contact);
                contact.Recover();
                for (float elapsed = 0f; elapsed < .23f; elapsed += Time.deltaTime)
                {
                    contact.Step(Time.deltaTime);
                    yield return null;
                }
            }
            bool failed = contact != null && contact.Failed;
            contact?.End();
            contact = null;
            // Mandatory props use their authored mechanism when the avatar's planned
            // hand contact couldn't start, provided the player can actually reach them.
            if (failed && TryFallback(interactor, GetComponent<InteractionTarget>())) failed = false;
            if (failed)
                interactor?.ShowStatusMessage(action switch
                {
                    MetroAction.ReleaseBarrierLock => "Çarkın önünde durup yeniden dene.",
                    MetroAction.PickUpCable => "Fişe biraz daha yaklaş ve yeniden dene.",
                    _ => "Etkileşim tamamlanamadı. Yeniden dene."
                });
            closeCamera?.SetCloseContactCamera(false);
            closeCamera = null;
        }

        private bool TryFallback(PlayerInteractor interactor, InteractionTarget target) => action switch
        {
            MetroAction.PickUpCable => metro.TryFallbackPickup(interactor),
            MetroAction.RemoveAccessPanel => metro.TryFallbackPanel(interactor, target),
            MetroAction.ReleaseBarrierLock => metro.TryFallbackWheel(interactor, target),
            _ => false
        };

        private void OnDisable()
        {
            StopAllCoroutines();
            contact?.End();
            contact = null;
            closeCamera?.SetCloseContactCamera(false);
            closeCamera = null;
        }
    }
}
