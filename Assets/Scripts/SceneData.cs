using UnityEngine;
using System.Collections.Generic;
using Sirenix.Utilities;
using WebSocketSharp;

public static class SceneData
{
    public enum LabelTarget
    {
        Both,
        Dynamic,
        Fixed
    }
    
    public struct Args
    {
        public float? x;
        public float? y;
        public float? width;
        public float? height;
        public Color? colour;
        public bool? autoFitLabels;
        public bool? oneFrame;
    }

    public class LabelEntryBase
    {
        public string text;
        public Color color = Color.black;
        public float x = -1;
        public float y = -1;
        public float width = 500F;
        public float height = 25;
        public int newLines;
        public bool autoFitLabels;
        public bool oneFrame;
        
        public virtual void ApplyOptions(Args options)
        {
            if (options.x.HasValue)             x = options.x.Value;
            if (options.y.HasValue)             y = options.y.Value;
            if (options.width.HasValue)         width = options.width.Value;
            if (options.height.HasValue)        height = options.height.Value;
            if (options.colour.HasValue)        color = options.colour.Value;
            if (options.autoFitLabels.HasValue) autoFitLabels = options.autoFitLabels.Value;
            if (options.oneFrame.HasValue)      oneFrame = options.oneFrame.Value;
        }
    }

    public class LabelEntryFixed : LabelEntryBase
    {
        public LabelEntryFixed(string text, Args options)
        {
            this.text = text;
            ApplyOptions(options);
            this.newLines = 1;

            foreach (char c in text)
            {
                if (c == '\n')
                {
                    this.newLines++;
                    Debug.Log($"Label '{text}': New Lines in DATATEXT. Total is " + this.newLines);
                }
            }
        }
    }

    public class LabelEntryDynamic : LabelEntryBase
    {
        public readonly string preText;

        public LabelEntryDynamic(string preText, string text, Args options)
        {
            this.preText = preText;
            this.text = text;
            ApplyOptions(options);
            this.newLines = 1;      // Always at least 1 line of text

            // Account for new lines
            foreach (char c in preText)
            {
                if (c == '\n')
                {
                    this.newLines++;
                    Debug.Log($"Label '{preText}': New Lines in PRETEXT. Total is " + this.newLines);
                }
            }
            foreach (char c in text)
            {
                if (c == '\n')
                {
                    this.newLines++;
                    Debug.Log($"Label '{preText}': New Lines in DATATEXT. Total is " + this.newLines);
                }
            }
        }
    }

    public class TextureEntry : LabelEntryBase
    {
        public readonly string id;
        public Texture2D texture;
        public ScaleMode scaleMode;
        public bool alphaBlend;
        public float padding = 8f;

        public TextureEntry(
            string id,
            Texture2D texture,
            float x,
            float y,
            float width,
            float height,
            Color colour = default,
            ScaleMode scaleMode = ScaleMode.StretchToFill,
            bool alphaBlend = true,
            bool autoFitLabels = false)
        {
            this.id = id;
            this.texture = texture;
            this.color = colour == default ? Color.white : colour; // White = untinted texture
            this.x = x;
            this.y = y;
            this.width = width > 0f ? width : (texture != null ? texture.width : 64f);
            this.height = height > 0f ? height : (texture != null ? texture.height : 64f);
            this.newLines = 1;
            this.scaleMode = scaleMode;
            this.alphaBlend = alphaBlend;
            this.autoFitLabels = autoFitLabels;
        }
    }

    public static List<LabelEntryDynamic> labels = new List<LabelEntryDynamic>();
    public static List<LabelEntryFixed> labelsFixed = new List<LabelEntryFixed>();
    public static List<TextureEntry> textures = new List<TextureEntry>();
    private static readonly Dictionary<Color, Texture2D> _colorTextureCache = new Dictionary<Color, Texture2D>();

    public static Texture2D testTexture;

    public static string GetTextFixed(int index) => $"{labelsFixed[index].text}";
    public static Color GetColourFixed(int index) => labelsFixed[index].color;
    public static Rect GetRectFixed(int index) => new Rect(labelsFixed[index].x, labelsFixed[index].y, labelsFixed[index].width, labelsFixed[index].height);
    public static string GetText(int index) => $"{labels[index].preText}{labels[index].text}";
    public static Color GetColour(int index) => labels[index].color;
    public static int GetLines(int index) => labels[index].newLines;
    public static Rect GetRect(int index) => new Rect(labels[index].x, labels[index].y, labels[index].width, labels[index].height);
    public static bool GetTextureAutoFitLabels(int index) => textures[index].autoFitLabels;
    public static float GetTexturePadding(int index) => textures[index].padding;

    public static void Texture(
        string id,
        Texture2D texture,
        float x = -1f,
        float y = -1f,
        float width = 64f,
        float height = 64f,
        Color colour = default,
        ScaleMode scaleMode = ScaleMode.StretchToFill,
        bool alphaBlend = true,
        bool autoFitLabels = false)
    {
        int index = TextureExists(id);
        if (index != -1)
        {
            var entry = textures[index];
            entry.texture = texture;
            entry.x = x;
            entry.y = y;
            entry.width = width;
            entry.height = height;
            if (colour != default) entry.color = colour;
            entry.scaleMode = scaleMode;
            entry.alphaBlend = alphaBlend;
            entry.autoFitLabels = autoFitLabels;
        }
        else
        {
            textures.Add(new TextureEntry(id, texture, x, y, width, height, colour, scaleMode, alphaBlend, autoFitLabels));
        }
    }

