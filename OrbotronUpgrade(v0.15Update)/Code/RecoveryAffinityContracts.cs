using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        internal partial void AffinitiesAndAbilities()
        {
            Affinities();
            Abilities();
        }
        private void Affinities()
        {
            Type affinities = T("Game.Systems.Mental.JobAffinities"), slot = T("Game.Systems.Mental.JobSlot"),
                job = T("Game.Systems.Mental.JobType"), adjustment = T("Game.Systems.Mental.SkillAdjustment"),
                mind = T("Game.Systems.Mental.Mind");
            var contains = MS(affinities, "Contains", typeof(bool), job.MakeArrayType(), job);
            var apply = MS(affinities, "Apply", typeof(void), slot, adjustment.MakeArrayType(),
                job.MakeArrayType(), job.MakeArrayType(), typeof(object));
            var combined = MS(affinities, "ApplyToNewSlot", typeof(void), slot);
            var flags = F(slot, "Flags"); var jobField = F(slot, "Job"); var hash = F(job, "IdHash");
            int loves = (int)Game.Systems.Mental.JobAffinityFlags.Loves;
            int incapable = (int)Game.Systems.Mental.JobAffinityFlags.Incapable;
            int clearLoves = byte.MaxValue & ~loves;
            var ci = new RecoveryIl(contains); var cf = new RecoveryFlow(ci);
            Only(ci, cf, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            RecoveryLoopProof.Verify(ci, cf);
            var items=new List<RecoveryValue>();
            foreach(var condition in cf.Paths.SelectMany(p=>p.Conditions))
                foreach(var value in MembershipValues(condition.Value).Where(v=>v.Kind=="iteration-element"&&
                    v.Inputs.Length==2&&v.Inputs[0].Same(A(0))))
                    if(!items.Any(old=>old.Same(value)))items.Add(value);
            ci.Require(items.Count==1,"membership requires one exact proved traversal item");
            var element=items[0];
            var membershipEntry=new RecoveryValue("blt",null,N(0),new RecoveryValue("convert","conv.i4",
                new RecoveryValue("length",null,A(0))));
            var next=new RecoveryValue("blt",null,new RecoveryValue("add",null,element.Inputs[1],N(1)),
                new RecoveryValue("convert","conv.i4",new RecoveryValue("length",null,A(0))));
            var match=RecoveryBooleanProof.Equal(V(hash,element),V(hash,A(1)));
            var entered=RecoveryBooleanProof.And(A(0),membershipEntry);
            var found=cf.Paths.Where(p=>p.LoopHeader<0&&p.Returned!=null&&p.Returned.IsNumber(1)).ToArray();
            var absent=cf.Paths.Where(p=>p.LoopHeader<0&&p.Returned!=null&&p.Returned.IsNumber(0)).ToArray();
            ci.Require(cf.Paths.All(p=>p.LoopHeader>=0||p.Returned!=null&&
                (p.Returned.IsNumber(0)||p.Returned.IsNumber(1))),"membership requires exact Boolean exits");
            ci.Require(RecoveryBooleanProof.Equivalent(ci,RecoveryBooleanProof.Domain(found),
                RecoveryBooleanProof.And(entered,match)),"membership success domain changed");
            var notMatched=RecoveryBooleanProof.And(entered,RecoveryBooleanProof.Not(match));
            var refused=RecoveryBooleanProof.Or(RecoveryBooleanProof.Not(A(0)),
                RecoveryBooleanProof.Or(RecoveryBooleanProof.And(A(0),RecoveryBooleanProof.Not(membershipEntry)),
                    RecoveryBooleanProof.And(notMatched,RecoveryBooleanProof.Not(next))));
            ci.Require(RecoveryBooleanProof.Equivalent(ci,RecoveryBooleanProof.Domain(absent),refused),
                "membership null/empty/exhaustion domain changed");
            ci.Require(RecoveryBooleanProof.Equivalent(ci,RecoveryBooleanProof.Domain(cf.Paths.Where(p=>p.LoopHeader>=0)),
                RecoveryBooleanProof.And(notMatched,next)),"membership continuation domain changed");
            PreserveAdjustmentFlags(adjustment, slot);
            var adjustFor = M(adjustment, "ApplyFor", typeof(void), slot, typeof(object));
            var ai = new RecoveryIl(apply); var af = new RecoveryFlow(ai);
            Only(ai, af, new[] { flags }, new[] { contains, adjustFor });
            RecoveryLoopProof.Verify(ai, af);
            foreach (var path in af.Paths)
                foreach (var write in path.Effects.Where(e => e.Kind == "write"))
                {
                    ai.Require(write.Values[0].Same(A(0)) && write.Values[1].Kind == "or" &&
                        write.Values[1].Inputs[0].Same(write.Values[2]), "affinity must combine rather than overwrite flags");
                    var mask = write.Values[1].Inputs[1];
                    int source = mask.IsNumber(loves) ? 2 : mask.IsNumber(incapable) ? 3 : -1;
                    ai.Require(source >= 0 && Entails(ai, path, C(contains, A(source), V(jobField, A(0))), true),
                        "affinity flag must follow corresponding source membership");
                }
            foreach (int source in new[] { 2, 3 })
            {
                double mask = source == 2 ? loves : incapable;
                var exits = af.Paths.Where(p => p.LoopHeader < 0).ToArray();
                var writes = exits.Where(p => p.Effects.Any(e => e.Kind == "write" &&
                    e.Values[1].Kind == "or" && e.Values[1].Inputs[1].IsNumber(mask)));
                ai.Require(RecoveryBooleanProof.Equivalent(ai, RecoveryBooleanProof.Domain(writes),
                    RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(exits),
                        C(contains, A(source), V(jobField, A(0))))), "source affinity combination path is incomplete");
            }
            var mi = new RecoveryIl(combined); var mf = new RecoveryFlow(mi);
            var unskilled = M(job, "get_Unskilled", typeof(bool));
            var setLevel = M(slot, "set_Level", typeof(void), typeof(byte));
            var priority = F(slot, "Priority");
            Only(mi, mf, new[] { flags, priority }, RecoveryLoopProof.EnumerationCalls(mi).Concat(new[] { apply, unskilled, setLevel }));
            RecoveryLoopProof.Verify(mi, mf);
            FlagGetter(job, unskilled, "Unskilled");
            var owner = F(slot, "Owner"); var experience = F(mind, "Experience"); var traits = F(mind, "Traits");
            var roles = F(experience.FieldType, "Roles"); var slots = F(traits.FieldType, "Slots");
            var roleSource = V(roles, V(experience, V(owner, A(0))));
            var traitSource = V(slots, V(traits, V(owner, A(0))));
            bool roleSeen = false, traitSeen = false;
            foreach (var effect in mf.Paths.SelectMany(p => p.Effects).Where(e => Member(e, apply)))
            {
                mi.Require(effect.Values.Length == 5 && effect.Values[0].Same(A(0)), "combined affinity targets another slot");
                var context = effect.Values[4]; RecoveryValue source;
                bool trait = context.Kind == "field" && ((FieldInfo)context.Data).Name == "Trait";
                var entry = trait ? context.Inputs[0] : context;
                mi.Require(CollectionItem(entry, out source), "role/trait context is not its collection element");
                if (trait) { mi.Require(source.Same(traitSource), "trait source ownership changed"); traitSeen = true; }
                else { mi.Require(source.Same(roleSource), "role source ownership changed"); roleSeen = true; }
                var type = trait ? ((FieldInfo)context.Data).FieldType : ((MethodInfo)entry.Data).ReturnType;
                mi.Require(effect.Values[1].Same(V(F(type, "AdjustsSkills"), context)) &&
                    effect.Values[2].Same(V(F(type, "LovesJobs"), context)) &&
                    effect.Values[3].Same(V(F(type, "IncapableJobs"), context)),
                    "role/trait affinity sources changed");
            }
            mi.Require(roleSeen && traitSeen, "both role and trait combination are required");
            var permanent = RecoveryBooleanProof.Equal(new RecoveryValue("and", null, V(flags, A(0)), N(incapable)), N(incapable));
            foreach (var path in mf.Paths)
                foreach (var effect in path.Effects)
                {
                    if (effect.Kind == "write" && Member(effect, flags))
                        mi.Require(effect.Values[0].Same(A(0)) && effect.Values[1].Same(new RecoveryValue("and", null,
                            V(flags, A(0)), N(clearLoves))), "only Loves may be cleared during normalization");
                    if (Member(effect, setLevel))
                        mi.Require(effect.Values.Length == 2 && effect.Values[0].Same(A(0)) && effect.Values[1].IsNumber(0),
                            "permanent incapability level must be zero");
                    if (effect.Kind == "write" && Member(effect, priority))
                        mi.Require(effect.Values[0].Same(A(0)) && effect.Values[1].IsNumber(0), "permanent incapability priority must be zero");
                }
            var terminal = mf.Paths.Where(p => p.LoopHeader < 0).ToArray();
            var clears = terminal.Where(p => p.Effects.Any(e => e.Kind == "write" && Member(e, flags)));
            mi.Require(RecoveryBooleanProof.Equivalent(mi, RecoveryBooleanProof.Domain(clears),
                RecoveryBooleanProof.And(RecoveryBooleanProof.Domain(terminal),
                    RecoveryBooleanProof.Or(C(unskilled, V(jobField, A(0))), permanent))), "Loves suppression condition changed");
            foreach (var member in new MemberInfo[] { setLevel, priority })
                mi.Require(RecoveryBooleanProof.Equivalent(mi, RecoveryBooleanProof.Domain(terminal.Where(p =>
                    p.Effects.Any(e => Member(e, member)))), RecoveryBooleanProof.And(
                        RecoveryBooleanProof.Domain(terminal), permanent)), "permanent incapability normalization changed");
        }
        private static IEnumerable<RecoveryValue> MembershipValues(RecoveryValue value)
        {
            yield return value;
            foreach(var input in value.Inputs)
                foreach(var child in MembershipValues(input))yield return child;
        }
        private static bool Entails(RecoveryIl il, RecoveryPath path, RecoveryValue value, bool truth)
        {
            var condition = RecoveryBooleanProof.Domain(new[] { path });
            return RecoveryBooleanProof.Equivalent(il,
                RecoveryBooleanProof.And(condition, truth ? value : RecoveryBooleanProof.Not(value)), condition);
        }
        private static bool CollectionItem(RecoveryValue value, out RecoveryValue collection)
        {
            collection = null;
            if (value.Kind != "call" || !(value.Data is MethodBase current) ||
                current.Name != "get_Current" || !RecoveryLoopProof.Framework(current) || value.Inputs.Length != 1) return false;
            var enumerator = value.Inputs[0];
            if (enumerator.Kind != "call" || !(enumerator.Data is MethodBase acquire) ||
                acquire.Name != "GetEnumerator" || !RecoveryLoopProof.Framework(acquire) || enumerator.Inputs.Length != 1) return false;
            collection = enumerator.Inputs[0];
            if (collection.Kind == "call" && collection.Data is MethodBase values &&
                values.Name == "get_Values" && RecoveryLoopProof.Framework(values))
                collection = collection.Inputs[0];
            return true;
        }
        private void FlagGetter(Type job, MethodBase getter, string flag)
        {
            var field = F(job, "Flags"); int mask = Convert.ToInt32(Enum.Parse(field.FieldType, flag));
            var il = new RecoveryIl(getter); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
            il.Require(RecoveryBooleanProof.Equivalent(il, RecoveryBooleanProof.ReturnValue(flow.Paths),
                RecoveryBooleanProof.Equal(new RecoveryValue("and", null, V(field, A(0)), N(mask)), N(mask))),
                flag + " getter semantics changed");
        }
        private void PreserveAdjustmentFlags(Type adjustment, Type slot)
        {
            var apply = M(adjustment, "ApplyFor", typeof(void), slot, typeof(object));
            var incapable = M(slot, "get_Incapable", typeof(bool));
            var adjust = M(slot, "AdjustLevel", typeof(void), typeof(sbyte));
            var il = new RecoveryIl(apply); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, Array.Empty<FieldInfo>(), new[] { incapable, adjust });
            var ai = new RecoveryIl(adjust); var af = new RecoveryFlow(ai); Acyclic(ai, af);
            var getter = M(slot, "get_Level", typeof(byte)); var setter = M(slot, "set_Level", typeof(void), typeof(byte));
            var helpers = ai.Code.Select(i => i.Operand).OfType<MethodBase>().Where(m => !Same(m, getter) && !Same(m, setter)).Distinct().ToArray();
            foreach (var helper in helpers)
            {
                ai.Require(helper.IsStatic && helper is MethodInfo method && method.ReturnType == typeof(int) &&
                    helper.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] {typeof(int),typeof(int),typeof(int)}) &&
                    helper.DeclaringType.FullName == "KL.Utils.Maths" && helper.Name == "Clamp", "unproved adjustment helper");
                var hi = new RecoveryIl(helper); var hf = new RecoveryFlow(hi); Acyclic(hi, hf);
                Only(hi, hf, Array.Empty<FieldInfo>(), Array.Empty<MethodBase>());
                hi.Require(hf.Paths.All(p => p.Returned != null && PureArgumentValue(p.Returned)), "adjustment helper is not pure arithmetic");
            }
            Only(ai, af, Array.Empty<FieldInfo>(), new[] { getter, setter }.Concat(helpers));
            foreach (var effect in af.Paths.SelectMany(p => p.Effects).Where(e => Member(e, setter)))
                ai.Require(effect.Values[0].Same(A(0)), "adjustment writes another slot");
        }
        private static bool PureArgumentValue(RecoveryValue value) =>
            value.Kind == "arg" || value.Kind == "number" ||
            (value.Kind == "add" || value.Kind == "sub" || value.Kind == "convert") && value.Inputs.All(PureArgumentValue);
        private partial void Abilities();
    }
}
