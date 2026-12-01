using UnityEngine;

public class MovimientoAmbiente : MonoBehaviour
{
    public bool giroContinuo;
    public float velocidad = 18f;
    public float amplitud = 4f;
    public bool usarCurvaParametrica = false;

    private Quaternion inicial;
    private float fase;

    void Awake() { inicial = transform.localRotation; fase = transform.position.x * 0.37f + transform.position.z * 0.19f; }

    void Update()
    {
        if (giroContinuo)
        {
            if (usarCurvaParametrica)
            {
                float t = Time.time * velocidad * Mathf.Deg2Rad;

                // Ecuaciones parametricas de un circulo.
                float x = Mathf.Cos(t);
                float y = Mathf.Sin(t);

                float angulo = Mathf.Atan2(y, x) * Mathf.Rad2Deg;

                transform.localRotation = inicial * Quaternion.Euler(0f, 0f, angulo);
            }
            else
            {
                transform.Rotate(Vector3.forward, velocidad * Time.deltaTime, Space.Self);
            }
        }
        else
        {
            transform.localRotation = inicial * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.2f + fase) * amplitud);
        }
    }
}
