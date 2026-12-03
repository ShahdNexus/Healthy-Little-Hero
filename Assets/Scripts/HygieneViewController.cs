
using UnityEngine;
using System.Collections;

public class HygieneViewController : MonoBehaviour
{
    [Header("Game Views")]
    public GameObject bathroomView;
    public GameObject sinkZoomPanel;

    void Start()
    {
        bathroomView.SetActive(true);
        sinkZoomPanel.SetActive(false);

        StartCoroutine(ShowSinkAfterDelay());
    }

    IEnumerator ShowSinkAfterDelay()
    {
        yield return new WaitForSeconds(2f);

        SoundManager.Play("whoosh");

        bathroomView.SetActive(false);
        sinkZoomPanel.SetActive(true);
    }
}
