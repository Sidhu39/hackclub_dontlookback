using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class UIButtonEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float scaleMultiplier = 1.1f;
    public float scaleSpeed = 8f;
    public float colorSpeed = 8f;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private TextMeshProUGUI buttonText;
    private Color originalTextColor;
    private Color targetTextColor;

    void Start()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;

        buttonText = GetComponentInChildren<TextMeshProUGUI>();
        originalTextColor = buttonText.color;
        targetTextColor = originalTextColor;
    }

    void Update()
    {
        // Smooth scale
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.deltaTime * scaleSpeed
        );

        // Smooth color fade
        buttonText.color = Color.Lerp(
            buttonText.color,
            targetTextColor,
            Time.deltaTime * colorSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * scaleMultiplier;
        targetTextColor = Color.white;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
        targetTextColor = originalTextColor;
    }
}