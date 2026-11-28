using UnityEngine;

// Арт-библия проекта в коде: единственный источник цвета.
// Neon-noir ночной город: холодный верх, тёплые фонари, неон как акцент.
// Любой материал, свет, фог и HUD берут цвет отсюда, не из литералов Color.
public static class Palette
{
    // земля и город
    public static readonly Color Asphalt = Hex("12161F");
    public static readonly Color Road = Hex("0C0F16");
    public static readonly Color Sidewalk = Hex("232833");
    public static readonly Color Curb = Hex("3A404E");
    public static readonly Color Wall = Hex("2A3040");
    public static readonly Color WallDark = Hex("1B2030");
    public static readonly Color Roof = Hex("141821");
    public static readonly Color GlassWarm = Hex("2B3B58");
    public static readonly Color GlassCool = Hex("40342B");
    public static readonly Color Prop = Hex("2A3A32");
    public static readonly Color Metal = Hex("171B24");
    public static readonly Color Shadow = Hex("080B12");
    public static readonly Color Concrete = Hex("333A49");
    public static readonly Color Wood = Hex("4A3A28");
    public static readonly Color LaneMark = Hex("B9A96A");
    public static readonly Color Bin = Hex("1B2419");
    public static readonly Color GlassDark = Hex("0D1220");

    // персонажи
    public static readonly Color Skin = Hex("D1AE8A");
    public static readonly Color PlayerShirt = Hex("2C3550");
    public static readonly Color PlayerPants = Hex("171C28");
    public static readonly Color PlayerBoots = Hex("0E1118");
    public static readonly Color PlayerHair = Hex("14100E");
    public static readonly Color CopShirt = Hex("27408B");
    public static readonly Color CopShirtB = Hex("2C4A6E");
    public static readonly Color CopShirtC = Hex("1E3358");
    public static readonly Color CopPants = Hex("141A2C");
    public static readonly Color CopBoots = Hex("0B0D13");

    // свет
    public static readonly Color Moon = Hex("A9BEE8");
    public static readonly Color Fill = Hex("48628F");
    public static readonly Color AmbientSky = Hex("1B2338");
    public static readonly Color AmbientEquator = Hex("12161F");
    public static readonly Color AmbientGround = Hex("0B0E16");
    public static readonly Color Fog = Hex("0E1526");
    public static readonly Color SkyTint = Hex("1A2236");
    public static readonly Color SkyGround = Hex("07090F");

    // акценты и свечение
    public static readonly Color LampWarm = Hex("FFB03A");
    public static readonly Color WindowWarm = Hex("FFC46A");
    public static readonly Color WindowCool = Hex("86B4FF");
    public static readonly Color NeonCyan = Hex("22D3EE");
    public static readonly Color NeonMagenta = Hex("FF3D7F");
    public static readonly Color NeonViolet = Hex("8B5CF6");
    public static readonly Color NeonGreen = Hex("5CE08A");
    public static readonly Color NeonCool = Hex("3E7BFF");
    public static readonly Color Headlight = Hex("FFF0D4");
    public static readonly Color Tail = Hex("FF2A22");
    public static readonly Color Alarm = Hex("FF3B2F");

    // машины
    public static readonly Color CarRed = Hex("52171A");
    public static readonly Color CarBlue = Hex("14243F");
    public static readonly Color CarSilver = Hex("8C8F96");
    public static readonly Color CarGreen = Hex("173328");
    public static readonly Color CarGold = Hex("6B5A19");
    public static readonly Color CarGraphite = Hex("33363C");

    // редкость добычи
    public static readonly Color RarityCommon = Hex("BFC4D4");
    public static readonly Color RarityUncommon = Hex("4CE08A");
    public static readonly Color RarityRare = Hex("4099FF");
    public static readonly Color RarityEpic = Hex("B259FF");
    public static readonly Color RarityLegendary = Hex("FF8C26");
    public static readonly Color Opened = Hex("40FF74");

    // интерфейс
    public static readonly Color HudPanel = Hex("05070B");
    public static readonly Color HudText = Hex("EDF2FF");
    public static readonly Color HudDim = Hex("8C97AD");
    public static readonly Color HudAccent = Hex("FFB03A");
    public static readonly Color HudGood = Hex("4FD98A");
    public static readonly Color HudBad = Hex("FF5A4A");

    public static Color Hex(string hex)
    {
        int r = System.Convert.ToInt32(hex.Substring(0, 2), 16);
        int g = System.Convert.ToInt32(hex.Substring(2, 2), 16);
        int b = System.Convert.ToInt32(hex.Substring(4, 2), 16);
        return new Color(r / 255f, g / 255f, b / 255f, 1f);
    }

    public static Color Alpha(Color c, float a)
    {
        return new Color(c.r, c.g, c.b, a);
    }
}
