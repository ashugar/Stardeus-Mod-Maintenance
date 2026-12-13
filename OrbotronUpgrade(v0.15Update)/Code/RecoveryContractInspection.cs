using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        private readonly Assembly native;
        internal RecoveryContractInspection(Assembly assembly)
        { native = assembly ?? throw new RecoveryContractException("Native contract assembly is unavailable."); }
        internal Type T(string name)
        { return native.GetType(name, false, false) ?? throw new RecoveryContractException(name + ": missing required type."); }
        internal MethodBase M(Type type, string name, Type result, params Type[] parameters)
        { return Resolve(type, name, result, false, parameters); }
        internal MethodBase MS(Type type, string name, Type result, params Type[] parameters)
        { return Resolve(type, name, result, true, parameters); }
        private MethodBase Resolve(Type type, string name, Type result, bool isStatic, Type[] parameters)
        {
            IEnumerable<MethodBase> candidates = name == ".ctor" ?
                type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Cast<MethodBase>() :
                type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                    BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name == name).Cast<MethodBase>();
            var matches = candidates.Where(m => m.IsStatic == isStatic && !m.IsGenericMethod &&
                (m.CallingConvention & (CallingConventions.VarArgs|CallingConventions.ExplicitThis))==0 &&
                m.GetParameters().All(p=>p.GetRequiredCustomModifiers().Length==0) &&
                m.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters)
                && (m is ConstructorInfo ? result == typeof(void) : ((MethodInfo)m).ReturnType == result)).ToArray();
            if (matches.Length != 1) throw new RecoveryContractException(type.FullName + "." + name +
                ": required exact signature missing or ambiguous.");
            return matches[0];
        }
        internal FieldInfo F(Type type, string name)
        {
            var matches = new List<FieldInfo>();
            for (var current = type; current != null; current = current.BaseType)
                matches.AddRange(current.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(f => f.Name == name));
            if (matches.Count != 1) throw new RecoveryContractException(type.FullName + "." + name +
                ": required field missing or ambiguous.");
            return matches[0];
        }
        internal static RecoveryValue A(int n) => RecoveryValue.Arg(n);
        internal static RecoveryValue V(FieldInfo field, RecoveryValue target) => new RecoveryValue("field", field, target);
        internal static RecoveryValue C(MethodBase method, params RecoveryValue[] inputs) => new RecoveryValue("call", method, inputs);
        internal static RecoveryValue N(double value) => RecoveryValue.Number(value);
        internal static bool Same(MemberInfo a, MemberInfo b) => RecoveryIl.Same(a, b);
        internal static bool Is(RecoveryValue value, FieldInfo field, RecoveryValue target) =>
            value != null && value.Same(V(field, target));
        internal static void Check(RecoveryIl method, bool condition, string reason) => method.Require(condition, reason);
        internal static bool Member(RecoveryEffect effect, MemberInfo member) =>
            effect.Member != null && Same(effect.Member, member);
        internal static void Only(RecoveryIl il, RecoveryFlow flow, IEnumerable<FieldInfo> fields,
            IEnumerable<MethodBase> calls, bool allowOut = false)
        {
            var fieldSet = fields.ToArray(); var callSet = calls.ToArray();
            foreach (var effect in flow.Paths.SelectMany(p => p.Effects))
            {
                if (effect.Kind == "write")
                    il.Require(fieldSet.Any(f => Same(f, effect.Member)), "unrecognized field write " + RecoveryIl.Symbol(effect.Member));
                else if (effect.Kind == "call" || effect.Kind == "new")
                    il.Require(callSet.Any(m => Same(m, effect.Member)), "unrecognized call effect " + RecoveryIl.Symbol(effect.Member));
                else il.Require(allowOut && (effect.Kind == "out-write" || effect.Kind == "indirect-write"),
                    "unrecognized indirect effect");
            }
        }
        internal static void Acyclic(RecoveryIl il, RecoveryFlow flow)
        { il.Require(flow.Paths.All(p => p.LoopHeader < 0 && !p.Throws), "unproved loop/exception path"); }

        internal void InsertionAndSlots()
        {
            Type jobs = T("Game.Systems.Mental.Jobs"), slot = T("Game.Systems.Mental.JobSlot"),
                job = T("Game.Systems.Mental.JobType"), mind = T("Game.Systems.Mental.Mind");
            var collection = F(jobs, "JobSlots"); var owner = F(jobs, "Owner");
            var key = F(job, "IdHash"); var slotOwner = F(slot, "Owner");
            var slotJob = F(slot, "Job"); var priority = F(slot, "Priority");
            var dictionary = typeof(Dictionary<,>).MakeGenericType(typeof(int), slot);
            var lookup = dictionary.GetMethod("TryGetValue", new[] { typeof(int), slot.MakeByRefType() });
            var store = dictionary.GetMethod("set_Item", new[] { typeof(int), slot });
            var constructor = M(slot, ".ctor", typeof(void), job);
            var setLevel = M(slot, "set_Level", typeof(void), typeof(byte));
            var tryJob = M(jobs, "TryJob", typeof(bool), typeof(int), slot.MakeByRefType());
            var add = M(jobs, "AddJob", slot, job, typeof(byte));
            CheckFields(slot, mind, job);
            var ti = new RecoveryIl(tryJob); var tf = new RecoveryFlow(ti); Acyclic(ti, tf);
            Only(ti, tf, Array.Empty<FieldInfo>(), new[] { lookup }, true);
            ti.Require(tf.Paths.All(p => p.Returned != null &&
                p.Returned.Same(new RecoveryValue("contains", null, V(collection, A(0)), A(1)))),
                "TryJob must return current dictionary lookup result");
            ti.Require(tf.Paths.All(p => p.Effects.Count(e => e.Kind == "out-write" &&
                e.Values[0].Same(A(2)) && e.Values[1].Same(new RecoveryValue("lookup", null,
                    V(collection, A(0)), A(1)))) == 1), "TryJob out reference provenance changed");
            ti.Require(tf.Paths.All(p=>p.Effects.Where(e=>e.Kind=="out-write"||e.Kind=="indirect-write")
                .All(e=>e.Kind=="out-write"&&e.Values[0].Same(A(2)))),"TryJob has additional indirect writes");

            var il = new RecoveryIl(add); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            var diagnostic = InsertionDiagnosticContract();
            Only(il, flow, new[] { slotOwner, priority },
                new[] { lookup, store, constructor, setLevel, diagnostic }, false);
            var dict = V(collection, A(0)); var hash = V(key, A(1));
            var contains = new RecoveryValue("contains", null, dict, hash);
            var found = new RecoveryValue("lookup", null, dict, hash);
            var created = new RecoveryValue("new", constructor, A(1));
            bool hit = false, miss = false;
            foreach (var path in flow.Paths)
            {
                if (path.When(contains, true))
                {
                    hit = true;
                    il.Require(path.Returned != null && path.Returned.Same(found), "duplicate job must return existing reference");
                    il.Require(!path.Effects.Any(e => e.Kind == "write" || e.Kind == "new" ||
                        Member(e, store) || Member(e, setLevel)), "duplicate job must not mutate slots");
                    var logs = path.Effects.Where(e => Member(e, diagnostic)).ToArray();
                    il.Require(logs.Length == 1 && logs[0].Values.Length == 3 &&
                        logs[0].Values[0].Kind == "string" && logs[0].Values[1].Same(V(owner, A(0))) &&
                        logs[0].Values[2].Same(V(F(job, "Id"), A(1))),
                        "duplicate diagnostic identity, count or argument provenance changed");
                }
                else
                {
                    miss = true;
                    il.Require(!path.Effects.Any(e => Member(e, diagnostic)),
                        "new insertion has an unexpected diagnostic effect");
                    il.Require(path.When(contains, false), "insertion is not guarded by missing lookup");
                    il.Require(path.Returned != null && path.Returned.Same(created), "new return must be inserted reference");
                    il.Require(path.Effects.Count(e => Member(e, constructor) && e.Values.Length == 1 &&
                        e.Values[0].Same(A(1))) == 1, "new slot must receive requested job exactly once");
                    RequireWrite(il, path, slotOwner, created, V(owner, A(0)));
                    RequireWrite(il, path, priority, created, N(3));
                    var levelEffect = path.Effects.Where(e => Member(e, setLevel)).ToArray();
                    il.Require(levelEffect.Length == 1 && levelEffect[0].Values.Length == 2 &&
                        levelEffect[0].Values[0].Same(created) && levelEffect[0].Values[1].Same(A(2)), "new level provenance changed");
                    var insertion = path.Effects.Where(e => Member(e, store)).ToArray();
                    il.Require(insertion.Length == 1 && insertion[0].Values.Length == 3 &&
                        insertion[0].Values[0].Same(dict) && insertion[0].Values[1].Same(hash) &&
                        insertion[0].Values[2].Same(created), "dictionary insertion identity changed");
                    il.Require(path.Effects.Where(e => e.Kind == "write").All(e =>
                        Same(e.Member, slotOwner) || Same(e.Member, priority)), "additional new-slot writes");
                    il.Require(levelEffect[0].Instruction < insertion[0].Instruction &&
                        path.Effects.Where(e => e.Kind == "write").All(e => e.Instruction < insertion[0].Instruction),
                        "slot must initialize before insertion");
                    il.Require(path.Effects.Single(e => e.Kind == "write" && Member(e, slotOwner)).Instruction <
                        levelEffect[0].Instruction, "owner must initialize before native level setter");
                }
            }
            il.Require(hit && miss, "missing duplicate or insertion path");
            SlotConstructor(slot, job, constructor, slotJob);
            SlotLevel(slot, mind, job, setLevel);
            SlotRestrictions(slot);
        }
        private void CheckFields(Type slot, Type mind, Type job)
        {
            foreach (var pair in new Dictionary<string, Type> {
                {"Owner",mind},{"Job",job},{"Priority",typeof(byte)},{"Flags",T("Game.Systems.Mental.JobAffinityFlags")},
                {"LacksAbilities",typeof(bool)},{"LevelProgress",typeof(float)},{"XpToday",typeof(float)}})
            {
                var field = F(slot, pair.Key);
                if (field.IsStatic || field.FieldType != pair.Value)
                    throw new RecoveryContractException(slot.FullName + "." + pair.Key + ": field type/ownership changed.");
            }
        }
        private static void RequireWrite(RecoveryIl il, RecoveryPath path, FieldInfo field,
            RecoveryValue target, RecoveryValue value)
        {
            var writes = path.Effects.Where(e => e.Kind == "write" && Same(e.Member, field)).ToArray();
            il.Require(writes.Length == 1 && writes[0].Values[0].Same(target) && writes[0].Values[1].Same(value),
                "write provenance changed for " + field.Name);
        }
        private void SlotConstructor(Type slot, Type job, MethodBase constructor, FieldInfo slotJob)
        {
            var il = new RecoveryIl(constructor); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            var internalField = F(slot, "IsInternal"); var flags = F(job, "Flags");
            var objectCtor = typeof(object).GetConstructor(Type.EmptyTypes);
            Only(il, flow, new[] { slotJob, internalField }, new[] { objectCtor });
            int internalMask = Convert.ToInt32(Enum.Parse(flags.FieldType, "Internal"));
            var masked = new RecoveryValue("and", null, V(flags, A(1)), N(internalMask));
            var expected = new RecoveryValue("ceq", null, masked, N(internalMask));
            il.Require(flow.Paths.Count == 1, "constructor has unproved conditional defaults");
            RequireWrite(il, flow.Paths[0], slotJob, A(0), A(1));
            RequireWrite(il, flow.Paths[0], internalField, A(0), expected);
        }
        private partial void SlotLevel(Type slot, Type mind, Type job, MethodBase setter);
        private partial void SlotRestrictions(Type slot);
        internal partial void AffinitiesAndAbilities();
        internal partial void RefreshPaths();
    }
}
