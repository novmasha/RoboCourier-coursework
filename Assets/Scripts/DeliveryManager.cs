using System;
using UnityEngine;

[System.Serializable]
public class DeliveryTaskData
{
    public string taskId;
    public string title;
    public float timeLimit;
    public int reward;
    public Transform deliveryPoint;
    public GameObject markerObject;
    public Sprite planningImage;
    public string planningImageResource;
}

public class DeliveryManager : MonoBehaviour
{
    public static DeliveryManager Instance;
    public event Action<DeliveryTaskData> PlannedTaskPreviewChanged;

    public DeliveryTaskData[] tasks;
    public Transform basePoint;
    public RobotController robot;
    public bool isTutorialShift;
    public OrderRatingSystem ratingSystem;

    float currentTime;
    int currentTaskIndex = -1;
    int totalCredits;
    bool orderActive;
    bool lastTaskSuccess;
    int currentOrderCollisions;

    void Awake()
    {
        Instance = this;
        orderActive = false;
        lastTaskSuccess = false;
    }

    void Start()
    {
        if (HUDManager.Instance)
        {
            if (UpgradeManager.Instance != null)
                UpgradeManager.Instance.LoadCredits();

            HUDManager.Instance.SetCredits(totalCredits);
            HUDManager.Instance.SetOrderTime(-1f);
        }

        UpdateMarkers(null);
    }

    void Update()
    {
        if (orderActive)
        {
            currentTime -= Time.deltaTime;

            if (HUDManager.Instance)
                HUDManager.Instance.SetOrderTime(currentTime);

            if (currentTime <= 0f)
            {
                orderActive = false;
                lastTaskSuccess = false;

                if (HUDManager.Instance)
                    HUDManager.Instance.ShowMessage("Время вышло! Вернитесь на базу и нажмите E, чтобы попробовать ещё раз.", 3f);

                if (AudioManager.Instance)
                    AudioManager.Instance.PlayFail();
            }
        }
    }

    public DeliveryTaskData GetPlannedTask()
    {
        int nextIndex;

        if (currentTaskIndex == -1)
            nextIndex = 0;
        else if (lastTaskSuccess)
            nextIndex = currentTaskIndex + 1;
        else
            nextIndex = currentTaskIndex;

        if (nextIndex < 0 || nextIndex >= tasks.Length)
            return null;

        return tasks[nextIndex];
    }

    public void PreviewPlannedTask(DeliveryTaskData task)
    {
        UpdateMarkers(task);
        PlannedTaskPreviewChanged?.Invoke(task);
    }

    public void ClosePlannedTaskPreview(bool startedTask)
    {
        if (!startedTask && !orderActive)
            UpdateMarkers(null);

        PlannedTaskPreviewChanged?.Invoke(null);
    }

    public void AcceptNextTask()
    {
        if (orderActive) return;

        int nextIndex;

        if (currentTaskIndex == -1)
            nextIndex = 0;
        else if (lastTaskSuccess)
            nextIndex = currentTaskIndex + 1;
        else
            nextIndex = currentTaskIndex;

        if (nextIndex < 0 || nextIndex >= tasks.Length)
        {
            if (HUDManager.Instance)
            {
                HUDManager.Instance.ShowMessage("Смена завершена", 3f);
                HUDManager.Instance.SetOrderTime(-1f);
            }
            orderActive = false;
            return;
        }

        currentTaskIndex = nextIndex;
        lastTaskSuccess = false;
        currentOrderCollisions = 0;

        DeliveryTaskData task = tasks[currentTaskIndex];
        currentTime = task.timeLimit;
        orderActive = true;

        if (HUDManager.Instance)
            HUDManager.Instance.ShowMessage("Заказ начат: " + task.title, 2f);

        UpdateMarkers(task);
    }

    public void CompleteCurrentTask()
    {
        if (!orderActive) return;

        orderActive = false;
        lastTaskSuccess = true;

        DeliveryTaskData task = tasks[currentTaskIndex];

        float timeUsed = task.timeLimit - currentTime;
        if (timeUsed < 0f) timeUsed = 0f;

        OrderRatingResult rating = null;

        if (ratingSystem != null)
        {
            rating = ratingSystem.Evaluate(task.timeLimit, timeUsed, currentOrderCollisions, task.reward);
            totalCredits += rating.finalReward;
        }
        else
        {
            totalCredits += task.reward;
        }

        if (HUDManager.Instance)
        {
            HUDManager.Instance.SetCredits(totalCredits);

            if (rating != null)
                HUDManager.Instance.ShowOrderResult(rating, totalCredits);
            else
                HUDManager.Instance.ShowMessage("Заказ выполнен! +" + task.reward + " кредитов", 2f);

            HUDManager.Instance.SetOrderTime(-1f);
        }

        if (AudioManager.Instance)
            AudioManager.Instance.PlaySuccess();

        UpdateMarkers(null);
    }

    public bool IsCurrentDeliveryPoint(Transform point)
    {
        if (!orderActive) return false;
        if (currentTaskIndex < 0 || currentTaskIndex >= tasks.Length) return false;
        return tasks[currentTaskIndex].deliveryPoint == point;
    }

    public void UpdateMarkers(DeliveryTaskData activeTask)
    {
        if (tasks == null) return;

        foreach (var t in tasks)
        {
            if (t == null || t.markerObject == null) continue;
            bool enable = activeTask != null && t == activeTask;
            t.markerObject.SetActive(enable);
        }
    }

    public void RegisterCollision()
    {
        if (orderActive)
            currentOrderCollisions++;
    }

    public void SetTotalCredits(int value)
    {
        totalCredits = Mathf.Max(0, value);
        if (HUDManager.Instance)
            HUDManager.Instance.SetCredits(totalCredits);
    }

    public int GetTotalCredits()
    {
        return totalCredits;
    }
    public bool HasActiveOrder()
    {
        return orderActive;
    }

    public bool IsLastOrderCompleted()
    {
        return !orderActive && currentTaskIndex >= 0 && currentTaskIndex == tasks.Length - 1 && lastTaskSuccess;
    }
}