using TheLastBell.Cinematics;
using UnityEngine;

namespace TheLastBell.Interaction
{
    [DisallowMultipleComponent]
    public sealed class ClassroomLocker : MonoBehaviour, IInteractable
    {
        [SerializeField] private ClassroomChase chase;
        [SerializeField] private Transform inside, hinge, entry;

        public void Configure(Transform view, Transform door, Transform approach)
        {
            inside = view;
            hinge = door;
            entry = approach;
        }

        public void Bind(ClassroomChase director) => chase = director;

        public bool CanInteract() => chase != null && entry != null && chase.CanUseLocker(entry);
        public string GetInteractionPrompt() => "SAKLAN";

        public void Interact(PlayerInteractor player)
        {
            if (player != null && CanInteract()) chase.UseLocker(inside, hinge, entry);
        }
    }
}
