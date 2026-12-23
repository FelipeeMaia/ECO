using UnityEngine;

namespace Eco
{
    /// Estação morta, aço frio, um único sinal quente: o jogador. O Eco é a versão fria dele.
    public static class Palette
    {
        public static readonly Color Floor = Hex(0x3B3F48);
        public static readonly Color FloorAlt = Hex(0x444953);
        public static readonly Color Wall = Hex(0x232A3A);
        public static readonly Color Prop = Hex(0x8A7352);
        public static readonly Color Shadow = Hex(0x0C1118);
        public static readonly Color Player = Hex(0xF3E6CC);
        public static readonly Color Accent = Hex(0xFFB347);
        public static readonly Color Hostile = Hex(0xFF4B3A);
        public static readonly Color Echo = Hex(0x59F0D4);
        public static readonly Color Light = Hex(0xE8ECF2);

        static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}