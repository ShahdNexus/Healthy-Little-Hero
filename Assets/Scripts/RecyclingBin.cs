using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    [Header("Bin Type (e.g. Plastic, Paper, Glass)")]
    public string binCategory;

    [HideInInspector] public RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }
}