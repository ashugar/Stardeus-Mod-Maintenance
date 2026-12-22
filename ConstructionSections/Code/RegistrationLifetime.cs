using System;
using Game.Data;

namespace Game.Systems.ConstructionSections
{
  // One current Core runtime. The ticket never roots a GameState. A replacement system
  // for the same GameState takes over without invalidating early consumer registrations.
  internal sealed class RegistrationLifetime
  {
    private static RegistrationLifetime current;
    private readonly WeakReference<GameState> source;
    private RegistrationLifetime(GameState state)
    {
      source = new WeakReference<GameState>(state);
    }

    internal static RegistrationLifetime Begin(GameState state)
    {
      if (state == null)
        throw new ArgumentNullException(nameof(state));
      if (current != null && current.source.TryGetTarget(out var old) && !ReferenceEquals(old, state))
        current.End();
      return current = new RegistrationLifetime(state);
    }

    internal void End()
    {
      if (!ReferenceEquals(current, this))
        return;
      current = null;
      if (source.TryGetTarget(out var state))
        SectionApi.ClearWorld(state);
    }
  }

  public static partial class SectionApi
  {
    internal static void ClearWorld(GameState state)
    {
      shared.Remove(state);
      worlds.Remove(state);
      codeTabs.Remove(state);
      JsonSections.Clear(state);
      SelectorCatalog.Clear(state);
    }
  }
}

