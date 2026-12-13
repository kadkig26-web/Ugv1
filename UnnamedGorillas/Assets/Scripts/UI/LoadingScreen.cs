using UnityEngine;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    const int Source = 64;
    static readonly int[] Levels = { 4, 8, 16, 32, 64 };

    RawImage art;
    RectTransform fill;
    Text status;
    Texture2D[] frames;
    float timer;
    float progress;
    float shown;
    int level = -1;
    float barWidth = 600f;

    public static LoadingScreen Create(Transform head)
    {
        GameObject go = new GameObject("LoadingScreen");
        go.transform.SetParent(head, false);
        go.transform.localPosition = new Vector3(0f, 0f, 1.7f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 0.0022f;

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(900f, 700f);

        LoadingScreen screen = go.AddComponent<LoadingScreen>();
        screen.Build(rt);
        return screen;
    }

    void Build(RectTransform root)
    {
        Rect(root, Vector2.zero, new Vector2(4000f, 3000f), new Color(0.04f, 0.05f, 0.07f));
        Rect(root, new Vector2(0f, 20f), new Vector2(860f, 640f), new Color(0.08f, 0.1f, 0.14f));

        Label(root, "UNNAMED GORILLAS", new Vector2(0f, 280f), 76, new Color(1f, 0.85f, 0.25f));
        Label(root, "FAN GAME", new Vector2(0f, 220f), 34, new Color(0.7f, 0.8f, 0.9f));

        frames = new Texture2D[Levels.Length];
        Color[] source = DrawGorilla();
        for (int i = 0; i < Levels.Length; i++) frames[i] = Downsample(source, Levels[i]);

        GameObject artGo = new GameObject("Art");
        artGo.transform.SetParent(root, false);
        art = artGo.AddComponent<RawImage>();
        RectTransform artRt = art.rectTransform;
        artRt.anchoredPosition = new Vector2(0f, 20f);
        artRt.sizeDelta = new Vector2(320f, 320f);

        Rect(root, new Vector2(0f, -200f), new Vector2(barWidth + 12f, 44f), new Color(0.35f, 0.35f, 0.4f));
        Rect(root, new Vector2(0f, -200f), new Vector2(barWidth, 32f), new Color(0.05f, 0.05f, 0.07f));
        RawImage fillImage = Rect(root, new Vector2(-barWidth / 2f, -200f), new Vector2(0f, 32f), new Color(0.3f, 0.9f, 0.35f));
        fillImage.rectTransform.pivot = new Vector2(0f, 0.5f);
        fill = fillImage.rectTransform;

        status = Label(root, "LOADING...", new Vector2(0f, -255f), 30, Color.white);
        SetLevel(0);
    }

    static RawImage Rect(RectTransform parent, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject("Rect");
        go.transform.SetParent(parent, false);
        RawImage img = go.AddComponent<RawImage>();
        img.texture = Texture2D.whiteTexture;
        img.color = color;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    static Text Label(RectTransform parent, string text, Vector2 pos, int size, Color color)
    {
        GameObject go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.font = UiFont.Get();
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(860f, 80f);
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    public void SetProgress(float p)
    {
        progress = Mathf.Clamp01(p);
    }

    public void Finish()
    {
        Destroy(gameObject);
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        int wanted = Mathf.Min(Levels.Length - 1, Mathf.FloorToInt(timer / 1.0f));
        if (wanted != level) SetLevel(wanted);

        shown = Mathf.MoveTowards(shown, progress, Time.unscaledDeltaTime * 0.6f);
        fill.sizeDelta = new Vector2(barWidth * shown, 32f);
        status.text = "LOADING... " + Mathf.RoundToInt(shown * 100f) + "%";
    }

    void SetLevel(int i)
    {
        level = i;
        art.texture = frames[i];
    }

    // ---------- pixel art ----------

    static Color[] DrawGorilla()
    {
        Color[] px = new Color[Source * Source];
        Color bg = new Color(0.1f, 0.14f, 0.2f);
        bool[] filled = new bool[px.Length];
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        Color fur = new Color(0.4f, 0.26f, 0.12f);
        Color darkFur = new Color(0.27f, 0.17f, 0.08f);
        Color skin = new Color(0.86f, 0.66f, 0.5f);
        Color skinLight = new Color(0.93f, 0.76f, 0.62f);

        Ellipse(px, filled, 12, 35, 7, 7, darkFur, true);
        Ellipse(px, filled, 52, 35, 7, 7, darkFur, true);
        Ellipse(px, filled, 12, 35, 4, 4, skinLight, false);
        Ellipse(px, filled, 52, 35, 4, 4, skinLight, false);
        Ellipse(px, filled, 32, 54, 10, 6, darkFur, true);
        Ellipse(px, filled, 32, 32, 21, 23, fur, true);
        Ellipse(px, filled, 32, 27, 14, 14, skin, false);
        Ellipse(px, filled, 32, 19, 10, 8, skinLight, false);

        for (int y = 36; y < 40; y++)
            for (int x = 19; x < 46; x++) px[y * Source + x] = darkFur;

        Ellipse(px, filled, 25, 32, 4, 4, Color.white, false);
        Ellipse(px, filled, 39, 32, 4, 4, Color.white, false);
        Ellipse(px, filled, 26, 32, 2, 2, Color.black, false);
        Ellipse(px, filled, 38, 32, 2, 2, Color.black, false);
        Ellipse(px, filled, 29, 23, 1, 2, darkFur, false);
        Ellipse(px, filled, 35, 23, 1, 2, darkFur, false);
        for (int x = 26; x <= 38; x++)
        {
            int y = 15 + (Mathf.Abs(x - 32) > 5 ? 1 : 0);
            px[y * Source + x] = darkFur;
        }

        Color[] outlined = (Color[])px.Clone();
        for (int y = 1; y < Source - 1; y++)
            for (int x = 1; x < Source - 1; x++)
            {
                int i = y * Source + x;
                if (filled[i]) continue;
                if (filled[i + 1] || filled[i - 1] || filled[i + Source] || filled[i - Source])
                    outlined[i] = new Color(0.05f, 0.03f, 0.02f);
            }
        return outlined;
    }

    static void Ellipse(Color[] px, bool[] filled, int cx, int cy, int rx, int ry, Color c, bool furry)
    {
        for (int y = cy - ry; y <= cy + ry; y++)
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                if (x < 0 || y < 0 || x >= Source || y >= Source) continue;
                float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                float d = dx * dx + dy * dy;
                if (d > 1f) continue;

                float light = 1.08f - 0.3f * (dx * -0.5f + dy * -0.5f + 0.5f) * 0.6f - 0.15f * d;
                float noise = furry ? 0.88f + 0.24f * Mathf.PerlinNoise(x * 0.35f, y * 0.35f) : 1f;
                float k = light * noise;
                px[y * Source + x] = new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
                if (furry || c != Color.black) filled[y * Source + x] = true;
            }
    }

    static Texture2D Downsample(Color[] source, int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        int block = Source / size;
        Color[] result = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.black;
                for (int by = 0; by < block; by++)
                    for (int bx = 0; bx < block; bx++)
                        sum += source[(y * block + by) * Source + (x * block + bx)];
                result[y * size + x] = sum / (block * block);
            }
        t.SetPixels(result);
        t.Apply();
        return t;
    }
}
