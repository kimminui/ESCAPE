using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Escape.MovementPrototype
{
    internal enum IntakeOpeningBeat
    {
        Camp,
        Rustle,
        Attack,
        Escape,
        Handoff
    }

    internal sealed class IntakeOpeningCue : Marker, INotification, INotificationOptionProvider
    {
        [SerializeField] private IntakeOpeningBeat beat;

        internal IntakeOpeningBeat Beat => beat;

        PropertyName INotification.id => new(nameof(IntakeOpeningCue));

        NotificationFlags INotificationOptionProvider.flags => NotificationFlags.TriggerOnce;
    }
}
