using UnityEngine;

/// <summary>Animates the decorative ducks and their wakes on the pond.</summary>
public sealed class FarmPondDucks : MonoBehaviour
{
    [SerializeField] private Renderer waterSurface;
    [SerializeField] private Transform[] ducks = System.Array.Empty<Transform>();

    private const int WakeCount = 4;
    private const float InitialAngle = -0.72f;
    private const float SwimSpeed = 0.16f;
    private const float Spacing = 0.43f;

    private static readonly int DuckWakes = Shader.PropertyToID("_DuckWakes");
    private readonly Vector4[] wakes = new Vector4[WakeCount];
    private MaterialPropertyBlock waterProperties;
    private float startTime;

    private void Awake()
    {
        waterProperties = new MaterialPropertyBlock();
        startTime = Time.time;
    }

    private void Update()
    {
        float elapsed = Time.time - startTime;
        for (int i = 0; i < ducks.Length; i++)
        {
            Transform duck = ducks[i];
            if (duck == null)
            {
                if (i < wakes.Length)
                    wakes[i] = Vector4.zero;
                continue;
            }

            float angle = InitialAngle + elapsed * SwimSpeed - i * Spacing;
            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            float radiusX = 2.0f + 0.085f * i;
            float radiusZ = 1.25f + 0.045f * i;
            float bob = elapsed * 3.4f + i * 1.5f;

            Vector3 position = new Vector3(radiusX * cos, Mathf.Sin(bob) * 0.017f, radiusZ * sin);
            Vector3 tangent = new Vector3(-radiusX * sin, 0f, radiusZ * cos);
            Quaternion tilt = Quaternion.Euler(Mathf.Sin(bob) * 3f, 0f, Mathf.Cos(bob) * 3f);
            duck.SetLocalPositionAndRotation(position, Quaternion.LookRotation(tangent) * tilt);

            if (i < wakes.Length)
            {
                Vector3 worldDirection = transform.TransformDirection(tangent.normalized);
                Vector3 worldPosition = duck.position;
                wakes[i] = new Vector4(worldPosition.x, worldPosition.z, worldDirection.x, worldDirection.z);
            }
        }

        ApplyWakes();
    }

    private void OnDisable()
    {
        if (waterProperties == null)
            return;

        System.Array.Clear(wakes, 0, wakes.Length);
        ApplyWakes();
    }

    private void ApplyWakes()
    {
        if (waterSurface == null)
            return;

        waterSurface.GetPropertyBlock(waterProperties);
        waterProperties.SetVectorArray(DuckWakes, wakes);
        waterSurface.SetPropertyBlock(waterProperties);
    }
}
