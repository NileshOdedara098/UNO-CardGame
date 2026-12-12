using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Centralized UNO color palette, hex parser, and UI/sorting color helpers.
/// </summary>
public static class Colors
{
    public static readonly Color UnoRed = FromHex("FF5555");
    public static readonly Color UnoGreen = FromHex("55AA55");
    public static readonly Color UnoBlue = FromHex("5555FD");
    public static readonly Color UnoYellow = FromHex("FFAA00");
    public static readonly Color UnoWildGold = FromHex("FFD166");

    private static readonly Color IndicatorRed = new Color(0.89f, 0.22f, 0.21f, 1f);
    private static readonly Color IndicatorBlue = new Color(0.12f, 0.53f, 0.90f, 1f);
    private static readonly Color IndicatorGreen = new Color(0.26f, 0.63f, 0.28f, 1f);
    private static readonly Color IndicatorYellow = new Color(0.99f, 0.85f, 0.21f, 1f);

    /// <summary>
    /// Parses a 6- or 8-character hex string (with optional leading '#') into a Unity Color.
    /// </summary>
    public static Color FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new FormatException("Hex color string cannot be null or empty.");
        }

        string clean = hex.Trim();
        if (clean.StartsWith("#", StringComparison.Ordinal))
        {
            clean = clean.Substring(1);
        }

        if (clean.Length < 6)
        {
            throw new FormatException("Needs a string with a length of at least 6");
        }

        string r = clean.Substring(0, 2);
        string g = clean.Substring(2, 2);
        string b = clean.Substring(4, 2);
        string alpha = clean.Length >= 8 ? clean.Substring(6, 2) : "FF";

        return new Color(
            int.Parse(r, NumberStyles.HexNumber) / 255f,
            int.Parse(g, NumberStyles.HexNumber) / 255f,
            int.Parse(b, NumberStyles.HexNumber) / 255f,
            int.Parse(alpha, NumberStyles.HexNumber) / 255f);
    }

    /// <summary>
    /// Returns the canonical UNO theme color for a color name ("Red", "Green", "Blue", "Yellow", "Wild").
    /// Defaults to warm gold for Wild or unrecognized names.
    /// </summary>
    public static Color GetUnoColor(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName))
        {
            return UnoWildGold;
        }

        switch (colorName.Trim().ToLowerInvariant())
        {
            case "red":
                return UnoRed;
            case "green":
                return UnoGreen;
            case "blue":
                return UnoBlue;
            case "yellow":
                return UnoYellow;
            case "wild":
            default:
                return UnoWildGold;
        }
    }

    /// <summary>
    /// Maps an active UNO table color to the HUD indicator tint and validity flag.
    /// </summary>
    public static Color GetUnoIndicatorColor(string colorName, out bool isValid)
    {
        if (!string.IsNullOrWhiteSpace(colorName))
        {
            switch (colorName.Trim().ToLowerInvariant())
            {
                case "red":
                    isValid = true;
                    return IndicatorRed;
                case "blue":
                    isValid = true;
                    return IndicatorBlue;
                case "green":
                    isValid = true;
                    return IndicatorGreen;
                case "yellow":
                    isValid = true;
                    return IndicatorYellow;
            }
        }

        isValid = false;
        return Color.white;
    }

    /// <summary>
    /// Returns deterministic hand-sort ordering for UNO card colors (Red -> Green -> Blue -> Yellow -> Wild).
    /// </summary>
    public static int GetUnoColorSortOrder(string colorName, bool isWild)
    {
        if (string.Equals(colorName, "Red", StringComparison.OrdinalIgnoreCase)) return 0;
        if (string.Equals(colorName, "Green", StringComparison.OrdinalIgnoreCase)) return 1;
        if (string.Equals(colorName, "Blue", StringComparison.OrdinalIgnoreCase)) return 2;
        if (string.Equals(colorName, "Yellow", StringComparison.OrdinalIgnoreCase)) return 3;
        if (string.Equals(colorName, "Wild", StringComparison.OrdinalIgnoreCase) || isWild) return 4;
        return 5;
    }
}
