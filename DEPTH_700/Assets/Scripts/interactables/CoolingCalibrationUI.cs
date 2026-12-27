using UnityEngine;
using System;

// Local enlarged tablet interface. The server validates the final setting.
public sealed class CoolingCalibrationUI
{
    private float offset = 0.5f;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle smallStyle;
    private Texture2D waveTexture;
    private Color32[] wavePixels;
    private float drawnReference = -1f;
    private float drawnOffset = -1f;

    private static readonly Color Panel = new(0.06f, 0.11f, 0.15f);
    private static readonly Color Well = new(0.03f, 0.07f, 0.10f);
    private static readonly Color Text = new(0.78f, 0.89f, 0.92f);
    private static readonly Color Muted = new(0.48f, 0.66f, 0.71f);
    private static readonly Color Cyan = new(0.35f, 0.87f, 0.94f);
    private static readonly Color Amber = new(1f, 0.69f, 0.30f);
    private static readonly Color Green = new(0.37f, 0.83f, 0.58f);

    public void Reset() => offset = 0.5f;

    public void Draw(CoolingFailure cooling)
    {
        if (cooling == null)
            return;

        EnsureStyles();
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        bool oldEnabled = GUI.enabled;
        float scale = Mathf.Min(Screen.width / 940f, Screen.height / 570f);
        GUI.matrix = Matrix4x4.TRS(
            new Vector3((Screen.width - 900f * scale) * 0.5f, (Screen.height - 530f * scale) * 0.5f, 0f),
            Quaternion.identity, new Vector3(scale, scale, 1f));

        Fill(new Rect(0, 0, 900, 530), Panel);
        Fill(new Rect(20, 72, 560, 250), Well);
        Fill(new Rect(595, 72, 285, 250), Well);
        Label(new Rect(22, 8, 650, 22), "REACTOR / SERVICE TERMINAL", smallStyle, Muted);
        Label(new Rect(20, 28, 620, 40), "COOLING CONTROL", titleStyle, Text);
        Label(new Rect(682, 30, 190, 30), "CALIBRATION", labelStyle, Amber);
        Label(new Rect(36, 82, 500, 25), "SIGNAL ALIGNMENT", smallStyle, Muted);

        Rect graph = new(36, 112, 528, 165);
        Fill(graph, Well);
        for (int i = 0; i <= 8; i++)
            Fill(new Rect(graph.x + graph.width * i / 8f, graph.y, 1, graph.height), new Color(0.12f, 0.23f, 0.28f));
        for (int i = 0; i <= 4; i++)
            Fill(new Rect(graph.x, graph.y + graph.height * i / 4f, graph.width, 1), new Color(0.12f, 0.23f, 0.28f));
        UpdateWaves(cooling.ReferenceOffset, offset);
        GUI.color = Color.white;
        GUI.DrawTexture(graph, waveTexture, ScaleMode.StretchToFill, true);
        Label(new Rect(36, 283, 240, 26), "REFERENCE", smallStyle, Cyan);
        Label(new Rect(285, 283, 240, 26), "MODULE", smallStyle, Amber);

        float difference = Mathf.Abs(offset - cooling.ReferenceOffset);
        bool matched = difference <= cooling.MatchTolerance;
        Label(new Rect(611, 82, 245, 24), "SIGNAL MATCH", smallStyle, Muted);
        Label(new Rect(611, 111, 240, 42), $"{Mathf.RoundToInt((1f - difference) * 100f)}%", titleStyle, matched ? Green : Text);
        Fill(new Rect(611, 161, 248, 12), Panel);
        Fill(new Rect(611, 161, 248 * (1f - difference), 12), matched ? Green : Amber);
        Label(new Rect(611, 190, 245, 24), "TEMPERATURE INDEX", smallStyle, Muted);
        Label(new Rect(611, 218, 245, 35), $"{Mathf.RoundToInt(cooling.Temperature * 100f)}%", labelStyle, Text);
        Label(new Rect(611, 270, 245, 30), matched ? "IN RANGE" : "ADJUST OFFSET", smallStyle, matched ? Green : Amber);

        Label(new Rect(22, 338, 600, 27), "OFFSET / Align the amber signal with the reference", labelStyle, Text);
        GUI.color = Color.white;
        offset = GUI.HorizontalSlider(new Rect(26, 377, 844, 26), offset, 0f, 1f);
        Label(new Rect(22, 408, 600, 28), "Move the slider until both waves overlap.", smallStyle, Muted);
        Fill(new Rect(20, 453, 860, 1), Muted);
        Label(new Rect(22, 465, 600, 38), "ESC  /  Close terminal", smallStyle, Muted);
        GUI.enabled = oldEnabled && matched;
        GUI.color = Color.white;
        if (GUI.Button(new Rect(696, 465, 182, 42), "CONFIRM"))
            cooling.RequestCalibration(offset);

        GUI.enabled = oldEnabled;
        GUI.color = oldColor;
        GUI.matrix = oldMatrix;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        titleStyle.normal.textColor = Color.white;
        labelStyle.normal.textColor = Color.white;
        smallStyle.normal.textColor = Color.white;
    }

    private static void Label(Rect rect, string text, GUIStyle style, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.Label(rect, text, style);
        GUI.color = previous;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void UpdateWaves(float reference, float current)
    {
        const int width = 512;
        const int height = 160;
        if (waveTexture == null)
        {
            waveTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            waveTexture.filterMode = FilterMode.Bilinear;
            waveTexture.wrapMode = TextureWrapMode.Clamp;
            wavePixels = new Color32[width * height];
        }

        if (Mathf.Approximately(reference, drawnReference) && Mathf.Approximately(current, drawnOffset))
            return;

        drawnReference = reference;
        drawnOffset = current;
        Array.Clear(wavePixels, 0, wavePixels.Length);
        PaintWave(width, height, reference, Cyan);
        PaintWave(width, height, current, Amber);
        waveTexture.SetPixels32(wavePixels);
        waveTexture.Apply(false);
    }

    private void PaintWave(int width, int height, float phase, Color32 color)
    {
        for (int x = 0; x < width; x++)
        {
            float t = x / (width - 1f);
            int y = Mathf.RoundToInt(height * (0.5f - Mathf.Sin(
                t * Mathf.PI * 4f + (phase - 0.5f) * Mathf.PI * 2f) * 0.32f));
            for (int dy = -1; dy <= 1; dy++)
                wavePixels[(y + dy) * width + x] = color;
        }
    }

    public void Dispose()
    {
        if (waveTexture != null)
            UnityEngine.Object.Destroy(waveTexture);
        waveTexture = null;
        wavePixels = null;
    }
}
