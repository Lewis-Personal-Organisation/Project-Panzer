using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SceneGUI
{
    public const string OffsetXKey = "SceneGUI_OffsetX";
    public const string OffsetYKey = "SceneGUI_OffsetY";
    public const string EntrySpacingKey = "SceneGUI_EntrySpacing";
    public const string ForceRenderInBoundsKey = "SceneGUI_ForceRenderInBounds";
    public const string EnabledKey = "SceneGUI_Enabled";

    private const float LabelMinHeight = 15f;
    private const float BackdropPadding = 8f;

    public static bool enabled;
    public static float offsetX;
    public static float offsetY;
    public static float additiveY;
    public static bool forceRenderInBounds = true;
    public static float entrySpacing;

    private static float sceneViewWidth;
    private static float sceneViewHeight;
    private static readonly GUIContent tempContent = new GUIContent();

    static SceneGUI()
    {
        EditorApplication.delayCall += () =>
        {
            AutoSetup();
            if (EditorPrefs.GetBool(EnabledKey, true))
                Enable();
        };
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void AutoSetup()
    {
        SceneView.duringSceneGui -= OnScene;
        enabled = false;

        offsetX = EditorPrefs.GetFloat(OffsetXKey, 0f);
        offsetY = EditorPrefs.GetFloat(OffsetYKey, 0f);
        entrySpacing = EditorPrefs.GetFloat(EntrySpacingKey, 0f);
        forceRenderInBounds = EditorPrefs.GetBool(ForceRenderInBoundsKey, true);

        SceneGUIWindow.SyncTextureFromPrefsStatic();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoEnable()
    {
        if (EditorPrefs.GetBool(EnabledKey, true))
            Enable();
    }

    [MenuItem("Scene Overlay/Enable")]
    public static void Enable()
    {
        if (enabled) return;

        enabled = true;
        SceneView.duringSceneGui -= OnScene;
        SceneView.duringSceneGui += OnScene;
        EditorPrefs.SetBool(EnabledKey, true);
        SceneView.RepaintAll();
    }

    [MenuItem("Scene Overlay/Disable")]
    public static void Disable()
    {
        if (!enabled) return;

        enabled = false;
        SceneView.duringSceneGui -= OnScene;
        EditorPrefs.SetBool(EnabledKey, false);
        SceneView.RepaintAll();
    }

    public static void SetEnabled(bool active)
    {
        if (active)
            Enable();
        else
            Disable();
    }

    private static void OnScene(SceneView sceneView)
    {
        if (Event.current == null) return;
        
        sceneViewWidth = sceneView.position.width;
        sceneViewHeight = sceneView.position.height;

        Handles.BeginGUI();
        Draw();
        Handles.EndGUI();
    }

    private static void Draw()
    {
        Color previousColor = GUI.color;
        float maxWidth = Mathf.Max(1f, sceneViewWidth - offsetX);

        bool hasLabels = SceneData.labelsFixed.Count > 0 || SceneData.labels.Count > 0;
        Rect labelBounds = hasLabels ? MeasureLabelsBounds(BackdropPadding) : Rect.zero;

        // 1. Auto-fit backdrop textures (drawn behind labels)
        for (int i = 0; i < SceneData.textures.Count; i++)
        {
            var entry = SceneData.textures[i];
            if (entry.texture == null || !entry.autoFitLabels) continue;

            float padding = Mathf.Max(0f, entry.padding);
            Rect panelRect = hasLabels ? MeasureLabelsBounds(padding) : Rect.zero;

            if (forceRenderInBounds)
                panelRect = ClampRectToScene(panelRect);

            GUI.color = entry.color;
            GUI.DrawTexture(panelRect, entry.texture, entry.scaleMode, entry.alphaBlend);
        }

        // 2. Standard / manually positioned textures
        for (int i = 0; i < SceneData.textures.Count; i++)
        {
            var entry = SceneData.textures[i];
            if (entry.texture == null || entry.autoFitLabels) continue;

            bool isAutoLayout = Mathf.Approximately(entry.x, -1f) && Mathf.Approximately(entry.y, -1f);
            float x = isAutoLayout ? offsetX : entry.x + offsetX;
            float y = isAutoLayout ? (offsetY + additiveY) : (entry.y + offsetY);
            float width = entry.width;
            float height = entry.height;

            if (forceRenderInBounds)
            {
                Rect clamped = ClampRectToScene(new Rect(x, y, width, height));
                x = clamped.x;
                y = clamped.y;
                width = clamped.width;
                height = clamped.height;
            }

            GUI.color = entry.color;
            GUI.DrawTexture(new Rect(x, y, width, height), entry.texture, entry.scaleMode, entry.alphaBlend);

            if (isAutoLayout)
                additiveY += height + entrySpacing;
        }

        // 3. Fixed Labels (scaled identically to dynamic labels)
        for (int i = 0; i < SceneData.labelsFixed.Count; i++)
            DrawLabel(i, SceneData.GetTextFixed(i), SceneData.GetRectFixed(i), SceneData.GetColourFixed(i), 1, maxWidth);

        // 4. Dynamic Labels
        for (int i = 0; i < SceneData.labels.Count; i++)
            DrawLabel(i, SceneData.GetText(i), SceneData.GetRect(i), SceneData.GetColour(i), SceneData.GetLines(i), maxWidth);

        GUI.color = previousColor;
        additiveY = 0f;
        
        if (Event.current != null && Event.current.type == EventType.Repaint)
            SceneData.ConsumeOneFrameLabels();
    }

    private static Rect ClampRectToScene(Rect rect)
    {
        rect.width = Mathf.Max(1f, Mathf.Min(rect.width, sceneViewWidth));
        rect.height = Mathf.Max(1f, Mathf.Min(rect.height, sceneViewHeight));
        rect.x = Mathf.Clamp(rect.x, 0f, Mathf.Max(0f, sceneViewWidth - rect.width));
        rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, sceneViewHeight - rect.height));
        return rect;
    }

    private static void DrawLabel(int index, string text, Rect rect, Color color, int newLines, float maxWidth)
    {
        GUI.color = color;

        if (Mathf.Approximately(rect.x, -1f) && Mathf.Approximately(rect.y, -1f))
        {
            tempContent.text = text;
            GUIStyle style = GUI.skin.label;

            float width = Mathf.Clamp(style.CalcSize(tempContent).x, 1f, maxWidth);
            float height = Mathf.Max(LabelMinHeight, style.CalcHeight(tempContent, width));

            rect = new Rect(offsetX, offsetY + additiveY, width, height);
            additiveY += height + entrySpacing;
        }
        else if (forceRenderInBounds)
        {
            float finalX = rect.x < 0f ? -rect.x : rect.x;
            float finalY = rect.y < 0f ? -rect.y : rect.y;

            if (index > 0)
                finalY += rect.height * newLines;

            float width = Mathf.Min(rect.width, maxWidth);

            tempContent.text = text;
            float height = Mathf.Max(LabelMinHeight, GUI.skin.label.CalcHeight(tempContent, width));

            rect = new Rect(finalX, finalY, width, height);
        }

        GUI.Label(rect, text);
    }

    private static Rect MeasureLabelsBounds(float padding = BackdropPadding)
    {
        float maxWidth = Mathf.Max(1f, sceneViewWidth - offsetX);
        float cursorY = offsetY;

        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;

        void Accumulate(int index, string text, Rect rect, int newLines)
        {
            Rect r = MeasureLabel(index, text, rect, newLines, ref cursorY, maxWidth);
            minX = Mathf.Min(minX, r.xMin);
            minY = Mathf.Min(minY, r.yMin);
            maxX = Mathf.Max(maxX, r.xMax);
            maxY = Mathf.Max(maxY, r.yMax);
        }

        for (int i = 0; i < SceneData.labelsFixed.Count; i++)
            Accumulate(i, SceneData.GetTextFixed(i), SceneData.GetRectFixed(i), 1);

        for (int i = 0; i < SceneData.labels.Count; i++)
            Accumulate(i, SceneData.GetText(i), SceneData.GetRect(i), SceneData.GetLines(i));

        if (float.IsInfinity(minX))
            return Rect.zero;

        return new Rect(
            minX - padding,
            minY - padding,
            (maxX - minX) + padding * 2f,
            (maxY - minY) + padding * 2f
        );
    }

    private static Rect MeasureLabel(int index, string text, Rect rect, int newLines, ref float cursorY, float maxWidth)
    {
        bool isAutoLayout = Mathf.Approximately(rect.x, -1f) && Mathf.Approximately(rect.y, -1f);

        tempContent.text = text;
        GUIStyle style = GUI.skin.label;

        // Natural (unwrapped) size first, then clamp width to maxWidth
        Vector2 naturalSize = style.CalcSize(tempContent);
        float width = Mathf.Clamp(naturalSize.x, 1f, maxWidth);
        float height = Mathf.Max(LabelMinHeight, style.CalcHeight(tempContent, width));

        if (isAutoLayout)
        {
            Rect outRect = new Rect(offsetX, cursorY, width, height);
            cursorY += height + entrySpacing;
            return outRect;
        }

        float x = rect.x < 0f ? -rect.x : rect.x;
        float y = rect.y < 0f ? -rect.y : rect.y;
        if (forceRenderInBounds && index > 0)
            y += rect.height * newLines;

        return new Rect(x, y, width, height);
    }
}