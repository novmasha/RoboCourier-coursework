using UnityEngine;

public class MinimapFollow : MonoBehaviour
{
    public Transform target;
    public float height = 40f;
    public float orthographicSize = 40f;

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (!target) return;

        if (cam && cam.orthographic)
            cam.orthographicSize = orthographicSize;

        Vector3 pos = target.position;
        pos.y = height;
        transform.position = pos;

        transform.rotation = Quaternion.Euler(90f, target.eulerAngles.y, 0f);
    }
}