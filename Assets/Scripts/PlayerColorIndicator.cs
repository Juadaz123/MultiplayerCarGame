using UnityEngine;
using UnityEngine.UI;

public class PlayerColorIndicator : MonoBehaviour
{
    [SerializeField] private Image indicatorImage;

    public void SetPlayerRole(bool isHost)
    {
        if (indicatorImage == null)
            return;

        indicatorImage.color = isHost
            ? Color.blue
            : Color.red;
    }
}
