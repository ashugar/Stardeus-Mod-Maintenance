using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Systems.UIUX;
using Entry = Game.Systems.UIUX.BuildMenuGroups.Entry;

namespace Game.Systems.ConstructionSections
{
  public enum IconSort
  {
    Default, Native, Alphabetical, DefinitionOrder, DefinitionId, SourceMod, ResearchProgression
  }

  public static partial class SectionApi
  {
    internal static void SetSort(Section section, IconSort mode, IEnumerable<string> ids)
    {
      section.Sort = mode;
      if (mode != IconSort.DefinitionOrder)
        return;
      section.Ranks = new Dictionary<string, int>(StringComparer.Ordinal);
      foreach (var id in ids)
        section.Ranks.Add(id, section.Ranks.Count);
    }

    // Order buttons, never the list of choices inside a Core variant selector.
    internal static List<Entry> Ordered(Section section, List<Def> defs, bool shortcut)
    {
      if (shortcut && section.Sort == IconSort.Native)
        defs = defs.OrderBy(d => d, Def.NameComparer).ToList();
      var items = BuildMenuGroups.Collapse(defs);
      Def First(Entry e) => e.Group == null ? e.Def : e.Members[0];
      int Rank(Def d) => section.Ranks.TryGetValue(d.Id, out int rank) ? rank : int.MaxValue;
      int Depth(Def d) => d.Researchable == null ? 0 :
        d.Researchable.NodeDepth < 0 ? int.MaxValue : d.Researchable.NodeDepth;
      int Minimum(Entry e, Func<Def, int> score) => e.Group == null ? score(e.Def) : e.Members.Min(score);
      IOrderedEnumerable<Entry> sorted;
      switch (section.Sort)
      {
        case IconSort.Native:
          return items;
        case IconSort.Alphabetical:
          sorted = items.OrderBy(First, Def.NameComparer);
          break;
        case IconSort.DefinitionOrder:
          sorted = items.OrderBy(e => Minimum(e, Rank));
          break;
        case IconSort.DefinitionId:
          sorted = items.OrderBy(e => First(e).Id, StringComparer.Ordinal);
          break;
        case IconSort.SourceMod:
          sorted = items.OrderBy(e => First(e).IsCoreMod ? "" : First(e).ModId, StringComparer.Ordinal);
          break;
        case IconSort.ResearchProgression:
          sorted = items.OrderBy(e => Minimum(e, Depth));
          break;
        default:
          return items;
      }
      return sorted.ThenBy(e => First(e).Id, StringComparer.Ordinal).ToList();
    }

    public static bool RegisterSelection(GameState state, string owner, string id, int order, string translationKey,
      string fallback, SectionSelector include, SectionSelector exclude = null, IconSort sort = IconSort.Default) =>
      SelectSection(state, owner, null, id, order, translationKey, fallback, include, exclude, sort).Success;

    public static bool RegisterTabSelection(GameState state, string owner, string tabId, string id, int order,
      string translationKey, string fallback, SectionSelector include, SectionSelector exclude = null,
      IconSort sort = IconSort.Default) =>
      TryRegisterTabSelection(state, owner, tabId, id, order, translationKey, fallback, include, exclude, sort).Success;

    public static RegistrationResult TryRegisterTabSelection(GameState state, string owner, string tabId, string id,
      int order, string translationKey, string fallback, SectionSelector include, SectionSelector exclude = null,
      IconSort sort = IconSort.Default) =>
      TabInput(state, owner, tabId) != RegistrationCode.Success ? new RegistrationResult(TabInput(state, owner, tabId)) :
      SelectSection(state, owner, tabId, id, order, translationKey, fallback, include, exclude, sort);

    public static bool RegisterGroup(GameState state, string owner, string id, int order, string translationKey,
      string fallback, string buildGroup) =>
      RegisterSelection(state, owner, id, order, translationKey, fallback, new SectionSelector { BuildGroups = new[] { buildGroup } });

    public static bool RegisterTabGroup(GameState state, string owner, string tabId, string id, int order,
      string translationKey, string fallback, string buildGroup) =>
      RegisterTabSelection(state, owner, tabId, id, order, translationKey, fallback,
        new SectionSelector { BuildGroups = new[] { buildGroup } });

    private static RegistrationResult SelectSection(GameState state, string owner, string tabId, string id, int order,
      string translationKey, string fallback, SectionSelector include, SectionSelector exclude, IconSort sort)
    {
      if (state == null)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidGameState));
      if (string.IsNullOrWhiteSpace(owner))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidOwner));
      if (string.IsNullOrWhiteSpace(id))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidSection));
      if (string.IsNullOrWhiteSpace(fallback))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidTitle));
      if (include == null)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidSelector));
      if (!Enum.IsDefined(typeof(IconSort), sort))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidSort));
      if (tabId != null && (!codeTabs.TryGetValue(state, out var declared) || !declared.ContainsKey((owner, tabId))))
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.MissingTab));
      List<string> ids;
      try
      {
        ids = SelectorCatalog.Resolve(state, tabId == null ? owner : null, null, include, exclude);
      }
      catch (System.IO.InvalidDataException) { return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.InvalidSelector)); }
      catch (Exception) { return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.CatalogUnavailable)); }
      if (ids.Count == 0)
        return RejectedClaim(null, null, new RegistrationResult(RegistrationCode.NoMatches));
      var result = tabId == null ? TryRegister(state, owner, id, order, translationKey, fallback, ids)
        : TryRegisterTabSection(state, owner, tabId, id, order, translationKey, fallback, ids);
      if (result.Success)
        SetSort(tabId == null ? Find(state, ids[0]) :
        codeTabs.GetOrCreateValue(state)[(owner, tabId)].Entries[ids[0]], sort, ids);
      return result;
    }
  }
}
