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
            var animation = interactor.GetComponentInChildren<Player.ProtagonistAnimationController>(true);
            if (animation != null && animation.IsHoldingFestek)
            {
                interactor.ShowStatusMessage("Ellerini kullanmak için Feştek’i cebine koy.");
                return;
            }
            contact = PhysicalContact.TryBegin(interactor.gameObject, GetComponent<InteractionTarget>(), this);
            if (contact == null)
            {
                // The cable is mandatory: a contact sequence that cannot start must not
                // remove the pickup. The fallback still checks reach, stage and line of sight.
                if (action == MetroAction.PickUpCable && metro.TryFallbackPickup(interactor)) return;
                interactor.ShowStatusMessage("Etkileşim için hedefe yaklaş ve önünü açık tut.");
                return;
            }
            if (action is MetroAction.PickUpCable or MetroAction.ConnectCable)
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
                if (action==MetroAction.ConnectCable && contact.Phase==PhysicalContactPhase.Reach)
                    metro.SetCableSeating(true);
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
            if (action==MetroAction.ConnectCable) metro.SetCableSeating(false);
            contact?.End();
            contact = null;
            // A failed contact sequence still collects the cable when the player is close and
            // has a clear view of it. The animation never decides whether this item is taken.
            if (failed && action == MetroAction.PickUpCable && metro.TryFallbackPickup(interactor)) failed = false;
            if (failed)
                interactor?.ShowStatusMessage(action switch
                {
                    MetroAction.ReleaseBarrierLock => "Çarkın önünde durup yeniden dene.",
                    MetroAction.ConnectCable => "Fiş oturmadı. Yuvaya yaklaş ve yeniden dene.",
                    MetroAction.PickUpCable => "Fişe biraz daha yaklaş ve yeniden dene.",
                    _ => "Etkileşim tamamlanamadı. Yeniden dene."
                });
            closeCamera?.SetCloseContactCamera(false);
            closeCamera = null;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (action==MetroAction.ConnectCable && metro!=null) metro.SetCableSeating(false);
            contact?.End();
            contact = null;
            closeCamera?.SetCloseContactCamera(false);
            closeCamera = null;
        }
    }
}
