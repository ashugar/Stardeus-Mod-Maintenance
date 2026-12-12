namespace Game.Components
{
  // Pure transient sampler. No entity/world/static registry and no serialized pose state.
  internal sealed class ConvorMotionSample
  {
    internal const string GroundRoot = "Beings/Bodies/Convor/[N]Body01";
    internal const string FlightRoot = "Beings/Convor/Flight/Body01";
    internal static bool InitialFields(string root, float scale, float defaultScale,
      bool sameOffset, string filter, string defaultFilter) =>
      (root == GroundRoot || root == FlightRoot) && sameOffset
      && (scale == defaultScale || root == FlightRoot && scale == 1.4f)
      && (filter == defaultFilter || filter == null && root == FlightRoot);
    internal static int FilterHash(string filter) => string.IsNullOrEmpty(filter) ? -1 : 0;
    private bool anchored, flying;
    private float x, y;
    private long movedTick = long.MinValue, observedTick = long.MinValue;
    internal void Reset() { anchored = flying = false; movedTick = observedTick = long.MinValue; }
    internal bool Observe(long tick, float px, float py, bool eligible)
    {
      if (float.IsNaN(px) || float.IsInfinity(px) || float.IsNaN(py) || float.IsInfinity(py))
      { Reset(); return false; }
      if (!anchored || tick < observedTick)
      { x = px; y = py; anchored = true; flying = false; movedTick = long.MinValue; }
      var dx = px - x; var dy = py - y; var distanceSquared = dx * dx + dy * dy;
      x = px; y = py; observedTick = tick;
      // More than half a tile in one observation is ambiguous teleport/jump, not gait.
      if (!eligible || distanceSquared > 0.25f)
      { flying = false; movedTick = long.MinValue; return false; }
      if (distanceSquared > 0.00000001f) { flying = true; movedTick = tick; }
      else if (movedTick == long.MinValue || tick - movedTick > 1) flying = false;
      return flying;
    }
  }
}



