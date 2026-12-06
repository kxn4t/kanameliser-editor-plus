using System;

namespace Kanameliser.Editor.MAMaterialHelper.Common
{
    /// <summary>
    /// Bit width arithmetic for the synced Int parameter of a color menu.
    /// <para>
    /// A color menu uses one value per color, and value 0 always shows the base color: the base item
    /// selects it, or, when the menu has no base item, deselecting every color returns to it. So a menu
    /// showing N colors including the base uses N values. Two values fit in a Bool, which Modular Avatar
    /// picks on its own; more need an Int, which Modular Avatar 1.19+ can sync with 2 to 8 bits.
    /// </para>
    /// </summary>
    internal static class ParameterBitWidth
    {
        public const int MinIntBits = 2;
        public const int MaxIntBits = 8;

        /// <summary>Values a menu uses: its color items, plus 0 for the base color when no item selects it.</summary>
        public static int ValueCount(int colorItemCount, bool hasBaseItem)
        {
            return Math.Max(0, colorItemCount) + (hasBaseItem ? 0 : 1);
        }

        /// <summary>True when Modular Avatar makes the parameter a Bool (one bit), so a bit width does not apply.</summary>
        public static bool FitsInBool(int valueCount)
        {
            return valueCount <= 2;
        }

        /// <summary>
        /// Smallest Int bit width that holds <paramref name="valueCount"/> values (0 to valueCount - 1), at
        /// least <see cref="MinIntBits"/>. May exceed <see cref="MaxIntBits"/> when the menu has more than
        /// 256 values, which Modular Avatar rejects anyway.
        /// </summary>
        public static int RequiredIntBits(int valueCount)
        {
            int bits = MinIntBits;
            while (Capacity(bits) < valueCount) bits++;
            return bits;
        }

        /// <summary>Number of values an Int of <paramref name="bits"/> bits holds.</summary>
        public static int Capacity(int bits)
        {
            return 1 << bits;
        }
    }
}
