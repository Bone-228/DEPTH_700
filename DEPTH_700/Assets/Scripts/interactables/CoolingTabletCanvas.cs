using UnityEngine;
using UnityEngine.UI;

// Attach to the existing World Space Canvas on the diagnostic tablet.
[RequireComponent(typeof(Canvas))]
public sealed class CoolingTabletCanvas : MonoBehaviour
{
    [SerializeField] private Slider offsetSlider;
    [SerializeField] private Button confirmButton;
    [SerializeField] private TabletWaveGraphic referenceWave;
    [SerializeField] private TabletWaveGraphic moduleWave;
    [SerializeField] private Text matchText;
    [SerializeField] private Text temperatureText;

    private Camera viewCamera;
    private bool dragging;

    public void Initialize(Camera camera)
    {
        viewCamera = camera;
        GetComponent<Canvas>().worldCamera = camera;
        if (offsetSlider != null)
            offsetSlider.normalizedValue = 0.5f;
    }

    public void Refresh(CoolingFailure cooling)
    {
        if (offsetSlider == null || viewCamera == null)
            return;

        RectTransform sliderRect = (RectTransform)offsetSlider.transform;
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(
                sliderRect, Input.mousePosition, viewCamera))
            dragging = true;

        if (!Input.GetMouseButton(0))
            dragging = false;

        if (dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                sliderRect, Input.mousePosition, viewCamera, out Vector2 local))
        {
            Rect rect = sliderRect.rect;
            if (rect.width > 0f)
                offsetSlider.normalizedValue = Mathf.InverseLerp(rect.xMin, rect.xMax, local.x);
        }

        float offset = offsetSlider.normalizedValue;
        float difference = Mathf.Abs(offset - cooling.ReferenceOffset);
        bool matched = difference <= cooling.MatchTolerance;
        if (referenceWave != null) referenceWave.SetPhase(cooling.ReferenceOffset);
        if (moduleWave != null) moduleWave.SetPhase(offset);
        if (matchText != null) matchText.text = $"{Mathf.RoundToInt((1f - difference) * 100f)}%";
        if (temperatureText != null) temperatureText.text = $"{Mathf.RoundToInt(cooling.Temperature * 100f)}%";

        if (confirmButton != null)
        {
            confirmButton.interactable = matched;
            RectTransform buttonRect = (RectTransform)confirmButton.transform;
            if (matched && Input.GetMouseButtonDown(0) &&
                RectTransformUtility.RectangleContainsScreenPoint(buttonRect, Input.mousePosition, viewCamera))
                cooling.RequestCalibration(offset);
        }
    }
}

