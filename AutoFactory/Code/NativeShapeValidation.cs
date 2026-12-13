using System;
using System.Collections.Generic;
using System.Reflection;

namespace AutoFactory
{
    internal sealed class NativeShapeResult
    {
        internal string Status { get; set; }
        internal string Details { get; set; }
        internal string CompletePEValidation => "Unavailable";
    }

    // Reflection establishes only the reflected contract, never complete PE safety.
    internal static class NativeShapeValidation
    {
        internal const string Holder = "HarmonySharedState";
        internal const string SizeHelper = "MonoMod.Utils.GetManagedSizeHelper";
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        internal const string Missing = "unused-TypeRef-MemberRef-ModuleRef-rows,DeclSecurity,raw-exported-file-rows,raw-assembly-flags,module-name-image-provenance,inaccessible-global-members,producer-provenance";

        internal static NativeShapeResult Inspect(Assembly assembly, string expectedFamily)
        {
            var facets = new List<string>();
            try
            {
                Require(assembly != null, "assembly-null");
                Require(expectedFamily == Holder || expectedFamily == SizeHelper, "unknown-family");
                Require(!assembly.IsDynamic, "dynamic-assembly");
                var name = assembly.GetName();
                Require(name.Name == expectedFamily && name.Version == new Version(0, 0, 0, 0)
                    && string.IsNullOrEmpty(name.CultureName)
                    && (name.Flags & ~AssemblyNameFlags.PublicKey) == AssemblyNameFlags.None && name.ContentType == AssemblyContentType.Default
                    && (name.GetPublicKeyToken()?.Length ?? 0) == 0
                    && (name.GetPublicKey()?.Length ?? 0) == 0, "assembly-identity");
                Require(assembly.EntryPoint == null, "entrypoint");
                Require(assembly.GetManifestResourceNames().Length == 0, "resources");
                Require(assembly.GetCustomAttributesData().Count == 0, "assembly-attributes");
                facets.Add("assembly-identity-entrypoint-resources-attributes");
                var modules = assembly.GetModules();
                Require(modules.Length == 1 && ReferenceEquals(modules[0], assembly.ManifestModule), "module-count");
                var module = modules[0];
                Require(module.ModuleVersionId != Guid.Empty, "empty-mvid");
                Require(module.GetCustomAttributesData().Count == 0, "module-attributes");
                module.GetPEKind(out var pe, out var machine);
                Require(pe == PortableExecutableKinds.ILOnly && machine == ImageFileMachine.I386, "pe-kind");
                Require(module.GetMethods(Members).Length == 0 && module.GetFields(Members).Length == 0, "visible-global-members");
                facets.Add("one-module-il-only-visible-globals-attributes");
                var references = assembly.GetReferencedAssemblies();
                Require(references.Length == 1 && IsCore(references[0]), "referenced-assemblies");
                facets.Add("enumerated-assembly-references");
                var types = assembly.GetTypes();
                Require(types.Length == 1, "type-count");
                var type = types[0];
                Require(type.FullName == expectedFamily && type.BaseType == typeof(object)
                    && type.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed)
                    && !type.IsGenericType && type.GetInterfaces().Length == 0
                    && type.GetNestedTypes(Members).Length == 0
                    && type.GetProperties(Members).Length == 0 && type.GetEvents(Members).Length == 0
                    && type.GetConstructors(Members).Length == 0 && type.TypeInitializer == null
                    && type.GetCustomAttributesData().Count == 0, "type-shape");
                facets.Add("exact-type-flags-base-no-extras");
                if (expectedFamily == Holder) CheckHolder(type);
                else CheckSize(type, module, facets);
                facets.Add(expectedFamily == Holder ? "three-fields-zero-methods" : "generic-sizeof-method-body");
                return Result("Match", string.Join(",", facets));
            }
            catch (ShapeMismatch error)
            {
                return Result("Rejected", "failed=" + error.Message + " checked=" + string.Join(",", facets));
            }
            catch (Exception error)
            {
                return Result("Unavailable", "metadata-error=" + error.GetType().Name + " checked=" + string.Join(",", facets));
            }
        }

