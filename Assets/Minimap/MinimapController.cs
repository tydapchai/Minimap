using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum MinimapMode
{
    Mini,
    Fullscreen
}

public class MinimapController : MonoBehaviour
{
    public static MinimapController Instance;

    [Header("Map Reference")]
    [SerializeField] Renderer mapRenderer;

    [Header("Fullscreen Settings")]
    [SerializeField] Vector2 fullScreenDimensions = new Vector2(1000, 1000);

    [Header("Zoom Settings")]
    [SerializeField] float zoomSpeed = 0.1f;
    [SerializeField] float maxZoom = 10f;
    [SerializeField] float minZoom = 1f;

    [Header("UI")]
    [SerializeField] RectTransform scrollViewRectTransform;
    [SerializeField] RectTransform contentRectTransform;

    [Header("Icon")]
    [SerializeField] MinimapIcon minimapIconPrefab;

    private Bounds mapBounds;

    private MinimapMode currentMiniMapMode = MinimapMode.Mini;
    private MinimapIcon followIcon;

    private Vector2 scrollViewDefaultSize;
    private Vector2 scrollViewDefaultPosition;

    Dictionary<MinimapWorldObject, MinimapIcon> miniMapWorldObjectsLookup =
        new Dictionary<MinimapWorldObject, MinimapIcon>();

    private Vector2 halfVector2 = new Vector2(0.5f, 0.5f);

    void Awake()
    {
        Instance = this;

        scrollViewDefaultSize = scrollViewRectTransform.sizeDelta;
        scrollViewDefaultPosition = scrollViewRectTransform.anchoredPosition;
    }

    void Start()
    {
        if (mapRenderer != null)
            mapBounds = mapRenderer.bounds;
        else
            Debug.LogError("Map Renderer not assigned in MinimapController!");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            SetMinimapMode(currentMiniMapMode == MinimapMode.Mini
                ? MinimapMode.Fullscreen
                : MinimapMode.Mini);
        }

        float zoom = Input.GetAxis("Mouse ScrollWheel");
        ZoomMap(zoom);

        UpdateMiniMapIcons();
        CenterMapOnIcon();
    }

    public void RegisterMinimapWorldObject(MinimapWorldObject miniMapWorldObject, bool followObject = false)
    {
        var minimapIcon = Instantiate(minimapIconPrefab);
        minimapIcon.transform.SetParent(contentRectTransform, false);

        minimapIcon.Image.sprite = miniMapWorldObject.MinimapIcon;

        miniMapWorldObjectsLookup[miniMapWorldObject] = minimapIcon;

        if (followObject)
            followIcon = minimapIcon;
    }

    public void RemoveMinimapWorldObject(MinimapWorldObject minimapWorldObject)
    {
        if (miniMapWorldObjectsLookup.TryGetValue(minimapWorldObject, out MinimapIcon icon))
        {
            miniMapWorldObjectsLookup.Remove(minimapWorldObject);
            Destroy(icon.gameObject);
        }
    }

    public void SetMinimapMode(MinimapMode mode)
    {
        const float defaultScaleWhenFullScreen = 1.3f;

        if (mode == currentMiniMapMode)
            return;

        switch (mode)
        {
            case MinimapMode.Mini:

                scrollViewRectTransform.sizeDelta = scrollViewDefaultSize;
                scrollViewRectTransform.anchorMin = Vector2.one;
                scrollViewRectTransform.anchorMax = Vector2.one;
                scrollViewRectTransform.pivot = Vector2.one;
                scrollViewRectTransform.anchoredPosition = scrollViewDefaultPosition;

                currentMiniMapMode = MinimapMode.Mini;
                break;

            case MinimapMode.Fullscreen:

                scrollViewRectTransform.sizeDelta = fullScreenDimensions;
                scrollViewRectTransform.anchorMin = halfVector2;
                scrollViewRectTransform.anchorMax = halfVector2;
                scrollViewRectTransform.pivot = halfVector2;
                scrollViewRectTransform.anchoredPosition = Vector2.zero;

                contentRectTransform.localScale = Vector3.one * defaultScaleWhenFullScreen;

                currentMiniMapMode = MinimapMode.Fullscreen;
                break;
        }
    }

    void ZoomMap(float zoom)
    {
        if (zoom == 0)
            return;

        float currentMapScale = contentRectTransform.localScale.x;

        float zoomAmount = (zoom > 0 ? zoomSpeed : -zoomSpeed) * currentMapScale;

        float newScale = currentMapScale + zoomAmount;

        float clampedScale = Mathf.Clamp(newScale, minZoom, maxZoom);

        contentRectTransform.localScale = Vector3.one * clampedScale;
    }

    void CenterMapOnIcon()
    {
        if (followIcon != null)
        {
            float mapScale = contentRectTransform.localScale.x;

            contentRectTransform.anchoredPosition =
                (-followIcon.RectTransform.anchoredPosition * mapScale);
        }
    }

    void UpdateMiniMapIcons()
    {
        float iconScale = 1 / contentRectTransform.localScale.x;

        foreach (var kvp in miniMapWorldObjectsLookup)
        {
            var miniMapWorldObject = kvp.Key;
            var miniMapIcon = kvp.Value;

            Vector2 mapPosition =
                WorldPositionToMapPosition(miniMapWorldObject.transform.position);

            miniMapIcon.RectTransform.anchoredPosition = mapPosition;

            var rotation = miniMapWorldObject.transform.rotation.eulerAngles;

            miniMapIcon.IconRectTransform.localRotation =
                Quaternion.AngleAxis(-rotation.y, Vector3.forward);

            miniMapIcon.IconRectTransform.localScale = Vector3.one * iconScale;
        }
    }

    Vector2 WorldPositionToMapPosition(Vector3 worldPos)
    {
        float normalizedX = Mathf.InverseLerp(mapBounds.min.x, mapBounds.max.x, worldPos.x);
        float normalizedZ = Mathf.InverseLerp(mapBounds.min.z, mapBounds.max.z, worldPos.z);

        float mapWidth = contentRectTransform.rect.width;
        float mapHeight = contentRectTransform.rect.height;

        float x = (normalizedX * mapWidth) - mapWidth * 0.5f;
        float y = (normalizedZ * mapHeight) - mapHeight * 0.5f;

        return new Vector2(x, y);
    }
}