using UnityEngine;
using TheLastBell.Player;

namespace TheLastBell.Interaction
{
    // A dock can authorize a mechanism or serve as a connection point without changing the item.
    public sealed class FestekDockEndpoint : MonoBehaviour
    {
        [SerializeField] private FestekSocketInteractable socket;
        [SerializeField] private SecurityAccessDoor door;
        [SerializeField] private AudioSource speaker;
        [SerializeField] private string insertPrompt;
        [SerializeField] private bool hattesLatch;
        [SerializeField] private bool retainDevice;
        public void RetainDeviceForUpgrade() => retainDevice = true;
        public bool RetainsDevice => retainDevice;
        public void ConfirmContact() => SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Connect);
        public bool OpensOnInsertion => hattesLatch;
        public void ConfigureHattesLatch() => hattesLatch = true;
        public event System.Action<FestekItem> OnAuthorized;
        public FestekSocketInteractable Socket => socket;
        public FestekItem Item => socket != null ? socket.SeatedFestek : null;
        public string InsertPrompt => insertPrompt;
        public bool IsConnected => socket != null && socket.IsActivated && socket.SeatedFestek != null;

        public void Configure(FestekSocketInteractable body, AudioSource source, string prompt, SecurityAccessDoor access = null)
        {
            socket = body;
            door = access;
            speaker = source;
            insertPrompt = prompt;
            body.ConfigureDock(this);
        }

        private System.Predicate<FestekItem> acceptanceRule;
        private string rejectionMessage;

        public void InstallAcceptanceRule(System.Predicate<FestekItem> rule, string message = null)
        {
            acceptanceRule = rule;
            rejectionMessage = message;
        }

        public bool Accepts(FestekItem item) => item != null && (!hattesLatch || TheLastBell.Gameplay.HattesProgress.CanAccessHattes(item)) &&
            (door == null || door.Accepts(item)) && (acceptanceRule == null || acceptanceRule(item));

        public void Connected(FestekItem item)
        {
            if (!hattesLatch) ConfirmContact();
            if (door != null) door.Authorize(item);
            OnAuthorized?.Invoke(item);
        }

        public void Reject(PlayerInteractor interactor)
        {
            SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Reject);
            interactor.ShowStatusMessage(rejectionMessage ?? (door != null && door.NarrativeLocked ? "Kapı kilitli." : "Yetersiz güvenlik seviyesi."));
        }

        public void Disconnected() => SecurityTerminalAudio.Play(speaker, SecurityTerminalAudio.Cue.Select);
    }
}
