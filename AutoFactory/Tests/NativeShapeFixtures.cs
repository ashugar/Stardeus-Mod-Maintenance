using System;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

// Built-in metadata writer: no Cecil/game dependencies, generated methods never run.
internal static class NativeShapeFixtures
{
    internal static Assembly Build(bool helper, string mutation = "", Guid? mvid = null)
    {
        var name = helper ? "MonoMod.Utils.GetManagedSizeHelper" : "HarmonySharedState";
        var md = new MetadataBuilder();
        md.AddModule(0, md.GetOrAddString(name), md.GetOrAddGuid(mvid ?? Guid.NewGuid()), default, default);
        md.AddAssembly(md.GetOrAddString(name), new Version(0, 0, 0, 0), default, default,
            mutation == "assembly-retargetable" ? AssemblyFlags.Retargetable : mutation == "assembly-windows-runtime" ? AssemblyFlags.WindowsRuntime : (AssemblyFlags)0, AssemblyHashAlgorithm.None);
        var token = new byte[] { 0xb7, 0x7a, 0x5c, 0x56, 0x19, 0x34, 0xe0, 0x89 };
        if (mutation == "corelib-token") token[0] = 0;
        var core = md.AddAssemblyReference(md.GetOrAddString("mscorlib"), new Version(4, 0, 0, 0),
            default, md.GetOrAddBlob(token), (AssemblyFlags)0, default);
        if (mutation == "extra-reference")
            md.AddAssemblyReference(md.GetOrAddString("Unexpected.Library"), new Version(1, 0), default,
                default, (AssemblyFlags)0, default);
        var obj = md.AddTypeReference(core, md.GetOrAddString("System"), md.GetOrAddString("Object"));
        var dict = md.AddTypeReference(core, md.GetOrAddString("System.Collections.Generic"), md.GetOrAddString("Dictionary`2"));
        var methodBase = md.AddTypeReference(core, md.GetOrAddString("System.Reflection"), md.GetOrAddString("MethodBase"));
        var methodInfo = md.AddTypeReference(core, md.GetOrAddString("System.Reflection"), md.GetOrAddString("MethodInfo"));
        var il = new BlobBuilder();
        md.AddTypeDefinition(TypeAttributes.NotPublic, default, md.GetOrAddString("<Module>"), default,
            MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));

