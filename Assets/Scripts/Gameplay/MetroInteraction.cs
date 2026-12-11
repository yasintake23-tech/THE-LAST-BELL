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
                or MetroAction.SelectService or MetroAction.SelectStorage or MetroAction.SelectMainCenter;

        public string GetInteractionPrompt() => prompt;
        public bool CanInteract() => metro != null && metro.isActiveAndEnabled && contact == null && !metro.Busy;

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
            if (contact == null) return;
            if (action is MetroAction.PickUpCable or MetroAction.ConnectCable)
            {
                closeCamera = interactor.GetComponent<Player.CameraModeController>();
                closeCamera?.SetCloseContactCamera(true);
            }
            StartCoroutine(Execute());
        }

        private IEnumerator Execute()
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
            contact?.End();
            contact = null;
            closeCamera?.SetCloseContactCamera(false);
            closeCamera = null;
        }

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
