using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float rotationSpeed = 30f;
    public float rotationRadius = 3f;

    [Header("Intensity Settings")]
    public float minIntensity = 0.5f;
    public float maxIntensity = 1.5f;
    public float pulseSpeed = 2f;

    private Light2D myLight;
    private Vector3 centerPosition;
    private float angle = 0f;

    void Start()
    {
        myLight = GetComponent<Light2D>();
        centerPosition = transform.position;
    }

    void Update()
    {
        // Rotate in circle
        angle += rotationSpeed * Time.deltaTime;
        float x = centerPosition.x + Mathf.Cos(angle * Mathf.Deg2Rad) * rotationRadius;
        float y = centerPosition.y + Mathf.Sin(angle * Mathf.Deg2Rad) * rotationRadius;
        transform.position = new Vector3(x, y, centerPosition.z);

        // Pulse intensity
        if (myLight != null)
        {
            myLight.intensity = Mathf.Lerp(
                minIntensity,
                maxIntensity,
                (Mathf.Sin(Time.time * pulseSpeed) + 1) / 2
            );
        }
    }
}