        var firstField = 1;
        if (mutation == "global-field")
        {
            md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.Static, md.GetOrAddString("global"),
                md.GetOrAddBlob(new byte[] { 0x06, 0x08 }));
            firstField++;
        }
        var attrs = TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed;
        if (mutation == "type-flags") attrs &= ~TypeAttributes.Sealed;
        var ns = helper ? "MonoMod.Utils" : "";
        var typeName = helper ? "GetManagedSizeHelper" : "HarmonySharedState";
        var type = md.AddTypeDefinition(attrs, md.GetOrAddString(ns), md.GetOrAddString(typeName), obj,
            MetadataTokens.FieldDefinitionHandle(firstField), MetadataTokens.MethodDefinitionHandle(1));

        int fieldCount = firstField - 1;
        if (!helper)
        {
            var state = DictionarySignature(dict, methodBase, true);
            md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.Static,
                md.GetOrAddString(mutation == "field-name" ? "renamed" : "state"), md.GetOrAddBlob(state));
            md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.Static,
                md.GetOrAddString("originals"), md.GetOrAddBlob(DictionarySignature(dict, methodInfo, false, methodBase)));
            md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.Static,
                md.GetOrAddString("version"), md.GetOrAddBlob(new byte[] { 0x06, mutation == "field-type" ? (byte)0x0a : (byte)0x08 }));
            fieldCount += 3;
        }
        if (mutation == "extra-field")
        {
            md.AddFieldDefinition(FieldAttributes.Public | FieldAttributes.Static, md.GetOrAddString("extra"),
                md.GetOrAddBlob(new byte[] { 0x06, 0x08 }));
            fieldCount++;
        }

        int methods = 0;
        if (helper)
        {
            var specification = md.AddTypeSpecification(md.GetOrAddBlob(mutation == "sizeof-concrete"
                ? new byte[] { 0x08 } : mutation == "sizeof-type-parameter"
                    ? new byte[] { 0x13, 0x00 } : new byte[] { 0x1e, 0x00 }));
            var code = new BlobBuilder();
            var enc = new InstructionEncoder(code);
            if (mutation == "extra-il") enc.OpCode(ILOpCode.Nop);
            enc.OpCode(ILOpCode.Sizeof); enc.Token(specification); enc.OpCode(ILOpCode.Ret);
            var offset = mutation == "body-init-locals" || mutation == "body-max-stack"
                ? new MethodBodyStreamEncoder(il).AddMethodBody(enc, mutation == "body-max-stack" ? 9 : 8, default,
                    mutation == "body-init-locals" ? MethodBodyAttributes.InitLocals : MethodBodyAttributes.None, true)
                : new MethodBodyStreamEncoder(il).AddMethodBody(enc, 1);
            var signature = new byte[] { mutation == "calling-convention" ? (byte)0x15 : (byte)0x10, 0x01, 0x00, mutation == "return-type" ? (byte)0x0a : (byte)0x08 };
            if (mutation == "parameter-count") signature = new byte[] { 0x10, 0x01, 0x01, 0x08, 0x08 };
            var method = md.AddMethodDefinition((mutation == "method-attributes" ? MethodAttributes.Private : MethodAttributes.Public) | MethodAttributes.Static | MethodAttributes.HideBySig,
                MethodImplAttributes.IL | MethodImplAttributes.Managed | (mutation == "implementation-flags" ? MethodImplAttributes.NoInlining : 0),
                md.GetOrAddString(mutation == "method-name" ? "Renamed" : "GetManagedSizeHelper"), md.GetOrAddBlob(signature), offset,
                MetadataTokens.ParameterHandle(1));
            if (mutation == "return-retval" || mutation == "return-extra")
                md.AddParameter(mutation == "return-retval" ? ParameterAttributes.Retval
                    : ParameterAttributes.Retval | ParameterAttributes.Out, default, 0);
            md.AddGenericParameter(method, mutation == "generic-attributes" ? GenericParameterAttributes.ReferenceTypeConstraint : GenericParameterAttributes.None, md.GetOrAddString("T"), 0);
            methods++;
        }
        if (mutation == "extra-method" || mutation == "constructor")
        {
            var code = new BlobBuilder(); var enc = new InstructionEncoder(code); enc.OpCode(ILOpCode.Ret);
            var offset = mutation == "body-init-locals" || mutation == "body-max-stack"
                ? new MethodBodyStreamEncoder(il).AddMethodBody(enc, mutation == "body-max-stack" ? 9 : 8, default,
                    mutation == "body-init-locals" ? MethodBodyAttributes.InitLocals : MethodBodyAttributes.None, true)
                : new MethodBodyStreamEncoder(il).AddMethodBody(enc, 1);
            var ma = MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig;
            if (mutation == "constructor") ma = MethodAttributes.Private | MethodAttributes.Static
                | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName;
            md.AddMethodDefinition(ma, MethodImplAttributes.IL | MethodImplAttributes.Managed | (mutation == "implementation-flags" ? MethodImplAttributes.NoInlining : 0),
                md.GetOrAddString(mutation == "constructor" ? ".cctor" : "Unexpected"),
                md.GetOrAddBlob(new byte[] { 0x00, 0x00, 0x01 }), offset, MetadataTokens.ParameterHandle(1));
            methods++;
        }
        if (mutation == "extra-type")
            md.AddTypeDefinition(TypeAttributes.NotPublic, default, md.GetOrAddString("Unexpected"), obj,
                MetadataTokens.FieldDefinitionHandle(fieldCount + 1), MetadataTokens.MethodDefinitionHandle(methods + 1));

        var builder = new ManagedPEBuilder(new PEHeaderBuilder(imageCharacteristics:
            Characteristics.ExecutableImage | Characteristics.Dll), new MetadataRootBuilder(md), il,
            flags: CorFlags.ILOnly);
        var pe = new BlobBuilder(); builder.Serialize(pe);
        return Assembly.Load(pe.ToArray());
    }

    private static byte[] DictionarySignature(TypeReferenceHandle dictionary, TypeReferenceHandle first,
        bool bytes, TypeReferenceHandle second = default)
    {
        var b = new BlobBuilder(); b.WriteByte(0x06); b.WriteByte(0x15); b.WriteByte(0x12);
        b.WriteCompressedInteger((MetadataTokens.GetRowNumber(dictionary) << 2) | 1); b.WriteByte(2);
        b.WriteByte(0x12); b.WriteCompressedInteger((MetadataTokens.GetRowNumber(first) << 2) | 1);
        if (bytes) { b.WriteByte(0x1d); b.WriteByte(0x05); }
        else { b.WriteByte(0x12); b.WriteCompressedInteger((MetadataTokens.GetRowNumber(second) << 2) | 1); }
        return b.ToArray();
    }
}
