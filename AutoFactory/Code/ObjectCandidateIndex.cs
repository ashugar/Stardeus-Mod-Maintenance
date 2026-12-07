using System;
using System.Collections;
using System.Collections.Generic;
using Game.Data;
using Game.Systems.Items;

namespace AutoFactory
{
    // Membership only. Ownership must always be read by the caller in this order.
    internal sealed class ObjectCandidateIndex
    {
        private Dictionary<uint, ObjData> registry;
        private ISet<Def> products;
        private IEnumerator version;
        private uint lastId;
        private int count;
        private uint[] ids = Array.Empty<uint>();
        private bool resetUnsupported;
        private bool isBuilt;
        private int consecutiveSeeds;

        internal long Seeds { get; private set; }
        internal long Reuses { get; private set; }
        internal long SeedRows { get; private set; }
        internal long CandidateVisits { get; private set; }
        internal long Fallbacks { get; private set; }
        internal long AdaptiveFallbacks { get; private set; }

        internal bool TryGetCandidates(Dictionary<uint, ObjData> current,
            ISet<Def> catalog, uint currentLastId, bool supported,
            out uint[] candidates)
        {
            candidates = Array.Empty<uint>();
            if (!supported || resetUnsupported || current == null || catalog == null)
            {
                Fallbacks++;
                ClearMembership();
                consecutiveSeeds = 0;
                return false;
            }

            var sameDomain = ReferenceEquals(registry, current)
                && ReferenceEquals(products, catalog);
            if (!sameDomain)
            {
                consecutiveSeeds = 0;
            }
            var unchanged = sameDomain
                && lastId == currentLastId && count == current.Count
                && IsVersionCurrent();
            if (unchanged && isBuilt)
            {
                Reuses++;
                consecutiveSeeds = 0;
                CandidateVisits += ids.Length;
                candidates = ids;
                return true;
            }

            ClearMembership();
            IEnumerator token = current.GetEnumerator();
            try
            {
                token.Reset();
            }
            catch (NotSupportedException)
            {
                resetUnsupported = true;
                Fallbacks++;
                return false;
            }
            // Continuous mutations can make reseeding more expensive than the
            // original scan. Keep only a cheap version probe after three seeds
            // without reuse; one quiet callback permits another seed.
            if (!unchanged && consecutiveSeeds >= 3)
            {
                registry = current;
                products = catalog;
                lastId = currentLastId;
                count = current.Count;
                version = token;
                AdaptiveFallbacks++;
                Fallbacks++;
                return false;
            }
            var selected = new List<uint>();
            foreach (var obj in current.Values)
            {
                SeedRows++;
                if (obj?.Def == null || !catalog.Contains(obj.Def))
                {
                    continue;
                }
                // Core's identity invariant is required for resolving a value by ID.
                if (!current.TryGetValue(obj.Id, out var resolved)
                    || !ReferenceEquals(obj, resolved))
                {
                    Fallbacks++;
                    return false;
                }
                selected.Add(obj.Id);
            }
            token.Reset();
            registry = current;
            products = catalog;
            lastId = currentLastId;
            count = current.Count;
            version = token;
            ids = selected.ToArray();
            isBuilt = true;
            consecutiveSeeds++;
            Seeds++;
            CandidateVisits += ids.Length;
            candidates = ids;
            return true;
        }

        // Match Dictionary enumeration failure after a callback changes membership.
        // Never repeat ownership getters to try to repair a partially evaluated map.
        internal void ValidateUnchanged(uint currentLastId)
        {
            if (!isBuilt || registry == null || lastId != currentLastId
                || count != registry.Count || !IsVersionCurrent())
            {
                ClearMembership();
                throw new InvalidOperationException(
                    "Object registry changed during inventory counting.");
            }
        }

        private bool IsVersionCurrent()
        {
            try
            {
                version?.Reset();
                return version != null;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                resetUnsupported = true;
                return false;
            }
        }

        private void ClearMembership()
        {
            registry = null;
            products = null;
            version = null;
            ids = Array.Empty<uint>();
            lastId = 0;
            count = 0;
            isBuilt = false;
        }

        internal void Clear()
        {
            ClearMembership();
            resetUnsupported = false;
            consecutiveSeeds = 0;
        }
    }
}
