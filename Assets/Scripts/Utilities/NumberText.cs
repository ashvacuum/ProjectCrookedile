using System.Globalization;

namespace Crookedile.Utilities
{
    /// <summary>
    /// Big numbers as short text. In full with commas below a million ("150,000"), then in millions with at most
    /// two decimals ("1.25M"), so an amount never needs more room than "999,999".
    /// ponytail: every language gets English grouping; take the culture as an argument once a translation needs its own.
    /// </summary>
    public static class NumberText
    {
        private const int Million = 1_000_000;

        /// <summary>Millions are cut, not rounded, so a wallet never reads as holding more than it does.</summary>
        public static string Short(int value) =>
            value > -Million && value < Million
                ? value.ToString("#,0", CultureInfo.InvariantCulture)
                : (value / (Million / 100) / 100m).ToString("#,0.##", CultureInfo.InvariantCulture) + "M";

        /// <summary>An amount of Funds: "₱150,000", "₱1.25M", "-₱20,000".</summary>
        public static string Pesos(int value) => value < 0 ? "-₱" + Short(value).Substring(1) : "₱" + Short(value);
    }
}
