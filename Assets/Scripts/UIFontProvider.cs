using UnityEngine;

public static class UIFontProvider
{
    private static Font cachedRegular;
    private static Font cachedBold;

    public static Font GetFont(bool bold = false)
    {
        if (bold)
        {
            if (cachedBold == null)
            {
                cachedBold = Resources.Load<Font>("Fonts/PixelifySans-Bold");
            }
            if (cachedBold != null) return cachedBold;
        }

        if (cachedRegular == null)
        {
            cachedRegular = Resources.Load<Font>("Fonts/PixelifySans-Regular");
        }
        if (cachedRegular != null) return cachedRegular;

        Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fallback == null) fallback = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return fallback;
    }
}
