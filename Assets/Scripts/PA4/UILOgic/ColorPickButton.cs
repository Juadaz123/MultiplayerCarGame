using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InfoGamerHubAssets
{
    public class ColorPickButton : MonoBehaviour
    {
        public UnityEvent<Color> ColorPickerEvent;

        [SerializeField] private Texture2D colorChart;
        [SerializeField] private GameObject chart;
        [SerializeField] private RectTransform cursor;
        [SerializeField] private Image button;
        [SerializeField] private Image cursorColor;

       public void PickColor(BaseEventData data)
{
    PointerEventData pointer = data as PointerEventData;
    if (pointer == null) return;

    RectTransform chartRect = chart.GetComponent<RectTransform>();

    // Convierte la posición del puntero al espacio local del ColorChart
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            chartRect,
            pointer.position,
            pointer.pressEventCamera,
            out Vector2 localPoint))
    {
        return;
    }

    cursor.localPosition = localPoint;

    // Normaliza las coordenadas de [-100, 100] a [0, 1]
    float normX = Mathf.InverseLerp(chartRect.rect.xMin, chartRect.rect.xMax, localPoint.x);
    float normY = Mathf.InverseLerp(chartRect.rect.yMin, chartRect.rect.yMax, localPoint.y);

    int x = Mathf.Clamp(Mathf.FloorToInt(normX * colorChart.width), 0, colorChart.width - 1);
    int y = Mathf.Clamp(Mathf.FloorToInt(normY * colorChart.height), 0, colorChart.height - 1);

    Color pickedColor = colorChart.GetPixel(x, y);

    // Evita seleccionar las esquinas transparentes fuera del círculo
    if (pickedColor.a < 0.1f) return;

    Debug.Log($"Color seleccionado: {pickedColor}");

    if (button != null) button.color = pickedColor;
    if (cursorColor != null) cursorColor.color = pickedColor;

    ColorPickerEvent?.Invoke(pickedColor);
}
    }
}