    public static Texture2D GetOrCreateColorTexture(Color color, int width = 16, int height = 16)
    {
        if (_colorTextureCache.TryGetValue(color, out Texture2D cached) && cached != null)
            return cached;

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;

        tex.SetPixels(pixels);
        tex.Apply();
        _colorTextureCache[color] = tex;
        return tex;
    }

    /// <summary>
    /// Demo texture rendering
    /// </summary>
    public static void Texture(int width, int height, Color colour)
    {
        testTexture = new Texture2D(width, height);
        Color[] pixels = new Color[width * height];

        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = colour;
        }

        testTexture.SetPixels(pixels);
        testTexture.Apply();
    }

    /// <summary>
    /// Used to render a label with values which might change. Use LabelFixed() for values which don't change
    /// </summary>
    public static void Label(string preText, string text = null, Args options = default)
    {
        bool renderOnce = options.oneFrame ?? false;
        
        // Render as fixed label
        if (text.IsNullOrWhitespace())
        {
            bool exists = LabelFixedExists(preText) > -1;

            if (!exists)
            {
                labelsFixed.Add(new LabelEntryFixed(preText, options));
            }
        }
        // Render as Dynamic Label
        else
        {
            int index = LabelExists(preText);

            // If Index present, change its data. Else, Create with data
            if (index != -1)
            {
                labels[index].text = text;
                labels[index].ApplyOptions(options);
            }
            else
            {
                labels.Add(new LabelEntryDynamic(preText, text, options));
            }
        }
    }
    
    public static bool RemoveLabel(string preText, string text = null, LabelTarget target = LabelTarget.Both)
    {
        if (string.IsNullOrEmpty(preText))
            return false;

        bool isFixedCall = text.IsNullOrWhitespace();
        bool removed = false;

        if (target == LabelTarget.Both)
        {
            if (isFixedCall)
                removed |= RemoveFixedLabel(preText);
            else
                removed |= RemoveDynamicLabel(preText);
        }
        else if (target == LabelTarget.Fixed)
        {
            removed |= RemoveFixedLabel(preText);
        }
        else if (target == LabelTarget.Dynamic)
        {
            removed |= RemoveDynamicLabel(preText);
        }

        return removed;
    }
    
    private static bool RemoveFixedLabel(string key)
    {
        int index = LabelFixedExists(key);
        if (index == -1) return false;

        labelsFixed.RemoveAt(index);
        return true;
    }

    private static bool RemoveDynamicLabel(string key)
    {
        int index = LabelExists(key);
        if (index == -1) return false;

        labels.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Checks if a Dynamic Label exists
    /// </summary>
    private static int LabelExists(string preText)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            if (labels[i].preText == preText)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Checks if a FixedLabelExists
    /// </summary>
    private static int LabelFixedExists(string text)
    {
        for (int i = 0; i < labelsFixed.Count; i++)
        {
            if (labelsFixed[i].text == text)
            {
                return i;
            }
        }
        return -1;
    }

    private static int TextureExists(string id)
    {
        for (int i = 0; i < textures.Count; i++)
        {
            if (textures[i].id == id)
                return i;
        }
        return -1;
    }
    
    public static void TextureAutoFit(
        string id,
        Texture2D texture,
        Color colour = default,
        ScaleMode scaleMode = ScaleMode.StretchToFill,
        bool alphaBlend = true,
        float padding = 8f)
    {
        Rect bounds = CalculateLabelBounds(padding);
        Texture(
            id: id,
            texture: texture,
            x: bounds.x,
            y: bounds.y,
            width: bounds.width,
            height: bounds.height,
            colour: colour,
            scaleMode: scaleMode,
            alphaBlend: alphaBlend,
            autoFitLabels: true
        );

        int index = TextureExists(id);
        if (index != -1)
            textures[index].padding = padding;
    }
    
    public static Rect CalculateLabelBounds(float padding = 8f)
    {
        float cursorY = 0f;
        float widest = 0f;
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;

        void Accumulate(string text, Rect rect, int lines, int index)
        {
            bool isAutoLayout = Mathf.Approximately(rect.x, -1f) && Mathf.Approximately(rect.y, -1f);
            float width = Mathf.Max(1f, rect.width);
            float height = Mathf.Max(15f, rect.height * Mathf.Max(1, lines));

            Rect r;
            if (isAutoLayout)
            {
                r = new Rect(0f, cursorY, width, height);
                cursorY += height;
            }
            else
            {
                float x = rect.x < 0f ? -rect.x : rect.x;
                float y = rect.y < 0f ? -rect.y : rect.y;
                if (index > 0) y += rect.height * lines;
                r = new Rect(x, y, width, height);
            }

            minX = Mathf.Min(minX, r.xMin);
            minY = Mathf.Min(minY, r.yMin);
            maxX = Mathf.Max(maxX, r.xMax);
            maxY = Mathf.Max(maxY, r.yMax);
            widest = Mathf.Max(widest, r.width);
        }

        for (int i = 0; i < labelsFixed.Count; i++)
            Accumulate(GetTextFixed(i), GetRectFixed(i), 1, i);

        for (int i = 0; i < labels.Count; i++)
            Accumulate(GetText(i), GetRect(i), GetLines(i), i);

        if (float.IsInfinity(minX))
            return Rect.zero;

        return new Rect(
            minX - padding,
            minY - padding,
            Mathf.Max(widest, maxX - minX) + padding * 2f,
            (maxY - minY) + padding * 2f
        );
    }
    
    public static void ConsumeOneFrameLabels()
    {
        labels.RemoveAll(l => l.oneFrame);
        labelsFixed.RemoveAll(l => l.oneFrame);
    }
}