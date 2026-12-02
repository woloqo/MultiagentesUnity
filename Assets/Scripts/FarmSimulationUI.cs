using UnityEngine;
/// <summary>
/// Runtime configuration and monitoring UI for the Python-controlled farm.
/// Configuration and restart requests go through the Python HTTP bridge. This
/// component never creates simulation state locally.
/// </summary>
[RequireComponent(typeof(FarmSimulationBridge))]
public class FarmSimulationUI : MonoBehaviour
{
    private const float MinTicksPerSecond = 0.25f;
    private const float MaxTicksPerSecond = 5f;
    [SerializeField] private FarmDayNightLighting dayNightLighting;
    private FarmSimulationBridge bridge;
    private bool showingConfiguration = true;
    private bool randomInitialPositions;
    private bool stylesReady;
    private bool mostrarMetricas = true;
    private GUIStyle sliderStyle;
    private GUIStyle sliderThumbStyle;
    private GUIStyle panelStyle;
    private GUIStyle cardStyle;
    private GUIStyle titleStyle;
    private GUIStyle headingStyle;
    private GUIStyle bodyStyle;
    private GUIStyle secondaryStyle;
    private GUIStyle valueStyle;
    private GUIStyle selectedButtonStyle;
    private GUIStyle buttonStyle;
    private GUIStyle primaryButtonStyle;
    private Texture2D coverageTrack;
    private Texture2D coverageFill;
    private const float MinDensity = 0f;
    private const float MaxDensity = 0.30f;

