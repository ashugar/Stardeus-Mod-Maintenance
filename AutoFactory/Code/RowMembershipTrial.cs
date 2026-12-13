using System;
using Game.Data;

namespace AutoFactory
{
    // Diagnostic mirror only. The caller always uses the live catalog result.
    internal sealed class RowMembershipTrial
    {
        private const int Capacity = 131072;
        private const int Samples = 3;
        private struct Entry
        {
            internal Def Product;
            internal bool Member;
        }

        private Entry[] entries = Array.Empty<Entry>();
        private object domain;
        private int prior, expected, rows, hits, mismatches, attempts;
        private bool active;

        internal bool Begin(object registry, int size)
        {
            if (active || attempts >= Samples) return false;
            attempts++;
            if (registry == null || size < 0 || size > Capacity)
            {
                Clear();
                return false;
            }
            if (!ReferenceEquals(domain, registry)) Clear();
            if (entries.Length < size) Array.Resize(ref entries, size);
            domain = registry;
            expected = size;
            rows = hits = mismatches = 0;
            active = true;
            return true;
        }

        internal void Visit(Def product, bool member)
        {
            if (!active) return;
            if (rows >= expected) { Clear(); return; }
            ref var slot = ref entries[rows];
            if (rows < prior && ReferenceEquals(slot.Product, product))
            {
                hits++;
                if (slot.Member != member) mismatches++;
            }
            slot.Product = product;
            slot.Member = member;
            rows++;
        }

        internal string Finish(bool completed)
        {
            if (!active || !completed || rows != expected)
            {
                Clear();
                return "incomplete=true reason=interrupted-or-reset";
            }
            active = false;
            var removed = Math.Max(0, prior - rows);
            var result = "rows=" + rows + " hits=" + hits + " misses=" + (rows - hits)
                + " mismatches=" + mismatches + " added=" + Math.Max(0, rows - prior)
                + " removed=" + removed;
            if (removed > 0) Array.Clear(entries, rows, removed);
            prior = rows;
            if (attempts >= Samples) Clear();
            return result;
        }

        internal void Clear()
        {
            active = false;
            domain = null;
            entries = Array.Empty<Entry>();
            prior = 0;
        }
    }
}
