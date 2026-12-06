using System;
using UnityEngine;

public class LiveEventRouter : MonoBehaviour
{
    public event Action<LiveEvent> OnEvent;

    public void Publish(LiveEvent liveEvent)
    {
        if (liveEvent == null)
            return;

        Debug.Log(
            $"LIVE EVENT → " +
            $"PLATFORM={liveEvent.Platform} | " +
            $"TYPE={liveEvent.Type} | " +
            $"USER=@{liveEvent.Username}"
        );

        OnEvent?.Invoke(liveEvent);
    }
}