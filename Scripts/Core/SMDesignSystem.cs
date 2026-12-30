using UnityEngine;

/// <summary>
/// SiliconMind AI — Design System
/// Single source of truth for all colours, font sizes, spacing, animation timings.
/// </summary>
public static class SMDesign
{
    public static class Color
    {
        public static readonly Color32 BgPrimary       = new Color32(10,  14,  26,  255);
        public static readonly Color32 BgSecondary     = new Color32(15,  22,  35,  255);
        public static readonly Color32 BgCard          = new Color32(17,  24,  40,  255);
        public static readonly Color32 BgPanel         = new Color32(13,  19,  31,  255);
        public static readonly Color32 BgSurface       = new Color32(22,  32,  50,  255);
        public static readonly Color32 BorderSubtle    = new Color32(255, 255, 255, 18);
        public static readonly Color32 BorderActive    = new Color32(29,  127, 229, 120);
        public static readonly Color32 BorderFocus     = new Color32(29,  127, 229, 255);
        public static readonly Color32 AccentBlue      = new Color32(29,  127, 229, 255);
        public static readonly Color32 AccentBlueBright= new Color32(0,   194, 255, 255);
        public static readonly Color32 AccentBlueHover = new Color32(50,  145, 240, 255);
        public static readonly Color32 AccentBlueDim   = new Color32(29,  127, 229, 40);
        public static readonly Color32 StatusGreen     = new Color32(0,   194, 168, 255);
        public static readonly Color32 StatusOrange    = new Color32(255, 107, 53,  255);
        public static readonly Color32 StatusRed       = new Color32(239, 68,  68,  255);
        public static readonly Color32 StatusYellow    = new Color32(245, 158, 11,  255);
        public static readonly Color32 TextPrimary     = new Color32(255, 255, 255, 255);
        public static readonly Color32 TextSecondary   = new Color32(148, 163, 184, 255);
        public static readonly Color32 TextMuted       = new Color32(71,  85,  105, 255);
        public static readonly Color32 TextBlue        = new Color32(96,  165, 250, 255);
        public static readonly Color32 TextGreen       = new Color32(52,  211, 153, 255);
        public static readonly Color32 SiliconGreen    = new Color32(22,  90,  45,  255);
        public static readonly Color32 SiliconGreenAlt = new Color32(19,  78,  38,  255);
        public static readonly Color32 Transparent     = new Color32(0,   0,   0,   0);
    }

    public static class Anim
    {
        public const float Fast   = 0.15f;
        public const float Normal = 0.25f;
        public const float Slow   = 0.4f;
        public const float Pulse  = 2.0f;
    }

    public static UnityEngine.Color C(Color32 c32) =>
        new UnityEngine.Color(c32.r/255f, c32.g/255f, c32.b/255f, c32.a/255f);
}