    private float density = 0.10f;
    private void Awake()
    {
        bridge = GetComponent<FarmSimulationBridge>();
        if (bridge != null)
            bridge.SetExternalUIActive(true);
    }
    private void OnDestroy()
    {
        if (bridge != null)
            bridge.SetExternalUIActive(false);
    }
    private void OnGUI()
    {
        if (bridge == null)
            bridge = GetComponent<FarmSimulationBridge>();
        if (bridge == null)
            return;
        EnsureStyles();
        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = Mathf.Clamp(
            Mathf.Min(Screen.width / 1280f, Screen.height / 720f),
            0.65f,
            1.35f);
        // The dashboard can shrink to fit smaller Game windows.
        if (showingConfiguration && dayNightLighting != null)
        {
            scale = Mathf.Min(scale, Screen.height / 588f, Screen.width / 420f);
        }
        if (!showingConfiguration && bridge.CurrentSnapshot != null)
        {
            scale = Mathf.Min(scale, 0.9f);
            scale = Mathf.Min(scale, (Screen.width - 12f) / 530f);
            scale = Mathf.Min(scale, (Screen.height - 12f) / 690f);
            scale = Mathf.Max(0.25f, scale);
        }
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        if (showingConfiguration)
        DrawConfiguration(Screen.width / scale, Screen.height / scale);
        else if (bridge.CurrentSnapshot == null)
        DrawConnecting(Screen.width / scale, Screen.height / scale);
        else if (mostrarMetricas)
        DrawDashboard();
        else
        DrawShowDashboard();
        GUI.matrix = previousMatrix;
    }
    private void DrawConfiguration(float screenWidth, float screenHeight)
    {
        float width = Mathf.Min(700f, screenWidth - 32f);
        float lightingRowHeight = dayNightLighting != null ? 64f : 0f;
        float height = Mathf.Min(520f + lightingRowHeight, screenHeight - 28f);

        float x = (screenWidth - width) * 0.5f;
        float y = (screenHeight - height) * 0.5f;

        GUI.Box(new Rect(x, y, width, height), GUIContent.none, panelStyle);

        float left = x + 28f;
        float contentWidth = width - 56f;
        float gap = 10f;

        GUI.Label(new Rect(left, y + 22f, contentWidth - 16f, 34f), "Configurar episodio", titleStyle);
        GUI.Label(new Rect(left, y + 58f, contentWidth, 48f), "Python genera el campo y decide cada acción. Al iniciar, recibe esta selección y devuelve el estado real del tick 0.", bodyStyle);

        // Densidad de obstáculos
        GUI.Label(new Rect(left, y + 118f, contentWidth - 90f, 24f), "DENSIDAD DE OBSTÁCULOS", headingStyle);
        GUI.Label(new Rect(left + contentWidth - 75f, y + 110f, 75f, 34f), density.ToString("P0"), valueStyle);

        // Slider de densidad
        float adjustedDensity = GUI.HorizontalSlider(new Rect(left, y + 150f, contentWidth, 18f),
            density,
            MinDensity,
            MaxDensity,
            sliderStyle,
            sliderThumbStyle);
        // Incrementos de 1%
        density = Mathf.Clamp(Mathf.Round(adjustedDensity * 100f) / 100f, MinDensity, MaxDensity);

        // Etiquetas del slider
        GUI.Label(new Rect(left, y + 170f, 50f, 18f), "0%", secondaryStyle);
        GUI.Label(new Rect(left + contentWidth / 2f - 12f, y + 170f, 50f, 18f), "15%", secondaryStyle);
        GUI.Label(new Rect(left + contentWidth - 30f, y + 170f, 30f, 18f), "30%", secondaryStyle);

        // Cantidad estimada de obstáculos
        int obstacleCount = Mathf.RoundToInt(density * 225f);

        GUI.Label(new Rect(left, y + 188f, contentWidth, 18f), obstacleCount + " obstáculos aproximadamente", secondaryStyle);

        // Posiciones iniciales
        GUI.Label(new Rect(left, y + 217f, contentWidth, 24f), "POSICIONES INICIALES", headingStyle);

        float modeWidth = (contentWidth - gap) / 2f;

        if (GUI.Button(new Rect(left, y + 247f, modeWidth, 42f), "Fijas", randomInitialPositions ? buttonStyle : selectedButtonStyle)) randomInitialPositions = false;
        if (GUI.Button(new Rect(left + modeWidth + gap, y + 247f, modeWidth, 42f), "Aleatorias", randomInitialPositions ? selectedButtonStyle : buttonStyle)) randomInitialPositions = true;

        if (dayNightLighting != null)
        {
            GUI.Label(new Rect(left, y + 300f, contentWidth, 24f), "ILUMINACIÓN", headingStyle);
            bool night = dayNightLighting.IsNight;
            if (GUI.Button(new Rect(left, y + 327f, modeWidth, 38f), "Día", night ? buttonStyle : selectedButtonStyle))
                dayNightLighting.SetNight(false);
            if (GUI.Button(new Rect(left + modeWidth + gap, y + 327f, modeWidth, 38f), "Noche", night ? selectedButtonStyle : buttonStyle))
                dayNightLighting.SetNight(true);
        }

        GUI.Label(new Rect(left, y + 305f + lightingRowHeight, contentWidth, 24f), "A* + Blackboard + Q-learning", secondaryStyle);

        // Iniciar nuevo episodio
        if (GUI.Button(new Rect(left, y + 340f + lightingRowHeight, contentWidth, 44f), "Iniciar episodio", primaryButtonStyle)){
            showingConfiguration = false;
            bridge.StartConfiguredEpisode(density, Random.Range(0, 100000), randomInitialPositions ? "random" : "fixed", true, "improved", true);
        }
        // Conectar con episodio existente
        if (GUI.Button(new Rect(left, y + 394f + lightingRowHeight, contentWidth, 44f), "Conectar con el episodio activo de Python", buttonStyle)){
            showingConfiguration = false;
            bridge.ConnectToCurrentEpisode(true);
        }

        string selection = "Selección: densidad " + density.ToString("P0") + " · posiciones " + (randomInitialPositions ? "aleatorias" : "fijas");
        if (dayNightLighting != null)
            selection += dayNightLighting.IsNight ? " · noche" : " · día";
        GUI.Label(new Rect(left, y + 450f + lightingRowHeight, contentWidth, 24f), selection, secondaryStyle);
    }

