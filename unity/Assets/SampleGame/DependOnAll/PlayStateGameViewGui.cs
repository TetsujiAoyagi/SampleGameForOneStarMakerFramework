#nullable enable

#if UNITY_EDITOR
using System;
using UnityEngine;

namespace SampleGame.DependOnAll
{
    internal sealed class PlayStateGameViewGui : MonoBehaviour
    {
        internal Action<EventType>? Draw { get; set; }

        private void OnGUI() => Draw?.Invoke(Event.current.type);
    }
}
#endif
