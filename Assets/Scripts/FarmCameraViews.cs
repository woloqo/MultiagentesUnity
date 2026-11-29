using UnityEngine;
using System.Collections.Generic;

public class FarmCameraViews : MonoBehaviour
{
    public Vector3 fieldCenter = new Vector3(7f, 0f, 7f);
    public float overheadHeight = 24f;
    public float overheadSize = 9f;
    public Vector3 cabOffset = new Vector3(-2.5f, 1.5f, 0f);
    public float cabFieldOfView = 60f;
    public float orbitalFieldOfView = 43f;

    private enum View{ 
        Orbital, Panoramica, Tractor1, Tractor2, Tractor3
    }
    private View view = View.Orbital;
    private Camera cameraComponent;
    private CamaraOrbital orbital;
    private FarmSimulationBridge bridge;

    private Vector3 orbitalPosition;
    private Quaternion orbitalRotation;
    private float orbitalFov;

    private bool mostrarVistas = true;
    private bool stylesReady;
    // Estilos de la interfaz
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle selectedButtonStyle;
    private GUIStyle secondaryStyle;
    private readonly List<Texture2D> textures = new List<Texture2D>();

    private void Awake()
    {
        cameraComponent = GetComponent<Camera>();
        orbital = GetComponent<CamaraOrbital>();
        bridge = FindAnyObjectByType<FarmSimulationBridge>();
        orbitalPosition = transform.position;
        orbitalRotation = transform.rotation;
        orbitalFov = orbitalFieldOfView;
        cameraComponent.fieldOfView = orbitalFov;
    }

    private void LateUpdate()
    {
        if (view == View.Orbital) return;
        if (view == View.Panoramica)
        {
            transform.position = fieldCenter + Vector3.up * overheadHeight;
            transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return;
        }
        if (bridge == null) bridge = FindAnyObjectByType<FarmSimulationBridge>();
        if (bridge == null) return;
        Transform tractor = view == View.Tractor1 ? bridge.tractor1 : view == View.Tractor2 ? bridge.tractor2 : bridge.tractor3;
        if (tractor == null) return;
        transform.position = tractor.position + tractor.rotation * cabOffset;
        Vector3 target = tractor.position + tractor.right * 0.7f + Vector3.up * 0.35f;
        transform.rotation = Quaternion.LookRotation(target - transform.position, Vector3.up);
    }

    private void Select(View selected)
    {
        view = selected;
        if (orbital != null) orbital.enabled = selected == View.Orbital;
        cameraComponent.orthographic = selected == View.Panoramica;
        if (selected == View.Panoramica) cameraComponent.orthographicSize = overheadSize;
        else cameraComponent.fieldOfView = selected == View.Orbital ? orbitalFov : cabFieldOfView;
        if (selected == View.Orbital)
        {
            transform.position = orbitalPosition;
            transform.rotation = orbitalRotation;
        }
    }

    private void OnGUI()
    {
        EnsureStyles();
        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.7f, 1f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        const float width = 190f;
        const float height = 190f;
        const float y = 12f;

        float x = Mathf.Max(8f, Screen.width / scale - width - 12f);
        if (!mostrarVistas)
        {
            if(GUI.Button(new Rect(x, y, width, 32f), "Mostrar vistas", buttonStyle)) mostrarVistas = true;
        }
        else
        {
            // Panel principal
            GUI.Box(new Rect(x, y, width, height), GUIContent.none, panelStyle);
            // Título
            GUI.Label(new Rect(x + 12f, y + 4f, 140f, 28f), "Cámaras", titleStyle);
            // Ocultar panel
            if (GUI.Button(new Rect(x + 156f, y + 4f, 25f, 24f), "X", buttonStyle)) mostrarVistas = false;
            // Cámara orbital
            DrawViewButton(new Rect(x + 10f, y + 33f, 170f, 28f), "Orbital", View.Orbital);
            // Cámara panorámica
            DrawViewButton(new Rect(x + 10f, y + 66f, 170f, 28f), "Panorámica", View.Panoramica);
            // Cámaras de los tractores
            DrawViewButton(new Rect(x + 10f, y + 99f, 53f, 28f), "T1", View.Tractor1);
            DrawViewButton(new Rect(x + 68f, y + 99f, 53f, 28f), "T2", View.Tractor2);
            DrawViewButton(new Rect(x + 126f, y + 99f, 53f, 28f), "T3",View.Tractor3);
            // Vista actual
            GUI.Label(new Rect(x + 10f, y + 140f, 170f, 25f), "Actual: " + GetViewName(), secondaryStyle);
        }

        GUI.matrix = previousMatrix;
    }
    private void DrawViewButton(Rect rect, string label, View targetView)
    {
        GUIStyle style = view == targetView ? selectedButtonStyle : buttonStyle;
        if (GUI.Button(rect, label, style)) Select(targetView);
    }

