using System;
namespace Game.Systems.ConstructionSections
{
  internal static class TabCommit
  {
    internal static void Write(string saved, Func<string> read, Action<string> set, Action save)
    {
      var prior = read();
      try
      {
        set(saved);
        if (read() != saved)
          throw new InvalidOperationException("Tab settings readback failed");
        save();
      }
      catch
      {
        set(prior);
        throw;
      }
    }
  }
}
