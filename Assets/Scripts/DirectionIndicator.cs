using UnityEngine;
using UnityEngine.UI;

public class DirectionIndicator : MonoBehaviour
{
    [SerializeField] private Image arrowImage;

    public void SetActive(bool active)
    {
        if (arrowImage == null)
            return;

        arrowImage.color = active
            ? Color.gray
            : Color.white;
    }
}
