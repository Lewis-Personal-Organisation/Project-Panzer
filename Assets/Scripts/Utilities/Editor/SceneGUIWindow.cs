using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class SceneGUIWindow : EditorWindow
{
    private const string MenuPath = "Scene Overlay/Settings Window";

    private const string ShowTextureKey = "SceneGUI_ShowTexture";
    private const string TextureGuidKey = "SceneGUI_TextureGuid";
    private const string TextureXKey = "SceneGUI_TextureX";
    private const string TextureYKey = "SceneGUI_TextureY";
    private const string TextureWidthKey = "SceneGUI_TextureWidth";
    private const string TextureHeightKey = "SceneGUI_TextureHeight";
    private const string TextureColorKey = "SceneGUI_TextureColor";
    private const string TextureId = "SceneGUIWindow_AutoTexture";
    private const string TexturePaddingKey = "SceneGUIWindow_AutoTexturePadding";

    private static readonly Color DefaultTextureColor = new Color(1f, 1f, 1f, 0.5f);

    private Texture2D _selectedTexture;

    static SceneGUIWindow()
    {
        EditorApplication.delayCall += SyncTextureFromPrefsStatic;
    }

    public static void SyncTextureFromPrefsStatic()
    {
        if (!EditorPrefs.GetBool(ShowTextureKey, false))
        {
            SceneData.textures.RemoveAll(t => t.id == TextureId);
            SceneView.RepaintAll();
            return;
        }

        float x = EditorPrefs.GetFloat(TextureXKey, 10f);
        float y = EditorPrefs.GetFloat(TextureYKey, 10f);
        float width = Mathf.Max(1f, EditorPrefs.GetFloat(TextureWidthKey, 128f));
        float height = Mathf.Max(1f, EditorPrefs.GetFloat(TextureHeightKey, 64f));
        Color colour = LoadColorFromPrefs(TextureColorKey, DefaultTextureColor);
        float padding = EditorPrefs.GetFloat(TexturePaddingKey, 8F);

        Texture2D tex = LoadTextureFromPrefsAsset() ?? SceneData.GetOrCreateColorTexture(Color.white);
        SceneData.TextureAutoFit(TextureId, tex, colour:colour, alphaBlend: true, padding: padding);
        // SceneData.Texture(TextureId, tex, x, y, width, height, colour);
        SceneView.RepaintAll();
    }

    private static Texture2D LoadTextureFromPrefsAsset()
    {
        string guid = EditorPrefs.GetString(TextureGuidKey, string.Empty);
        if (string.IsNullOrEmpty(guid)) return null;

        string path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    [MenuItem(MenuPath)]
    public static void ToggleWindow()
    {
        if (HasOpenInstances<SceneGUIWindow>())
        {
            GetWindow<SceneGUIWindow>().Close();
        }
        else
        {
            SceneGUIWindow window = GetWindow<SceneGUIWindow>("Scene Overlay");
            window.minSize = new Vector2(260f, 260f);
            window.Show();
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateToggleWindow()
    {
        Menu.SetChecked(MenuPath, HasOpenInstances<SceneGUIWindow>());
        return true;
    }

    private void OnEnable()
    {
        Menu.SetChecked(MenuPath, true);
        _selectedTexture = LoadTextureFromPrefsAsset();
        SyncTextureFromPrefsStatic();
    }

    private void OnDisable()
    {
        Menu.SetChecked(MenuPath, false);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);

        bool isEnabled = EditorPrefs.GetBool(SceneGUI.EnabledKey, true);
        EditorGUI.BeginChangeCheck();
        bool newEnabled = EditorGUILayout.Toggle("Enable Scene Overlay", isEnabled);
        if (EditorGUI.EndChangeCheck())
            SceneGUI.SetEnabled(newEnabled);

        bool forceBoundsEnabled = EditorPrefs.GetBool(SceneGUI.ForceRenderInBoundsKey, true);
        EditorGUI.BeginChangeCheck();
        bool newForceBoundsEnabled = EditorGUILayout.Toggle("Force rendering in Scene View Bounds", forceBoundsEnabled);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool(SceneGUI.ForceRenderInBoundsKey, newForceBoundsEnabled);
            SceneGUI.forceRenderInBounds = newForceBoundsEnabled;
            SceneView.RepaintAll();
        }

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(!newEnabled))
        {
            EditorGUILayout.LabelField("Layout", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            float offsetX = EditorGUILayout.FloatField("Offset X", EditorPrefs.GetFloat(SceneGUI.OffsetXKey, 0f));
            float offsetY = EditorGUILayout.FloatField("Offset Y", EditorPrefs.GetFloat(SceneGUI.OffsetYKey, 0f));
            float entrySpacing = EditorGUILayout.FloatField("Entry Spacing", EditorPrefs.GetFloat(SceneGUI.EntrySpacingKey, 0f));
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetFloat(SceneGUI.OffsetXKey, offsetX);
                EditorPrefs.SetFloat(SceneGUI.OffsetYKey, offsetY);
                EditorPrefs.SetFloat(SceneGUI.EntrySpacingKey, entrySpacing);

                SceneGUI.offsetX = offsetX;
                SceneGUI.offsetY = offsetY;
                SceneGUI.entrySpacing = entrySpacing;
                SceneView.RepaintAll();
            }

            EditorGUILayout.Space(8);

            EditorGUILayout.LabelField("Texture", EditorStyles.boldLabel);

            bool showTexture = EditorPrefs.GetBool(ShowTextureKey, false);
            float texX = EditorPrefs.GetFloat(TextureXKey, 10f);
            float texY = EditorPrefs.GetFloat(TextureYKey, 10f);
            float texWidth = EditorPrefs.GetFloat(TextureWidthKey, 128f);
            float texHeight = EditorPrefs.GetFloat(TextureHeightKey, 64f);
            float texPadding = EditorPrefs.GetFloat(TexturePaddingKey, 8F);
            Color texColor = LoadColorFromPrefs(TextureColorKey, DefaultTextureColor);

            EditorGUI.BeginChangeCheck();
            bool newShowTexture = EditorGUILayout.Toggle("Show Texture", showTexture);
            Texture2D newTexture = (Texture2D)EditorGUILayout.ObjectField("Texture", _selectedTexture, typeof(Texture2D), false);
            float newTexX = EditorGUILayout.FloatField("X", texX);
            float newTexY = EditorGUILayout.FloatField("Y", texY);
            float newTexWidth = EditorGUILayout.FloatField("Width", texWidth);
            float newTexHeight = EditorGUILayout.FloatField("Height", texHeight);
            float newTexPadding = EditorGUILayout.FloatField("Texture Padding", texPadding);
            Color newTexColor = EditorGUILayout.ColorField("Color", texColor);

            if (EditorGUI.EndChangeCheck())
            {
                _selectedTexture = newTexture;
                SaveTextureToPrefs(_selectedTexture);

                EditorPrefs.SetBool(ShowTextureKey, newShowTexture);
                EditorPrefs.SetFloat(TextureXKey, newTexX);
                EditorPrefs.SetFloat(TextureYKey, newTexY);
                EditorPrefs.SetFloat(TextureWidthKey, Mathf.Max(1f, newTexWidth));
                EditorPrefs.SetFloat(TextureHeightKey, Mathf.Max(1f, newTexHeight));
                EditorPrefs.SetFloat(TexturePaddingKey, newTexPadding);
                SaveColorToPrefs(TextureColorKey, newTexColor);

                SyncTextureFromPrefsStatic();
            }
        }

        EditorGUILayout.Space(12);

        if (GUILayout.Button("Reset to Defaults"))
        {
            EditorPrefs.DeleteKey(SceneGUI.OffsetXKey);
            EditorPrefs.DeleteKey(SceneGUI.OffsetYKey);
            EditorPrefs.DeleteKey(SceneGUI.EntrySpacingKey);
            EditorPrefs.DeleteKey(SceneGUI.EnabledKey);
            EditorPrefs.DeleteKey(SceneGUI.ForceRenderInBoundsKey);
            
            EditorPrefs.DeleteKey(ShowTextureKey);
            EditorPrefs.DeleteKey(TextureGuidKey);
            EditorPrefs.DeleteKey(TextureXKey);
            EditorPrefs.DeleteKey(TextureYKey);
            EditorPrefs.DeleteKey(TextureWidthKey);
            EditorPrefs.DeleteKey(TextureHeightKey);
            EditorPrefs.DeleteKey(TexturePaddingKey);
            EditorPrefs.DeleteKey(TextureColorKey);

            _selectedTexture = null;

            SceneGUI.AutoSetup();
            SceneGUI.Enable();
        }
    }

    private static void SaveTextureToPrefs(Texture2D tex)
    {
        if (tex == null)
        {
            EditorPrefs.DeleteKey(TextureGuidKey);
            return;
        }

        string path = AssetDatabase.GetAssetPath(tex);
        string guid = string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
        EditorPrefs.SetString(TextureGuidKey, guid);
    }

    private static Color LoadColorFromPrefs(string key, Color fallback)
    {
        string hex = EditorPrefs.GetString(key, string.Empty);
        return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString("#" + hex, out Color parsed)
            ? parsed
            : fallback;
    }

    private static void SaveColorToPrefs(string key, Color color)
    {
        EditorPrefs.SetString(key, ColorUtility.ToHtmlStringRGBA(color));
    }
}