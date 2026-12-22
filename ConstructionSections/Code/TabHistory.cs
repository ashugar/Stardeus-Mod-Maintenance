using System;
using System.Globalization;
using System.Text;

namespace Game.Systems.ConstructionSections
{
  internal sealed class TabHistory
  {
    internal const string Key = "ConstructionSections.UI.TabView.v2";
    internal const string LegacyKey = "ConstructionSections.UI.TabView.v1";
    internal readonly float PinnedFraction;
    internal readonly string Id;
    internal readonly float Fraction;
    internal TabHistory(string id, float fraction, float pinned = 0)
    {
      Id = id;
      PinnedFraction = pinned >= 0 && pinned <= 1 ? pinned : 0;
      Fraction = float.IsNaN(fraction) || float.IsInfinity(fraction) ? 0 : Math.Min(1, Math.Max(0, fraction));
    }
    // The native button callback re-enters pager binding and clears pending scroll.
    // Restore only after the callback confirms this is still the same menu and target.
    internal static float? AfterClick(float? previous, bool sameMenu, string expected, string actual, bool filtering) =>
      sameMenu && !filtering && expected == actual ? previous : null;
    internal string Save() => Convert.ToBase64String(Encoding.UTF8.GetBytes(Id)) + "." + Fraction.ToString("R", CultureInfo.InvariantCulture) + "," + PinnedFraction.ToString("R", CultureInfo.InvariantCulture);
    internal static TabHistory Read(string raw)
    {
      if (string.IsNullOrEmpty(raw))
        return null;
      var parts = raw.Split(',');
      float pinned = 0;
      if (parts.Length > 2 || (parts.Length == 2 && (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out pinned) || !(pinned >= 0 && pinned <= 1))))
        return null;
      raw = parts[0];
      int i = raw.IndexOf('.');
      if (i <= 0 || !float.TryParse(raw.Substring(i + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out float f)
        || !(f >= 0 && f <= 1))
        return null;
      try
      {
        var id = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(raw.Substring(0, i)));
        return string.IsNullOrEmpty(id) ? null : new TabHistory(id, f, pinned);
      }
      catch (FormatException) { return null; }
      catch (DecoderFallbackException) { return null; }
    }
    // Core keeps native selections itself. A shortcut has no Core category on reopen.
    internal bool Resume(string requested, string loaded, bool filtering, bool visible, bool shortcut) =>
      !filtering && visible && loaded != Id && (requested == null || (requested == Id && shortcut)) && loaded == "Floors";
  }
}
