using System;

namespace AutoFactory
{
    // Product rows are ordered by their top/bottom offsets; category headers
    // occupy gaps between them. Touching an edge alone is not visibility.
    internal static class GoalViewportRange
    {
        internal static void Find(float[] tops, float[] bottoms,
            float viewportTop, float viewportBottom, out int first, out int end)
        {
            first = end = 0;
            if (tops.Length == 0 || viewportBottom <= viewportTop)
                return;
            var lo = 0;
            var hi = bottoms.Length;
            while (lo < hi)
            {
                var mid = lo + (hi - lo) / 2;
                if (bottoms[mid] <= viewportTop) lo = mid + 1;
                else hi = mid;
            }
            first = lo;
            hi = tops.Length;
            while (lo < hi)
            {
                var mid = lo + (hi - lo) / 2;
                if (tops[mid] < viewportBottom) lo = mid + 1;
                else hi = mid;
            }
            end = Math.Max(first, lo);
        }
    }
}
