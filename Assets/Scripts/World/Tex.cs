using UnityEngine;

// Процедурные текстуры: фасады с горящими окнами и зерно асфальта.
// Никаких ассетов — текстуры рисуются в рантайме, поэтому правило «город из кода» цело.
public static class Tex
{
    static Texture2D facadeWarm;
    static Texture2D facadeCool;
    static Texture2D asphalt;
    static Texture2D[] variants;

    public static Texture2D FacadeWarm
    {
        get
        {
            if (facadeWarm == null) facadeWarm = Facade(Palette.Wall,
                Palette.WindowWarm, Palette.GlassWarm, 0.34f, 13);
            return facadeWarm;
        }
    }

    public static Texture2D FacadeCool
    {
        get
        {
            if (facadeCool == null) facadeCool = Facade(Palette.WallDark,
                Palette.WindowCool, Palette.WindowWarm, 0.42f, 13);
            return facadeCool;
        }
    }

    public static Texture2D Asphalt
    {
        get
        {
            if (asphalt == null) asphalt = Grain(256, Palette.Asphalt, Palette.Shadow, 14f);
            return asphalt;
        }
    }

    // Четыре варианта фасада: разная плотность окон, разные оттенки и размер сетки,
    // чтобы улица не выглядела одной текстурой на всех домах.
    public static Texture2D FacadeVariant(int index)
    {
        if (variants == null) variants = new Texture2D[4];

        int i = Mathf.Abs(index) % variants.Length;
        if (variants[i] != null) return variants[i];

        Color wall = i % 2 == 0 ? Palette.Wall : Palette.WallDark;
        Color primary = i < 2 ? Palette.WindowWarm : Palette.WindowCool;
        Color secondary = i < 2 ? Palette.WindowCool : Palette.WindowWarm;

        float litChance = 0.24f + 0.07f * i;
        int cell = i == 3 ? 21 : 13;

        variants[i] = Facade(wall, primary, secondary, litChance, cell);
        return variants[i];
    }

    // ---------- фасад ----------
    public static Texture2D Facade(Color wall, Color warm, Color cool, float litChance, int cell)
    {
        const int size = 256;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];

        // стена с лёгким зерном
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                px[y * size + x] = wall * (0.85f + n * 0.3f);
            }
        }

        // сетка окон
        int cols = size / cell;
        int rows = size / cell;

        for (int cy = 0; cy < rows; cy++)
        {
            for (int cx = 0; cx < cols; cx++)
            {
                bool lit = Random.value < litChance;
                Color c = Random.value < 0.72f ? warm : cool;

                if (!lit) c = wall * 0.45f;

                int pad = Mathf.Max(2, cell / 6);
                int w = cell - pad * 2;

                for (int y = 0; y < w; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int px0 = cx * cell + pad + x;
                        int py0 = cy * cell + pad + y;
                        if (px0 >= size || py0 >= size) continue;

                        float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, w - 1 - y)) / 2f);
                        px[py0 * size + px0] = c * (0.75f + 0.25f * edge);
                    }
                }
            }
        }

        t.SetPixels(px);
        t.Apply(true, false);
        return t;
    }

    // ---------- зерно (асфальт, бетон) ----------
    public static Texture2D Grain(int size, Color a, Color b, float scale)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;

        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x / scale, y / scale);
                float n2 = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                px[y * size + x] = Color.Lerp(a, b, Mathf.Clamp01(n * 0.7f + n2 * 0.3f));
            }
        }

        t.SetPixels(px);
        t.Apply(true, false);
        return t;
    }
}
