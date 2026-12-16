using UnityEngine;

public class BaseTerminalTrigger : MonoBehaviour
{
    public RobotController robot;

    bool playerInside;
    bool planningOpen;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = true;
            if (HUDManager.Instance && !planningOpen)
                HUDManager.Instance.ShowMessage("Нажмите E, чтобы посмотреть заказ", 4f);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInside = false;
            if (planningOpen)
                ClosePlanning(false);
        }
    }

    void Update()
    {
        if (planningOpen)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartPlannedTask();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePlanning(false);
            }
            return;
        }

        if (!playerInside) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        OpenPlanning();
    }

    void OpenPlanning()
    {
        if (DeliveryManager.Instance == null) return;

        var task = DeliveryManager.Instance.GetPlannedTask();
        if (HUDManager.Instance)
            HUDManager.Instance.ShowPlanning(task);

        if (robot)
            robot.controlsEnabled = false;

        planningOpen = true;
        if (task != null)
            DeliveryManager.Instance.PreviewPlannedTask(task);
    }

    void StartPlannedTask()
    {
        if (DeliveryManager.Instance != null)
            DeliveryManager.Instance.AcceptNextTask();

        ClosePlanning(true);
    }

    void ClosePlanning(bool startedTask)
    {
        if (HUDManager.Instance)
            HUDManager.Instance.HidePlanning();

        if (robot)
            robot.controlsEnabled = true;

        planningOpen = false;

        if (DeliveryManager.Instance != null)
            DeliveryManager.Instance.ClosePlannedTaskPreview(startedTask);
    }
}