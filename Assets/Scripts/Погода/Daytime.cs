using UnityEngine;

[ExecuteInEditMode]
public class Daytime : MonoBehaviour
{
    [SerializeField] Gradient directionallight;
    [SerializeField] Gradient ambientlight;
    [SerializeField, Range(1, 3600)] float timeDaySeconds = 60;
    [SerializeField, Range(0f, 1f)] float timeProgress;
    [SerializeField] Light dirlight;
    Vector3 defaultangles;
    void Start()
    {
        defaultangles = dirlight.transform.localEulerAngles;
    }
    void Update()
    {
        if (Application.isPlaying)
        {
            timeProgress += Time.deltaTime / timeDaySeconds;
        }
        if (timeProgress > 1f)
        {
            timeProgress = 0f;
        }
        dirlight.color = directionallight.Evaluate(timeProgress);
        RenderSettings.ambientLight = ambientlight.Evaluate(timeProgress);

        dirlight.transform.localEulerAngles = new Vector3(x: 360f * timeProgress - 90, y: defaultangles.x, defaultangles.z);
    }
}
