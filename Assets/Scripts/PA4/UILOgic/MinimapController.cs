using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapController : MonoBehaviour
{
    [SerializeField] private Collider2D mapBoundsCollider;
    [SerializeField] private RectTransform minimapRect;
    [SerializeField] private Image dotPrefab;

    private readonly Dictionary<PlayerColor, Image> playerDots = new Dictionary<PlayerColor, Image>();
    private readonly List<PlayerColor> toRemove = new List<PlayerColor>();

    private void Awake()
    {
        if (minimapRect == null)
        {
            minimapRect = GetComponent<RectTransform>();
        }
    }

    private void LateUpdate()
    {
        if (mapBoundsCollider == null || dotPrefab == null) return;

        SyncDots();
        UpdateDotPositions();
    }

    private void SyncDots()
    {
        toRemove.Clear();
        foreach (var kvp in playerDots)
        {
            if (kvp.Key == null || !PlayerColor.ActivePlayers.Contains(kvp.Key))
            {
                if (kvp.Value != null) Destroy(kvp.Value.gameObject);
                toRemove.Add(kvp.Key);
            }
        }

        foreach (PlayerColor key in toRemove)
        {
            playerDots.Remove(key);
        }

        foreach (PlayerColor player in PlayerColor.ActivePlayers)
        {
            if (player == null || playerDots.ContainsKey(player)) continue;

            Image dot = Instantiate(dotPrefab, minimapRect);
            dot.gameObject.SetActive(true);

            RectTransform dotRect = dot.rectTransform;
            dotRect.anchorMin = Vector2.zero;
            dotRect.anchorMax = Vector2.zero;
            dotRect.pivot = new Vector2(0.5f, 0.5f);

            playerDots.Add(player, dot);
        }
    }

    private void UpdateDotPositions()
    {
        Bounds bounds = mapBoundsCollider.bounds;
        float width = minimapRect.rect.width;
        float height = minimapRect.rect.height;

        foreach (var kvp in playerDots)
        {
            PlayerColor player = kvp.Key;
            Image dot = kvp.Value;

            Vector3 pos = player.transform.position;
            float normX = Mathf.InverseLerp(bounds.min.x, bounds.max.x, pos.x);
            float normY = Mathf.InverseLerp(bounds.min.y, bounds.max.y, pos.y);

            dot.rectTransform.anchoredPosition = new Vector2(normX * width, normY * height);
            dot.color = player.CurrentColor;
        }
    }
}