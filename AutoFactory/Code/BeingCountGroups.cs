using System.Collections.Generic;
using Game.Data;
using Game.Systems.Creatures;

namespace AutoFactory
{
    // Refresh-scoped membership only: eligibility is read later in product order.
    internal sealed class BeingCountGroups
    {
        private static readonly List<BeingData> NoRecords = new();
        private readonly Dictionary<Def, List<BeingData>> groups = new();
        private readonly List<List<BeingData>> emptyLists = new();

        internal bool IsBuilt { get; private set; }

        internal void Build(Dictionary<uint, BeingData>.ValueCollection records,
            ISet<Def> products)
        {
            Clear();
            IsBuilt = true;
            if (records == null)
            {
                return;
            }
            foreach (var product in products)
            {
                List<BeingData> group;
                if (emptyLists.Count > 0)
                {
                    var last = emptyLists.Count - 1;
                    group = emptyLists[last];
                    emptyLists.RemoveAt(last);
                }
                else
                {
                    group = new List<BeingData>();
                }
                groups.Add(product, group);
            }
            foreach (var being in records)
            {
                var product = being?.Species?.Def;
                if (product != null && groups.TryGetValue(product, out var group))
                {
                    group.Add(being);
                }
            }
        }

        internal List<BeingData> GetRecords(Def product)
        {
            return groups.TryGetValue(product, out var group) ? group : NoRecords;
        }

        internal void Clear()
        {
            foreach (var group in groups.Values)
            {
                group.Clear();
                emptyLists.Add(group);
            }
            groups.Clear();
            IsBuilt = false;
        }
    }
}
