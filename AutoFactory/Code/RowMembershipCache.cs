using System;
using System.Collections.Generic;
using Game.Data;

namespace AutoFactory
{
    // A slot is proof of a previous negative lookup for exactly this reference.
    // No object IDs, ownership, minds, counts or positive answers are retained.
    internal sealed class RowMembershipCache
    {
        private const int Limit = 131072;
        private Def[] excluded = Array.Empty<Def>();
        private Def[] catalog = Array.Empty<Def>();
        private object registry;
        private ObjectIndexScope owner;
        private HashSet<Def> source;
        private int generation;
        private int length;
        private int cooldown;
        private int catalogChanges;

        internal long Hits { get; private set; }
        internal long Misses { get; private set; }
        internal long Fallbacks { get; private set; }

        internal Def[] Begin(object current, int size, HashSet<Def> products,
            ObjectIndexScope scope, int observed)
        {
            if (size > Limit || size <= 0 || products.Count > Limit)
            {
                Clear();
                Fallbacks++;
                return null;
            }
            if (!ReferenceEquals(current, registry) || !ReferenceEquals(owner, scope)
                || generation != observed || !ReferenceEquals(source, products))
            {
                Clear();
                owner = scope;
                generation = observed;
                source = products;
            }
            if (!SameCatalog(products))
            {
                if (length > 0) Array.Clear(excluded, 0, length);
                if (registry != null && ++catalogChanges >= 3) cooldown = 16;
                length = 0;
                registry = current;
                if (catalog.Length != products.Count) catalog = new Def[products.Count];
                products.CopyTo(catalog);
            }
            else catalogChanges = 0;
            if (cooldown > 0)
            {
                cooldown--;
                Fallbacks++;
                return null;
            }
            if (size > excluded.Length)
                Array.Resize(ref excluded, Math.Min(Limit, Math.Max(size, excluded.Length * 2)));
            if (size < length) Array.Clear(excluded, size, length - size);
            return excluded;
        }

        internal bool IsAttached(Def[] slots, HashSet<Def> products)
            => ReferenceEquals(slots, excluded) && ReferenceEquals(source, products)
                && SameCatalog(products);

        private bool SameCatalog(HashSet<Def> products)
        {
            if (catalog.Length != products.Count) return false;
            int i = 0;
            foreach (var def in products)
                if (!ReferenceEquals(catalog[i++], def)) return false;
            return true;
        }

        // Bound the cost of revalidating the catalog on member-heavy scans.
        internal void BackOff()
        {
            Array.Clear(excluded, 0, excluded.Length);
            length = 0;
            cooldown = 16;
            Fallbacks++;
        }

        internal void Finish(int rows, int hits)
        {
            Hits += hits;
            Misses += rows - hits;
            // Skip repeated write-heavy passes when a warm scan rarely hits.
            if (length > 0 && hits < Math.Min(rows, length) / 4)
            {
                Array.Clear(excluded, 0, rows);
                cooldown = 16;
                length = 0;
                return;
            }
            length = rows;
        }

        internal void Clear()
        {
            registry = null;
            owner = null;
            source = null;
            excluded = catalog = Array.Empty<Def>();
            length = cooldown = catalogChanges = 0;
        }
    }
}