    private string GetViewName()
    {
        switch (view)
        {
            case View.Orbital:      return "Orbital";
            case View.Panoramica:   return "Panorámica";
            case View.Tractor1:     return "Tractor 1";
            case View.Tractor2:     return "Tractor 2";
            case View.Tractor3:     return "Tractor 3";
            default:                return view.ToString();
        }
    }

    private void EnsureStyles()
    {
        if (stylesReady) return;

        // Panel negro semitransparente
        panelStyle = new GUIStyle(GUI.skin.box)
        {
            border = new RectOffset(0, 0, 0, 0),
            padding = new RectOffset(10, 10, 10, 10)
        };

        Texture2D panelTexture = MakeTexture(
            new Color(0f, 0f, 0f, 0.65f));

        panelStyle.normal.background = panelTexture;
        panelStyle.hover.background = panelTexture;
        panelStyle.active.background = panelTexture;
        panelStyle.focused.background = panelTexture;

        panelStyle.onNormal.background = panelTexture;
        panelStyle.onHover.background = panelTexture;
        panelStyle.onActive.background = panelTexture;
        panelStyle.onFocused.background = panelTexture;

        // Título
        titleStyle = CreateLabelStyle(15, FontStyle.Bold, Color.white);
        // Texto secundario
        secondaryStyle = CreateLabelStyle(13, FontStyle.Normal, new Color(1f, 1f, 1f, 0.65f));
        // Botones normales
        buttonStyle = CreateButtonStyle(new Color(1f, 1f, 1f, 0.12f), new Color(1f, 1f, 1f, 0.25f), new Color(1f, 1f, 1f, 0.35f), Color.white);
        // Botón de la cámara seleccionada
        selectedButtonStyle = CreateButtonStyle(new Color(1f, 1f, 1f, 0.90f), new Color(1f, 1f, 1f, 1.00f), new Color(1f, 1f, 1f, 0.75f), Color.black);
        stylesReady = true;
    }

    private GUIStyle CreateLabelStyle(int fontSize, FontStyle fontStyle, Color color)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = fontStyle,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true
        };

        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;

        return style;
    }

    private GUIStyle CreateButtonStyle(Color normalColor, Color hoverColor, Color activeColor, Color textColor)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset(8, 8, 5, 5),
            border = new RectOffset(0, 0, 0, 0)
        };

        Texture2D normalTexture = MakeTexture(normalColor);
        Texture2D hoverTexture = MakeTexture(hoverColor);
        Texture2D activeTexture = MakeTexture(activeColor);

        // Estado normal
        style.normal.background = normalTexture;
        style.normal.textColor = textColor;

        // Cursor encima
        style.hover.background = hoverTexture;
        style.hover.textColor = textColor;

        // Botón presionado
        style.active.background = activeTexture;
        style.active.textColor = textColor;

        // Botón enfocado
        style.focused.background = hoverTexture;
        style.focused.textColor = textColor;

        // Estados alternativos
        style.onNormal.background = normalTexture;
        style.onHover.background = hoverTexture;
        style.onActive.background = activeTexture;
        style.onFocused.background = hoverTexture;

        style.onNormal.textColor = textColor;
        style.onHover.textColor = textColor;
        style.onActive.textColor = textColor;
        style.onFocused.textColor = textColor;

        return style;
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        texture.SetPixel(0, 0, color);
        texture.Apply();
        textures.Add(texture);

        return texture;
    }

    private void OnDestroy()
    {
        foreach (Texture2D texture in textures)
        {
            if (texture != null) Destroy(texture);
        }
        textures.Clear();
    }
}
