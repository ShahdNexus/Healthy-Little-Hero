using UnityEngine;

// Plays a looping sound while this GameObject is active, stops it when hidden.
public class LoopSoundWhileActive : MonoBehaviour
{
    public string clipName;

    void OnEnable()
    {
        if (!string.IsNullOrEmpty(clipName))
            SoundManager.StartLoop(clipName);
    }

    void OnDisable()
    {
        if (!string.IsNullOrEmpty(clipName))
            SoundManager.StopLoop(clipName);
    }
}