    private void DrawConnecting(float screenWidth, float screenHeight)
    {
        const float width = 520f;
        const float height = 180f;
        float x = (screenWidth - width) * 0.5f;
        float y = (screenHeight - height) * 0.5f;
        GUI.Box(new Rect(x, y, width, height), GUIContent.none, panelStyle);
        GUI.Label(new Rect(x + 24f, y + 20f, width - 48f, 34f),
            "Conexión con Python", headingStyle);
        GUI.Label(new Rect(x + 24f, y + 62f, width - 48f, 48f),
            bridge.StatusMessage, bodyStyle);
        if (GUI.Button(new Rect(x + 24f, y + 118f, width - 48f, 40f),
                "Volver a configuración", buttonStyle))
            showingConfiguration = true;
    }
    private void DrawShowDashboard()
    {
        if (GUI.Button(new Rect(18f, 18f, 180f, 36f),
                "Mostrar métricas", buttonStyle))
            mostrarMetricas = true;
    }
    private void DrawDashboard()
    {
        FarmSnapshotData snapshot = bridge.CurrentSnapshot;
        const float x = 18f;
        const float y = 18f;
        const float width = 500f;
        const float height = 652f;
        GUI.Box(new Rect(x, y, width, height), GUIContent.none, panelStyle);
        GUI.Label(new Rect(x + 16f, y + 12f, 250f, 30f),
            "Episodio Python", titleStyle);
        if (GUI.Button(new Rect(x + width - 206f, y + 14f, 80f, 30f),
                "Ocultar", buttonStyle))
        {
            mostrarMetricas = false;
            return;
        }
        if (GUI.Button(new Rect(x + width - 118f, y + 14f, 102f, 30f),
                "Ajustes", buttonStyle))
        {
            bridge.PausePlayback();
            showingConfiguration = true;
        }
        string state = snapshot.finished
            ? (snapshot.complete ? "Completado" : "Límite de ticks")
            : (bridge.IsAutoAdvancing ? "Reproduciendo" : "En pausa");
        GUI.Label(new Rect(x + 18f, y + 45f, width - 36f, 24f),
            state + " · " + bridge.StatusMessage, secondaryStyle);
        DrawMetricCard(new Rect(x + 18f, y + 77f, 220f, 66f),
            "TICK", snapshot.tick.ToString(), null);
        string coverage = snapshot.metrics != null
            ? snapshot.metrics.coverage_pct.ToString("F1") + "%"
            : "No informado";
        DrawMetricCard(new Rect(x + 248f, y + 77f, 234f, 66f),
            "COBERTURA", coverage, snapshot.metrics);
        DrawScenario(snapshot, x + 18f, y + 153f, width - 36f);
        DrawField(snapshot, x + 18f, y + 219f, width - 36f);
        GUI.Label(new Rect(x + 18f, y + 272f, width - 36f, 22f),
            "TRACTORES", headingStyle);
        if (snapshot.tractors != null)
        {
            for (int i = 0; i < snapshot.tractors.Length; i++)
            DrawTractor(snapshot.tractors[i],
                    new Rect(x + 18f, y + 298f + i * 60f, width - 36f, 54f));
        }
        DrawExtraMetrics(snapshot, x + 18f, y + 482f, width - 36f);
        DrawPlayback(x + 18f, y + 535f, width - 36f);
    }
    private void DrawScenario(FarmSnapshotData snapshot, float x, float y, float width)
    {
        GUI.Box(new Rect(x, y, width, 58f), GUIContent.none, cardStyle);
        GUI.Label(new Rect(x + 12f, y + 7f, width - 24f, 20f),
            "ESCENARIO", secondaryStyle);
        if (snapshot.scenario == null)
        {
            GUI.Label(new Rect(x + 12f, y + 29f, width - 24f, 22f),
                "Datos del escenario no informados", bodyStyle);
            return;
        }
        float densityValue = snapshot.scenario.density > 0f
            ? snapshot.scenario.density
            : snapshot.scenario.obstacle_density;
        string density = densityValue.ToString("P0");
        string architecture = string.IsNullOrEmpty(snapshot.scenario.architecture)
            ? "Arquitectura no informada"
            : snapshot.scenario.architecture;
        string learning = "Q-learning " +
            (snapshot.scenario.q_learning ? "activo" : "inactivo");
        string scenarioLine = density + " obstáculos · semilla " +
            snapshot.scenario.seed + " · " + architecture + " · " + learning;
        string startMode = !string.IsNullOrEmpty(snapshot.scenario.start_mode)
            ? snapshot.scenario.start_mode
            : snapshot.scenario.initial_positions;
        if (!string.IsNullOrEmpty(startMode))
            scenarioLine += " · inicios " + startMode;
        GUI.Label(new Rect(x + 12f, y + 29f, width - 24f, 22f),
            scenarioLine, bodyStyle);
    }
    private void DrawField(FarmSnapshotData snapshot, float x, float y, float width)
    {
        if (snapshot.field == null)
            return;
        int obstacleCount = snapshot.field.obstacles != null
            ? snapshot.field.obstacles.Length
            : 0;
        string fieldLine = "Campo " + snapshot.field.rows + " × " +
            snapshot.field.columns + " · obstáculos " + obstacleCount +
            " · celdas sembrables " + snapshot.field.sowable_count;
        GUI.Label(new Rect(x, y, width, 28f), fieldLine, bodyStyle);
    }
    private void DrawTractor(FarmTractorData tractor, Rect rect)
    {
        GUI.Box(rect, GUIContent.none, cardStyle);
        string mode = string.IsNullOrEmpty(tractor.mode) ? "Estado no informado" : tractor.mode;
        string heading = "T" + tractor.id + "  ·  " + mode;
        string direction = string.IsNullOrEmpty(tractor.direction)
            ? string.Empty
            : " · dirección " + tractor.direction;
        GUI.Label(new Rect(rect.x + 12f, rect.y + 5f, rect.width - 24f, 21f),
            heading, headingStyle);
        string values = "Fila " + tractor.row + ", columna " + tractor.col + direction +
            "    ·    semillas " + tractor.seeds.ToString("F0") +
            "    ·    combustible " + tractor.fuel.ToString("F1");
        GUI.Label(new Rect(rect.x + 12f, rect.y + 28f, rect.width - 24f, 20f),
            values, secondaryStyle);
    }
    private void DrawExtraMetrics(FarmSnapshotData snapshot, float x, float y, float width)
    {
        if (snapshot.metrics == null)
            return;
        GUI.Box(new Rect(x, y, width, 42f), GUIContent.none, cardStyle);
        GUI.Label(new Rect(x + 12f, y + 10f, width - 24f, 22f),
            "Colisiones " + snapshot.metrics.collisions +
            "    ·    acciones rechazadas " + snapshot.metrics.rejected_actions,
            bodyStyle);
    }
    private void DrawMetricCard(Rect rect, string label, string value, FarmMetricsData metrics)
    {
        GUI.Box(rect, GUIContent.none, cardStyle);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 18f),
            label, secondaryStyle);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 25f, rect.width - 24f, 32f),
            value, valueStyle);
        if (metrics != null && label == "COBERTURA")
        {
            float ratio = Mathf.Clamp01(metrics.coverage_pct / 100f);
            Rect track = new Rect(rect.x + 12f, rect.y + rect.height - 7f,
                rect.width - 24f, 3f);
            GUI.DrawTexture(track, coverageTrack);
            GUI.DrawTexture(new Rect(track.x, track.y, track.width * ratio, track.height),
                coverageFill);
        }
    }
    private void DrawPlayback(float x, float y, float width)
    {
        GUI.Label(new Rect(x, y, width, 22f), "REPRODUCCIÓN", headingStyle);
        bool canAdvance = !bridge.IsFinished;
        GUI.enabled = canAdvance;
        float buttonWidth = (width - 12f) / 3f;
        if (GUI.Button(new Rect(x, y + 26f, buttonWidth, 34f),
                bridge.IsAutoAdvancing ? "Pausar" : "Reanudar",
                bridge.IsAutoAdvancing ? buttonStyle : selectedButtonStyle))
        {
            if (bridge.IsAutoAdvancing)
                bridge.PausePlayback();
            else
                bridge.ResumePlayback();
        }
        GUI.enabled = canAdvance && !bridge.IsAutoAdvancing;
        if (GUI.Button(new Rect(x + buttonWidth + 6f, y + 26f, buttonWidth, 34f),
                "Avanzar un tick", buttonStyle))
            bridge.RequestSingleTick();
        GUI.enabled = true;
        if (GUI.Button(new Rect(x + 2f * (buttonWidth + 6f), y + 26f, buttonWidth, 34f),
                "Reiniciar", primaryButtonStyle))
        {
            RestartCurrentEpisode(bridge.CurrentSnapshot);
        }
        GUI.enabled = true;
        float speed = Mathf.Clamp(bridge.TicksPerSecond, MinTicksPerSecond, MaxTicksPerSecond);
        GUI.Label(new Rect(x, y + 68f, width, 20f),
            "Velocidad visual · " + speed.ToString("F2") + " ticks/s",
            bodyStyle);
        GUI.Label(new Rect(x, y + 91f, 48f, 18f), "Lenta", secondaryStyle);
        GUI.Label(new Rect(x + width - 58f, y + 91f, 58f, 18f),
            "Rápida", secondaryStyle);
        float adjustedSpeed = GUI.HorizontalSlider(new Rect(x + 52f, y + 94f, width - 108f, 18f), speed, MinTicksPerSecond, MaxTicksPerSecond, sliderStyle, sliderThumbStyle);
        if (!Mathf.Approximately(speed, adjustedSpeed))
            bridge.SetTicksPerSecond(adjustedSpeed);
    }
    
    private void RestartCurrentEpisode(FarmSnapshotData snapshot)
    {
        FarmScenarioData scenario = snapshot != null ? snapshot.scenario : null;
        if (scenario == null)
        {
            bridge.StartConfiguredEpisode(density, Random.Range(0, 100000), randomInitialPositions ? "random" : "fixed", true, "improved", true);
            return;
        }

        float episodeDensity = scenario.density > 0f ? scenario.density : scenario.obstacle_density;
        string startMode = !string.IsNullOrEmpty(scenario.start_mode) ? scenario.start_mode : scenario.initial_positions;

        if (string.IsNullOrEmpty(startMode)) startMode = "fixed";

        string architecture = string.IsNullOrEmpty(scenario.architecture) ? "improved" : scenario.architecture;
        showingConfiguration = false;
        bridge.StartConfiguredEpisode(episodeDensity, scenario.seed, startMode, scenario.q_learning, architecture, true);
    }

    private void EnsureStyles()
    {
        if (stylesReady)
            return;
        // Paneles semitransparentes
        panelStyle = CreateBoxStyle(
            new Color(0f, 0f, 0f, 0.65f), 18, 10);
        cardStyle = CreateBoxStyle(
            new Color(0f, 0f, 0f, 0.30f), 12, 6);
        // Tipografía
        titleStyle = CreateLabelStyle(
            23, FontStyle.Bold, Color.white);
        headingStyle = CreateLabelStyle(
            15, FontStyle.Bold, Color.white);
        bodyStyle = CreateLabelStyle(
            14, FontStyle.Normal, Color.white);
        secondaryStyle = CreateLabelStyle(
            13, FontStyle.Normal,
            new Color(1f, 1f, 1f, 0.65f));
        valueStyle = CreateLabelStyle(
            24, FontStyle.Bold, Color.white);
        // Botones normales
        buttonStyle = CreateButtonStyle(
            new Color(1f, 1f, 1f, 0.12f),
            new Color(1f, 1f, 1f, 0.25f),
            new Color(1f, 1f, 1f, 0.35f),
            Color.white);
        // Botones seleccionados
        selectedButtonStyle = CreateButtonStyle(
            new Color(1f, 1f, 1f, 0.90f),
            new Color(1f, 1f, 1f, 1.00f),
            new Color(1f, 1f, 1f, 0.75f),
            Color.black);
        // Botones principales
        primaryButtonStyle = CreateButtonStyle(
            new Color(1f, 1f, 1f, 0.25f),
            new Color(1f, 1f, 1f, 0.35f),
            new Color(1f, 1f, 1f, 0.45f),
            Color.white);
        // Barra de cobertura
        coverageTrack = MakeTexture(
            new Color(1f, 1f, 1f, 0.15f));
        coverageFill = MakeTexture(Color.white);
        // Slider de velocidad
        sliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
        {
            fixedHeight = 4f,
            border = new RectOffset(0, 0, 0, 0)
        };
        Texture2D sliderTrack = MakeTexture(
            new Color(1f, 1f, 1f, 0.20f));
        sliderStyle.normal.background = sliderTrack;
        sliderStyle.hover.background = sliderTrack;
        sliderStyle.active.background = sliderTrack;
        sliderStyle.focused.background = sliderTrack;
        sliderThumbStyle = new GUIStyle(
            GUI.skin.horizontalSliderThumb)
        {
            fixedWidth = 14f,
            fixedHeight = 14f,
            border = new RectOffset(0, 0, 0, 0)
        };
        sliderThumbStyle.normal.background =
        MakeTexture(new Color(1f, 1f, 1f, 0.85f));
        sliderThumbStyle.hover.background =
        MakeTexture(Color.white);
        sliderThumbStyle.active.background =
        MakeTexture(new Color(1f, 1f, 1f, 0.65f));
        sliderThumbStyle.focused.background =
            sliderThumbStyle.hover.background;
        stylesReady = true;
    }
    private static GUIStyle CreateBoxStyle(
    Color color,
        int horizontalPadding,
        int verticalPadding)
    {
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(
                horizontalPadding,
                horizontalPadding,
                verticalPadding,
                verticalPadding),
            border = new RectOffset(0, 0, 0, 0)
        };
        Texture2D texture = MakeTexture(color);
        style.normal.background = texture;
        style.hover.background = texture;
        style.active.background = texture;
        style.focused.background = texture;
        style.onNormal.background = texture;
        style.onHover.background = texture;
        style.onActive.background = texture;
        style.onFocused.background = texture;
        return style;
    }
    private static GUIStyle CreateLabelStyle(
        int fontSize,
    FontStyle fontStyle,
    Color color)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = fontStyle,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        return style;
    }
    private static GUIStyle CreateButtonStyle(
    Color normalColor,
    Color hoverColor,
    Color activeColor,
    Color textColor)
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
    private static Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(
            1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}
