using UnityEngine;
using TMPro;

public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance;

    public TextMeshProUGUI orderTimerText;
    public TextMeshProUGUI batteryText;
    public TextMeshProUGUI creditsText;
    public GameObject planningPanel;
    public TextMeshProUGUI planningText;
    public GameObject orderResultPanel;
    public TextMeshProUGUI orderResultText;
    public GameObject tutorialPanel;
    public TextMeshProUGUI tutorialText;

    bool orderResultVisible;
    int? displayedOrderSeconds;
    int? displayedBatteryPercent;
    public GameObject messagePanel;
    public TextMeshProUGUI messageText;
    public GameObject outOfEnergyPanel;
    public TextMeshProUGUI outOfEnergyText;
    public GameObject garagePanel;
    public TextMeshProUGUI garageInfoText;
    public bool controlsEnabled = true;

    void Awake()
    {
        Instance = this;
        if (messagePanel) messagePanel.SetActive(false);
    }
    void Update()
    {
        if (orderResultVisible && Input.GetKeyDown(KeyCode.Return))
        {
            HideOrderResult();
        }
    }

    public void SetOrderTime(float time)
    {
        if (!orderTimerText) return;
        if (time < 0f)
        {
            displayedOrderSeconds = null;
            if (!string.IsNullOrEmpty(orderTimerText.text))
                orderTimerText.text = "";
            return;
        }

        int seconds = Mathf.CeilToInt(time);
        if (displayedOrderSeconds == seconds) return;

        orderTimerText.text = "Время: " + seconds + " c";
        displayedOrderSeconds = seconds;
    }

    public void SetBattery(float current, float max)
    {
        if (!batteryText) return;
        int percent = Mathf.RoundToInt(current / max * 100f);
        if (displayedBatteryPercent == percent) return;

        batteryText.text = "Батарея: " + percent + "%";
        displayedBatteryPercent = percent;
    }

    public void SetCredits(int value)
    {
        if (!creditsText) return;
        creditsText.text = "Кредиты: " + value;
    }

    public void ShowMessage(string text, float duration)
    {
        if (!messagePanel || !messageText) return;
        messageText.text = text;
        messagePanel.SetActive(true);
        CancelInvoke(nameof(HideMessage));
        Invoke(nameof(HideMessage), duration);
    }

    void HideMessage()
    {
        if (messageText) messageText.text = "";
        if (messagePanel) messagePanel.SetActive(false);
    }
    public void ShowPlanning(DeliveryTaskData task)
    {
        if (!planningPanel) return;

        CancelInvoke(nameof(HideMessage));
        HideMessage();
        planningPanel.SetActive(true);
        UpdateTutorialVisibility();
        if (task == null)
        {
            if (planningText)
                planningText.text = "Доступных заказов больше нет.";
            return;
        }

        if (planningText)
        {
            planningText.text = "Заказ: " + task.title +
                                "\nВремя: " + Mathf.CeilToInt(task.timeLimit) + " c" +
                                "\nE — начать заказ, Esc — закрыть.";
        }
    }

    public void HidePlanning()
    {
        if (planningPanel)
            planningPanel.SetActive(false);

        UpdateTutorialVisibility();
    }

    public void ShowOutOfEnergy(bool isTutorial, int cost)
    {
        if (!outOfEnergyPanel) return;
        outOfEnergyPanel.SetActive(true);
        UpdateTutorialVisibility();
        if (outOfEnergyText)
        {
            if (isTutorial)
                outOfEnergyText.text = "Заряд закончился.\nНажмите кнопку, чтобы вернуться на базу.";
            else
                outOfEnergyText.text = "Заряд закончился.\nВы будете возвращены на базу за " + cost + " кредитов.";
        }
    }
    public void HideOutOfEnergy()
    {
        if (outOfEnergyPanel)
            outOfEnergyPanel.SetActive(false);

        UpdateTutorialVisibility();
    }

    public void ShowGarage(int speedLevel, int capacityLevel, int efficiencyLevel)
    {
        if (!garagePanel) return;
        garagePanel.SetActive(true);
        UpdateTutorialVisibility();
        if (garageInfoText)
        {
            garageInfoText.text =
                "Уровень скорости: " + speedLevel +
                "\n\nУровень батареи: " + capacityLevel +
                "\n\nЭффективность: " + efficiencyLevel +
                "\n\nКредиты: " + (DeliveryManager.Instance != null ? DeliveryManager.Instance.GetTotalCredits() : 0);
        }
    }

    public void HideGarage()
    {
        if (garagePanel) garagePanel.SetActive(false);

        UpdateTutorialVisibility();
    }
    public void ShowOrderResult(OrderRatingResult rating, int totalCredits)
    {
        if (!orderResultPanel) return;
        CancelInvoke(nameof(HideMessage));
        HideMessage();
        orderResultPanel.SetActive(true);
        orderResultVisible = true;
        UpdateTutorialVisibility();

        if (orderResultText != null && rating != null)
        {
            orderResultText.text =
                "Заказ выполнен\n\n" +
                "Ранг: " + rating.rank +
                "\nВремя: " + Mathf.CeilToInt(rating.timeUsed) + " / " + Mathf.CeilToInt(rating.timeLimit) + " сек." +
                "\nСтолкновений: " + rating.collisions +
                "\nБазовая награда: " + rating.baseReward +
                "\nИтоговая награда: " + rating.finalReward +
                "\n\nВсего кредитов: " + totalCredits +
                "\n\nНажмите Enter, чтобы продолжить";
        }
    }

    public void HideOrderResult()
    {
        if (!orderResultPanel) return;
        orderResultPanel.SetActive(false);
        orderResultVisible = false;
        UpdateTutorialVisibility();
    }
    public void ShowTutorialText(string text)
    {
        if (!tutorialPanel || !tutorialText) return;
        tutorialText.text = text;
        UpdateTutorialVisibility();
    }

    void UpdateTutorialVisibility()
    {
        if (!tutorialPanel || !tutorialText)
            return;

        bool modalOpen = IsOpen(planningPanel) || IsOpen(orderResultPanel) ||
                         IsOpen(outOfEnergyPanel) || IsOpen(garagePanel);
        tutorialPanel.SetActive(!modalOpen && !string.IsNullOrEmpty(tutorialText.text));
    }

    static bool IsOpen(GameObject panel) => panel != null && panel.activeSelf;
}
