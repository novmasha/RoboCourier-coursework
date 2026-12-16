using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlanningPanelController : MonoBehaviour
{
    [Header("UI")]
    public GameObject panelRoot;
    public Image planningImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI infoText;
    public TextMeshProUGUI hintText;

    [Header("City map")]
    [SerializeField] bool showDeliveryMarker;
    [SerializeField] Vector2 mapMinWorldXZ;
    [SerializeField] Vector2 mapMaxWorldXZ;

    // One request per path. Completed requests also retain the loaded sprite.
    readonly Dictionary<string, ResourceRequest> previewRequests = new();
    DeliveryManager deliveryManager;
    Coroutine pendingPreview;
    RectTransform deliveryMarker;

    void Awake()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    void Start()
    {
        deliveryManager = DeliveryManager.Instance;
        if (deliveryManager != null)
            deliveryManager.PlannedTaskPreviewChanged += ShowPreview;
    }

    void OnDestroy()
    {
        if (deliveryManager != null)
            deliveryManager.PlannedTaskPreviewChanged -= ShowPreview;
    }

    void ShowPreview(DeliveryTaskData task)
    {
        if (pendingPreview != null)
        {
            StopCoroutine(pendingPreview);
            pendingPreview = null;
        }

        SetPreviewSprite(null, null);
        if (task == null || panelRoot == null)
            return;

        panelRoot.SetActive(true);
        if (titleText != null)
            titleText.text = task.title;

        if (infoText != null)
        {
            string title = titleText == null ? "Заказ: " + task.title + "\n" : "";
            string controls = hintText == null ? "\nE — начать заказ, Esc — закрыть." : "";
            infoText.text = title +
                "Лимит времени: " + Mathf.CeilToInt(task.timeLimit) + " сек.\n" +
                "Базовая награда: " + task.reward + " кредитов" + controls;
        }

        if (hintText != null)
            hintText.text = "Нажмите E, чтобы начать заказ\nНажмите Esc, чтобы закрыть карту";

        if (planningImage == null)
            return;

        if (string.IsNullOrEmpty(task.planningImageResource))
        {
            SetPreviewSprite(task.planningImage, task.deliveryPoint);
            return;
        }

        if (!previewRequests.TryGetValue(task.planningImageResource, out var request))
        {
            request = Resources.LoadAsync<Sprite>(task.planningImageResource);
            previewRequests.Add(task.planningImageResource, request);
        }

        if (request.isDone)
            SetPreviewSprite(request.asset as Sprite, task.deliveryPoint);
        else
            pendingPreview = StartCoroutine(ApplyLoadedPreview(request, task.deliveryPoint));
    }

    IEnumerator ApplyLoadedPreview(ResourceRequest request, Transform destination)
    {
        yield return request;
        pendingPreview = null;
        SetPreviewSprite(request.asset as Sprite, destination);
    }

    void SetPreviewSprite(Sprite preview, Transform destination)
    {
        if (deliveryMarker != null)
            deliveryMarker.gameObject.SetActive(false);

        if (planningImage == null)
            return;

        planningImage.sprite = preview;
        planningImage.enabled = preview != null;
        if (showDeliveryMarker && preview != null && destination != null)
            ShowDeliveryMarker(destination.position);
    }

    void ShowDeliveryMarker(Vector3 worldPosition)
    {
        if (worldPosition.x < mapMinWorldXZ.x || worldPosition.x > mapMaxWorldXZ.x ||
            worldPosition.z < mapMinWorldXZ.y || worldPosition.z > mapMaxWorldXZ.y)
            return;

        if (deliveryMarker == null)
        {
            var marker = new GameObject("Delivery Marker", typeof(RectTransform), typeof(Image));
            var markerImage = marker.GetComponent<Image>();
            markerImage.color = new Color32(255, 215, 72, 255);
            markerImage.raycastTarget = false;
            deliveryMarker = markerImage.rectTransform;
            deliveryMarker.SetParent(planningImage.rectTransform, false);
            deliveryMarker.sizeDelta = new Vector2(11f, 11f);
            deliveryMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // The serialized bounds describe the XZ extent of the fixed city diagram.
        var position = new Vector2(
            Mathf.InverseLerp(mapMinWorldXZ.x, mapMaxWorldXZ.x, worldPosition.x),
            Mathf.InverseLerp(mapMinWorldXZ.y, mapMaxWorldXZ.y, worldPosition.z));
        deliveryMarker.anchorMin = position;
        deliveryMarker.anchorMax = position;
        deliveryMarker.anchoredPosition = Vector2.zero;
        deliveryMarker.gameObject.SetActive(true);
    }
}
