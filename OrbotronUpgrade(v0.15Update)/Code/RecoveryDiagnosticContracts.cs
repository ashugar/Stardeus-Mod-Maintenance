using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace OrbotronUpgrade
{
    internal sealed partial class RecoveryContractInspection
    {
        private MethodBase InsertionDiagnosticContract()
        {
            // Resolve an authoritative utility type, not a type name discovered
            // among arbitrary callees in the method being inspected.
            var diagnostic = MS(typeof(KL.Utils.D), "Err", typeof(void),
                typeof(string), typeof(object), typeof(object));
            var prepend = MS(typeof(KL.Utils.D), "PrependTick", typeof(string), typeof(string));
            var format = MS(typeof(string), "Format", typeof(string),
                typeof(string), typeof(object), typeof(object));
            var bridge = Type.GetType(
                "UnityAPIBridge.UnityLogger, Unity.InternalAPIEngineBridge.001", false);
            if (bridge == null) throw new RecoveryContractException("UnityLogger.LogError: required logging boundary missing.");
            var log = MS(bridge, "LogError", typeof(void), typeof(string), typeof(int));
            var debug = MS(typeof(UnityEngine.Debug), "LogError", typeof(void), typeof(object));
            var count = F(typeof(KL.Utils.D), "ErrorCount");
            var il = new RecoveryIl(diagnostic); var flow = new RecoveryFlow(il); Acyclic(il, flow);
            Only(il, flow, new[] { count }, new[] { prepend, format, log });
            il.Require(count.IsStatic && count.FieldType == typeof(int) && flow.Paths.Count == 1,
                "diagnostic counter or control flow changed");
            var path = flow.Paths[0];
            RequireWrite(il, path, count, RecoveryValue.Null,
                new RecoveryValue("add", null, V(count, RecoveryValue.Null), N(1)));
            var prefixes = path.Effects.Where(e => Member(e, prepend)).ToArray();
            var formats = path.Effects.Where(e => Member(e, format)).ToArray();
            var logs = path.Effects.Where(e => Member(e, log)).ToArray();
            il.Require(prefixes.Length == 1 && prefixes[0].Values.Length == 1 &&
                prefixes[0].Values[0].Same(A(0)), "diagnostic message origin changed");
            il.Require(formats.Length == 1 && formats[0].Values.Length == 3 &&
                formats[0].Values[0].Same(MethodCall(prefixes[0])) &&
                formats[0].Values[1].Same(A(1)) && formats[0].Values[2].Same(A(2)),
                "diagnostic formatting argument flow changed");
            il.Require(logs.Length == 1 && logs[0].Values.Length == 2 &&
                logs[0].Values[0].Same(MethodCall(formats[0])) && logs[0].Values[1].IsNumber(3) &&
                prefixes[0].Instruction < formats[0].Instruction && formats[0].Instruction < logs[0].Instruction,
                "diagnostic must only forward its formatted message");
            AuditDiagnosticPrefix(prepend);
            var li = new RecoveryIl(log); var lf = new RecoveryFlow(li); Acyclic(li, lf);
            Only(li, lf, Array.Empty<FieldInfo>(), new[] { debug });
            li.Require(lf.Paths.Count == 1 && lf.Paths[0].Effects.Count == 1 &&
                CallHas(lf.Paths[0].Effects[0], debug, A(0)),
                "logging bridge must only forward to Unity error output");
            // String formatting and Unity output are explicit framework
            // boundaries; arbitrary user log handlers are not certified here.
            return diagnostic;
        }

        private void AuditDiagnosticPrefix(MethodBase method)
        {
            var il = new RecoveryIl(method);
            il.Require(il.Exceptions.Count == 0, "diagnostic prefix has unsupported exception flow");
            var fields = new[] {
                F(typeof(KL.Utils.D), "Ticks"), F(typeof(KL.Utils.D), "realTimeSinceStartup"),
                F(typeof(KL.Utils.D), "ClockSpeed")
            };
            var formats = typeof(string).GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.Name == "Format" && m.ReturnType == typeof(string) &&
                    m.GetParameters().Length >= 2 && m.GetParameters()[0].ParameterType == typeof(string) &&
                    m.GetParameters().Skip(1).All(p => p.ParameterType == typeof(object) ||
                        p.ParameterType == typeof(object[]))).Cast<MethodBase>().ToArray();
            int returns = 0, calls = 0;
            foreach (var instruction in il.Code)
            {
                var op = instruction.Op;
                if (op == OpCodes.Ldsfld)
                {
                    il.Require(instruction.Operand is FieldInfo field && fields.Any(f => Same(f, field)) &&
                        field.IsStatic && field.FieldType.IsPrimitive, "prefix reads unrelated mutable data");
                    continue;
                }
                if (op == OpCodes.Call || op == OpCodes.Callvirt)
                {
                    il.Require(instruction.Operand is MethodBase call && formats.Any(m => Same(m, call)),
                        "prefix has an unrecognized call effect");
                    calls++; continue;
                }
                if (op == OpCodes.Box)
                {
                    il.Require(instruction.Operand is Type type && type.IsPrimitive,
                        "prefix boxes an unrelated object");
                    continue;
                }
                if (op == OpCodes.Newarr)
                {
                    il.Require(instruction.Operand is Type type && type == typeof(object),
                        "prefix allocates an unrelated array");
                    continue;
                }
                if (op == OpCodes.Ret) { returns++; continue; }
                bool local = op.Name.StartsWith("ldloc", StringComparison.Ordinal) ||
                    op.Name.StartsWith("stloc", StringComparison.Ordinal);
                bool literal = RecoveryFlow.Constant(op, instruction.Operand, out _);
                bool arithmetic = op == OpCodes.Add || op == OpCodes.Sub || op == OpCodes.Mul ||
                    op == OpCodes.Div || op == OpCodes.Conv_R8 || op == OpCodes.Conv_R4 ||
                    op == OpCodes.Conv_I4 || op == OpCodes.Conv_I8;
                il.Require(op == OpCodes.Nop || op == OpCodes.Ldarg_0 || op == OpCodes.Ldstr ||
                    op == OpCodes.Dup || op == OpCodes.Stelem_Ref || local || literal || arithmetic,
                    "prefix has an unsupported effect");
            }
            il.Require(returns == 1 && calls == 1, "prefix must remain a straight-line formatting helper");
        }
    }
}
