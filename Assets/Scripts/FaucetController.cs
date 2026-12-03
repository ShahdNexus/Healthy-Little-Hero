using UnityEngine;
using UnityEngine.UI;

public class FaucetController : MonoBehaviour
{
    [Header("Water")]
    public GameObject waterFlow;

    [Header("Faucet Button")]
    public Button faucetButton;

    [Header("Optional Direct Audio Fallback")]
    public AudioSource faucetAudioSource;
    public AudioClip faucetOnClip;
    public AudioClip waterLoopClip;

    private bool waterIsOn = false;

    void Start()
    {
        if (waterFlow == null || faucetButton == null)
        {
            Debug.LogError("FaucetController: Missing water or button reference!");
            enabled = false;
            return;
        }

        waterFlow.SetActive(false);

        faucetButton.onClick.RemoveListener(TurnOnWater);
        faucetButton.onClick.AddListener(TurnOnWater);
    }

    void TurnOnWater()
    {
        if (waterIsOn)
            return;

        waterIsOn = true;

        if (faucetOnClip != null && faucetAudioSource != null)
        {
            faucetAudioSource.PlayOneShot(faucetOnClip);
        }
        else
        {
            SoundManager.Play("faucet_on");
        }

        waterFlow.SetActive(true);

        if (waterLoopClip != null && faucetAudioSource != null)
        {
            faucetAudioSource.clip = waterLoopClip;
            faucetAudioSource.loop = true;
            faucetAudioSource.Play();
        }
        else
        {
            SoundManager.StartLoop("water");
        }

        Debug.Log("Water is ON!");
    }

    public void TurnOffWaterSound()
    {
        waterIsOn = false;

        if (faucetAudioSource != null && faucetAudioSource.loop)
        {
            faucetAudioSource.Stop();
            faucetAudioSource.clip = null;
            faucetAudioSource.loop = false;
        }

        SoundManager.StopLoop("water");
    }
}