        private static void CheckHolder(Type type)
        {
            Require(type.GetMethods(Members).Length == 0, "holder-methods");
            var fields = type.GetFields(Members);
            var names = new HashSet<string>(StringComparer.Ordinal);
            Require(fields.Length == 3, "holder-field-count");
            foreach (var field in fields)
            {
                Require(names.Add(field.Name), "duplicate-field-name");
                Type expected;
                if (field.Name == "state") expected = typeof(Dictionary<MethodBase, byte[]>);
                else if (field.Name == "originals") expected = typeof(Dictionary<MethodInfo, MethodBase>);
                else if (field.Name == "version") expected = typeof(int);
                else throw new ShapeMismatch("holder-field-name");
                Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.Static)
                    && field.FieldType == expected
                    && field.GetCustomAttributesData().Count == 0
                    && field.GetOptionalCustomModifiers().Length == 0
                    && field.GetRequiredCustomModifiers().Length == 0, "holder-field-signature");
            }
        }

        private static void CheckSize(Type type, Module module, List<string> facets)
        {
            Require(type.GetFields(Members).Length == 0, "helper-fields");
            var methods = type.GetMethods(Members);
            Require(methods.Length == 1, "helper-method-count");
            var method = methods[0];
            string firstFailure = null;
            Signature("helper-name", () => method.Name, value => value == "GetManagedSizeHelper", value => value, facets, ref firstFailure);
            Signature("helper-method-attributes", () => method.Attributes, value => value == (MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig), value => value.ToString(), facets, ref firstFailure);
            Signature("helper-implementation-flags", () => method.GetMethodImplementationFlags(), value => value == MethodImplAttributes.IL, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-calling-convention", () => method.CallingConvention, value => value == CallingConventions.Standard, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-return-type", () => method.ReturnType, value => value == typeof(int), value => value.FullName, facets, ref firstFailure);
            Signature("helper-generic-definition", () => method.IsGenericMethodDefinition, value => value, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-parameter-count", () => method.GetParameters().Length, value => value == 0, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-method-custom-attributes", () => method.GetCustomAttributesData().Count, value => value == 0, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-return-attributes", () =>
            {
                var target = method.ReturnParameter;
                var probe = typeof(NativeShapeValidation).GetMethod(nameof(PlainReturn),
                    BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly,
                    null, Type.EmptyTypes, null);
                Require(probe != null && probe.IsPrivate && !probe.IsGenericMethod && probe.ReturnType == typeof(int),
                    "return-probe-shape");
                var baseline = probe.ReturnParameter;
                return new
                {
                    target.Attributes, target.Position,
                    Mono = typeof(object).Assembly.GetType("Mono.Runtime", false, false) != null,
                    ProbeAttributes = baseline.Attributes, ProbePosition = baseline.Position
                };
            }, value => MatchesPlainReturn(value.Mono, value.ProbePosition, value.ProbeAttributes,
                value.Position, value.Attributes), value => value.Attributes + " position=" + value.Position
                + " mono=" + value.Mono + " probe=" + value.ProbeAttributes + " probe-position=" + value.ProbePosition,
                facets, ref firstFailure);
            Signature("helper-return-custom-attributes", () => method.ReturnParameter.GetCustomAttributesData().Count, value => value == 0, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-return-optional-modifiers", () => method.ReturnParameter.GetOptionalCustomModifiers().Length, value => value == 0, value => value.ToString(), facets, ref firstFailure);
            Signature("helper-return-required-modifiers", () => method.ReturnParameter.GetRequiredCustomModifiers().Length, value => value == 0, value => value.ToString(), facets, ref firstFailure);
            Require(firstFailure != "Rejected", "helper-method-signature");
            if (firstFailure == "Unavailable") throw new InvalidOperationException("helper-signature-metadata-unavailable");
            var args = method.GetGenericArguments();
            Require(args.Length == 1 && args[0].Name == "T" && args[0].GenericParameterPosition == 0
                && args[0].DeclaringMethod == method
                && args[0].GenericParameterAttributes == GenericParameterAttributes.None
                && args[0].GetGenericParameterConstraints().Length == 0
                && args[0].GetCustomAttributesData().Count == 0, "helper-generic-parameter");
            var body = method.GetMethodBody();
            Require(body != null && !body.InitLocals && body.MaxStackSize == 8 && body.LocalVariables.Count == 0
                && body.ExceptionHandlingClauses.Count == 0, "helper-body-structure");
            var il = body.GetILAsByteArray();
            Require(il != null && il.Length == 7 && il[0] == 0xfe && il[1] == 0x1c && il[6] == 0x2a, "helper-il");
            var operand = module.ResolveType(BitConverter.ToInt32(il, 2), Type.EmptyTypes, args);
            Require(operand != null && operand.IsGenericParameter
                && operand.GenericParameterPosition == 0 && operand.DeclaringMethod == method
                && operand == args[0], "helper-sizeof-operand");
        }

        // Reflected only. Mono can synthesize Retval even without a return annotation.
        private static int PlainReturn() => 0;

        internal static bool MatchesPlainReturn(bool mono, int probePosition, ParameterAttributes probe,
            int position, ParameterAttributes attributes)
        {
            var expected = mono ? ParameterAttributes.Retval : ParameterAttributes.None;
            return probePosition == -1 && position == -1 && probe == expected && attributes == expected;
        }

        private static void Signature<T>(string label, Func<T> read, Func<T, bool> predicate,
            Func<T, string> describe, List<string> facets, ref string firstFailure)
        {
            string outcome;
            string actual;
            try
            {
                var value = read();
                outcome = predicate(value) ? "Match" : "Rejected";
                try
                {
                    actual = describe(value) ?? "null";
                    if (actual.Length > 256) actual = actual.Substring(0, 256) + "<truncated>";
                    actual = actual.Replace('\r', ' ').Replace('\n', ' ');
                }
                catch (Exception error) { actual = "Unavailable(" + error.GetType().Name + ")"; }
            }
            catch (Exception error) { outcome = "Unavailable"; actual = "metadata-error(" + error.GetType().Name + ")"; }
            if (firstFailure == null && outcome != "Match") firstFailure = outcome;
            facets.Add("predicate=" + label + " result=" + outcome + " actual=" + actual);
        }

        private static bool IsCore(AssemblyName name)
        {
            var token = name.GetPublicKeyToken();
            return (name.Flags & ~AssemblyNameFlags.PublicKey) == AssemblyNameFlags.None && name.ContentType == AssemblyContentType.Default
                && name.Name == "mscorlib" && name.Version == new Version(4, 0, 0, 0)
                && string.IsNullOrEmpty(name.CultureName)
                && token != null && BitConverter.ToString(token) == "B7-7A-5C-56-19-34-E0-89";
        }

        private static NativeShapeResult Result(string status, string details)
        {
            return new NativeShapeResult { Status = status,
                Details = details + " missing=" + Missing + " approval=unchanged" };
        }

        private static void Require(bool condition, string reason)
        {
            if (!condition) throw new ShapeMismatch(reason);
        }
        private sealed class ShapeMismatch : Exception
        {
            internal ShapeMismatch(string reason) : base(reason) { }
        }
    }
}
