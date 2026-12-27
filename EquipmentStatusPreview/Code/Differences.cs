using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Constants;
using Game.Input;
using Game.Systems.BodyParts;
using Game.Systems.Creatures;
using Game.Systems.Items;
using Game.Systems.Stats;
using Game.Utils;
using KL.Utils;
using Modifier = Game.Systems.Stats.StatModifier.ModifierType;

namespace Game.Systems.EquipmentStatusPreview {
    public sealed partial class PreviewSys {
        internal sealed class Differences {
            internal sealed class Row {
                public string Section, Fragment, Token, Display, Zero;
                public int Id;
                public Modifier? Kind;
                public float Value, Default;
                public bool Lower;
                public int Offset = -1;
                public bool Matches(Row other) => Section == other.Section && Id == other.Id && Kind == other.Kind;
            }

            readonly List<Row> rows = new();
            readonly string text;
            readonly StringBuilder prefix = new();

            internal static (string,string) Compare(ObjData current, ObjData option, BeingData wearer, List<ObjData> group) {
                var (low,high) = group == null ? (option,option) : Endpoints(group);
                bool single = current.Item.AttackMethods?.Length == 1 && high.Item.AttackMethods?.Length == 1;
                var baseline = new Differences(current,wearer,true,single);
                var best = new Differences(high,wearer,group == null,single);
                var right = best.Render(baseline,true);
                if (low.Quality != high.Quality)
                    right += "\n" + new Differences(low,wearer,false,single).Render(baseline,false);
                return (baseline.Render(null,true),right);
            }

            Differences(ObjData obj, BeingData wearer, bool origin, bool single) {
                var item = obj.Item;
                var q = obj.Quality;
                prefix.AppendLine().Append(T.NounQuality).Append(": ").Append(Units.Percentage(q,clamp:false));
                if (origin) {
                    var label = ItemOwnership.OriginLabel(obj,wearer);
                    if (!string.IsNullOrEmpty(label)) prefix.AppendLine().Append(label);
                }
                var body = new StringBuilder();
                item.AddInfo(body,q,false);
                text = body.ToString();
                Name = item.ItemName;
                if (item.AttackMethods != null) foreach (var attack in item.AttackMethods) {
                    var stats = new StatsAttack();
                    stats.FinalizeStats();
                    var data = attack;
                    data.ApplyToStats(stats,q);
                    string section = single ? "single" : "attack:" + data.Id;
                    foreach (var s in stats.FullStats) {
                        if (s == stats.AccuracyMax && data.IsMeleeRange) continue;
                        bool penetration = s == stats.ArmorPenetration;
                        if (penetration && s.Value <= 0) continue;
                        var row = Native(s,section);
                        row.Lower = s == stats.ChargeSec || s == stats.CooldownSec || s == stats.RangeMin;
                        if (s == stats.MoveSpeedMul && s.Value == 0) row.Value = 1;
                        if (single && penetration) row.Zero = s.Display(0);
                    }
                    if (data.RoboticDamageMul > 0 && data.RoboticDamageMul != 1) {
                        string value = $"x{data.RoboticDamageMul:0.##}";
                        string token = Texts.Accented(value);
                        rows.Add(new Row { Section=section+"/robot", Fragment=$"{GlyphMap.ArrowRight} {T.NounDamage} ({T.SpeciesTypeRobotic}): {token}",
                            Token=token, Display=value, Value=data.RoboticDamageMul, Default=1, Zero=single ? "x1" : null });
                    }
                }
                if (item.StatSources != null || item.StatModifiers != null || item.StatModifiersWhenShown != null) {
                    var stats = new StatsBeing();
                    if (item.StatSources != null) foreach (var source in item.StatSources) {
                        var s = stats.AllStats.FirstOrDefault(x => x.Id == source.StatId);
                        if (s == null) continue;
                        s.UpdateBase(source.Amount * Consts.QualityStatCurve.Evaluate(q));
                        Native(s,"source");
                    }
                    var mods = item.QualityAdjustedStatModifiers(q);
                    float cover = InventoryItemDef.WeakPointCoverOf(mods);
                    stats.ArmorDisplayCover = cover;
                    Modifiers(stats,mods,"normal",cover);
                    Modifiers(stats,item.QualityAdjustedStatModifiersWhenShown(q),"combat",cover);
                }
                // Core sorts source rows by localized text. Bind whole native fragments,
                // never parse labels, percentages, icons or decimal separators.
                var next = new Dictionary<string,int>();
                foreach (var row in rows) {
                    next.TryGetValue(row.Fragment,out int start);
                    int pos = text.IndexOf(row.Fragment,start,StringComparison.Ordinal);
                    if (pos < 0) continue;
                    next[row.Fragment] = pos + row.Fragment.Length;
                    row.Offset = pos + row.Fragment.Length - row.Token.Length;
                }
            }

