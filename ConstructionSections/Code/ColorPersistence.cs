using System;

namespace Game.Systems.ConstructionSections
{
  public sealed partial class BuildMenuSectionsSys
  {
    private static void ReportColorPreferences()
    {
      try
      {
        var totals = ColorAudit.Count(The.Prefs.Data.Strings);
        ProcessHookLifecycle.SafeInfo("[ConstructionSections] Global color overrides in memory: " + totals.valid);
        if (totals.invalid > 0)
          ProcessHookLifecycle.SafeWarn("[ConstructionSections] Invalid stored colors ignored: " + totals.invalid);
      }
      catch (Exception error)
      {
        ReportFailure("Color preference inspection", error);
      }
    }

    private static bool CommitColorPreferences(ColorDraft draft, out bool incomplete)
    {
      incomplete = false;
      if (!draft.Dirty)
        return true;
      int writes = 0, removed = 0;
      bool reset = false;
      string step = "read";
      try
      {
        var batch = new PreferenceBatch<string>();
        draft.Apply(prefix =>
        {
          step = "stage reset";
          if (!prefix.StartsWith(Palette.Root, StringComparison.Ordinal))
            throw new InvalidOperationException();
          var entries = The.Prefs.Data.Strings;
          if (entries != null)
          foreach (var key in entries.Keys)
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
              batch.Put(key, null);
              removed++;
            }
          reset |= prefix == Palette.Root;
        }, (key, value) =>
        {
          step = "stage write";
          batch.Put(key, value);
          writes++;
        }, () =>
        {
          step = "commit";
          PreferenceWrites.Commit(batch);
        });
        ProcessHookLifecycle.SafeInfo(ColorAudit.Outcome(batch.Count, writes, removed, reset));
        return true;
      }
      catch (Exception error)
      {
        incomplete = error is AggregateException;
        ReportFailure("Color " + step + (incomplete ? " (rollback incomplete)" : " (draft retained)"), error);
        return false;
      }
    }
  }
}
