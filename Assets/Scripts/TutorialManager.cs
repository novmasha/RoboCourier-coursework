using UnityEngine;
using UnityEngine.SceneManagement;

public enum TutorialStep
{
    Move,
    Turbo,
    TakeOrder,
    DeliverOrder,
    Finish
}

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance;

    public TutorialStep currentStep = TutorialStep.Move;
    public float minMoveDistance = 5f;
    public string mainSceneName = "City_Main";

    RobotController robot;
    Vector3 startPos;
    bool movedEnough;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        robot = FindObjectOfType<RobotController>();
        if (robot)
            startPos = robot.transform.position;

        ShowCurrentStepText();
    }

    void Update()
    {
        if (!robot)
            robot = FindObjectOfType<RobotController>();

        switch (currentStep)
        {
            case TutorialStep.Move:
                if (robot)
                {
                    float dist = Vector3.Distance(startPos, robot.transform.position);
                    if (dist >= minMoveDistance)
                    {
                        movedEnough = true;
                        NextStep();
                    }
                }
                break;

            case TutorialStep.Turbo:
                if (Input.GetKey(KeyCode.LeftShift) && Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.1f)
                {
                    NextStep();
                }
                break;

            case TutorialStep.TakeOrder:
                if (DeliveryManager.Instance != null && DeliveryManager.Instance.HasActiveOrder())
                    NextStep();
                break;

            case TutorialStep.DeliverOrder:
                if (DeliveryManager.Instance != null && DeliveryManager.Instance.IsLastOrderCompleted())
                    NextStep();
                break;

            case TutorialStep.Finish:
                // Автоматический переход в main сцену через 2 сек. после показа текста
                // или по Enter, как хочешь:
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    SceneManager.LoadScene(mainSceneName);
                }
                break;
        }
    }

    void NextStep()
    {
        currentStep++;
        ShowCurrentStepText();
    }

    void ShowCurrentStepText()
    {
        if (HUDManager.Instance == null) return;

        string text = "";

        switch (currentStep)
        {
            case TutorialStep.Move:
                text = "Движение\n\nW/S – вперёд/назад, A/D – поворот.\nПроедьте немного по площадке.";
                break;
            case TutorialStep.Turbo:
                text = "Ускорение\n\nЗажмите Left Shift во время движения, чтобы включить турбо.";
                break;
            case TutorialStep.TakeOrder:
                text = "Взять заказ\n\nЗаедьте на базу и нажмите E, чтобы открыть карту и начать первый заказ.";
                break;
            case TutorialStep.DeliverOrder:
                text = "Доставка\n\nДоезжайте до точки и въезжайте в зону доставки, чтобы завершить заказ. Остерегайтесь машин!";
                break;
            case TutorialStep.Finish:
                text = "Отлично!\n\nПервый заказ выполнен.\nНажмите Enter, чтобы перейти в город.";
                break;
        }

        HUDManager.Instance.ShowTutorialText(text);
    }
}