            readonly string Name;
            Row Native(Stat stat, string section) {
                var value = stat.Display();
                var row = new Row { Section=section, Id=stat.Id, Value=stat.Value,
                    Lower=(stat.Flags & StatFlags.IsNegative)!=0, Fragment=GlyphMap.ArrowRight+" "+stat.StatString(),
                    Display=value, Token="<b>"+value+"</b>" };
                rows.Add(row);
                return row;
            }

            void Modifiers(StatsBeing stats, (int,StatModifier)[] mods, string section, float cover) {
                if (mods == null) return;
                foreach (var (id,mod) in mods) {
                    var stat = stats.AllStats.FirstOrDefault(x => x.Id == id);
                    if (stat == null) continue;
                    stat.UpdateBase(0);
                    var line = new StringBuilder();
                    mod.AppendInfo(line,stat,false,null,true,false);
                    var fragment = line.ToString();
                    int opening = fragment.IndexOf("<color=",StringComparison.Ordinal);
                    if (opening < 0) continue;
                    var row = new Row { Id=id, Section=section, Kind=mod.Type, Fragment=fragment,
                        Token=fragment.Substring(opening), Display=mod.DisplayValue(stat), Value=mod.Value,
                        Lower=(stat.Flags & StatFlags.IsNegative)!=0 };
                    if (mod.Type == Modifier.Adds || mod.Type == Modifier.AddsPercent) {
                        row.Zero = mod.CopyWithMul(0).DisplayValue(stat);
                        if (mod.Type == Modifier.Adds && ArmorProtection.IsArmorStat(id)) {
                            row.Value = ArmorProtection.Of(id,mod.Value,cover);
                            row.Zero = ArmorProtection.Display(id,0f,0f);
                        }
                    }
                    rows.Add(row);
                }
            }

            internal static string Paint(string value, float before, float after, bool lower, bool same) {
                if (same || before == after || float.IsNaN(before) || float.IsNaN(after)) return value;
                var color = (after > before) != lower ? "#78E895" : "#FF8585";
                return $"<color={color}><b>{value}</b></color>";
            }

            internal static string Highlight(Row row, List<Row> own, List<Row> other) {
                if (other == null || own.Count(row.Matches) != 1) return row.Display;
                var matches = other.Where(row.Matches).ToArray();
                if (matches.Length == 1) {
                    var old = matches[0];
                    return Paint(row.Display,old.Value,row.Value,row.Lower,old.Display == row.Display);
                }
                if (string.IsNullOrEmpty(row.Zero) || other.Any(x => x.Section == row.Section && x.Id == row.Id)) return row.Display;
                return Paint(row.Display,row.Default,row.Value,row.Lower,row.Zero == row.Display);
            }

            string Render(Differences baseline, bool name) {
                var body = new StringBuilder(text);
                foreach (var row in rows.OrderByDescending(x => x.Offset)) {
                    if (row.Offset < 0 || !row.Fragment.EndsWith(row.Token,StringComparison.Ordinal)) continue;
                    var value = Highlight(row,rows,baseline?.rows);
                    if (value == row.Display && !row.Kind.HasValue) continue;
                    body.Remove(row.Offset,row.Token.Length).Insert(row.Offset,value);
                }
                bool missing = false;
                if (baseline != null) foreach (var old in baseline.rows) {
                    if (old.Zero == null || old.Offset < 0 || old.Value == old.Default || old.Display == old.Zero ||
                        baseline.rows.Count(old.Matches) != 1 ||
                        rows.Any(x => x.Section == old.Section && x.Id == old.Id)) continue;
                    if (!missing) body.AppendLine().AppendLine().Append("<b>").Append(T.Missing).Append("</b>");
                    missing = true;
                    var label = old.Fragment.Substring(0,old.Fragment.Length-old.Token.Length);
                    body.AppendLine();
                    if (old.Section == "combat") body.Append('(').Append(T.NounCombat).Append(") ");
                    body.Append(label).Append(Paint(old.Zero,old.Value,old.Default,old.Lower,false));
                }
                return (name ? Name : "") + prefix.ToString() + body.ToString();
            }
        }
    }
}
