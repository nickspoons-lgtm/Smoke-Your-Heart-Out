using UnityEngine;

namespace SmokeYourHeartOut
{
    public static class Palette
    {
        public static readonly Color Soil = Hex("A7502E");
        public static readonly Color Furrow = Hex("5C241E");
        public static readonly Color Path = Hex("F0A83D");
        public static readonly Color LeafDark = Hex("075432");
        public static readonly Color Leaf = Hex("19AD49");
        public static readonly Color LeafLight = Hex("74D845");
        public static readonly Color Bud = Hex("62B93E");
        public static readonly Color Purple = Hex("C95CFF");
        public static readonly Color Cream = Hex("FFF1C9");
        public static readonly Color Gold = Hex("FFD21F");
        public static readonly Color Orange = Hex("FF641F");
        public static readonly Color Ink = Hex("082D2A");
        public static readonly Color Panel = Hex("075747");
        public static readonly Color PanelLight = Hex("087E63");
        public static readonly Color Sky = Hex("24D8FF");
        public static readonly Color SkyNight = Hex("17266F");
        public static readonly Color Hill = Hex("18C98A");
        public static readonly Color Barn = Hex("FF3D59");
        public static readonly Color BarnDark = Hex("8F2348");
        public static readonly Color Wood = Hex("91431F");
        public static readonly Color Metal = Hex("70BDB4");
        public static readonly Color Smoke = Hex("D9FFF1");
        public static readonly Color PoliceRed = Hex("FF295C");
        public static readonly Color PoliceBlue = Hex("287CFF");
        public static readonly Color Skin = Hex("BA7A4F");
        public static readonly Color Sun = Hex("FFF3A8");
        public static readonly Color Disabled = Hex("737B73");
        public static readonly Color WhiteModulator = Color.white;

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color result);
            return result;
        }
    }
}
