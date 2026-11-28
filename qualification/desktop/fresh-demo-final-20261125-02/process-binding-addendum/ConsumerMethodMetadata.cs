using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;

// Evidence-only PE metadata reader. Never loads or executes the consumer assembly.
// Dependency implementations are not opened; only names referenced by consumer IL.
public sealed class ConsumerMethodMetadata
{
    public sealed class Row
    {
        public string Type { get; set; }
        public string Method { get; set; }
        public string Signature { get; set; }
        public string BodySha256 { get; set; }
        public int IlBytes { get; set; }
        public string[] References { get; set; }
        public string[] ConfigurationInstructions { get; set; }
    }
    public static Row[] Read(string path)
    {
        using (var stream = File.OpenRead(path))
        using (var pe = new PEReader(stream))
        {
            var reader = pe.GetMetadataReader(); var names = new Names(reader);
            var opcodes = typeof(OpCodes).GetFields(BindingFlags.Static | BindingFlags.Public)
                .Where(field => field.FieldType == typeof(OpCode)).Select(field => (OpCode)field.GetValue(null))
                .ToDictionary(op => unchecked((ushort)op.Value));
            var result = new List<Row>();
            foreach (var handle in reader.MethodDefinitions)
            {
                var definition = reader.GetMethodDefinition(handle);
                if (definition.RelativeVirtualAddress == 0) continue;
                var body = pe.GetMethodBody(definition.RelativeVirtualAddress); var bytes = body.GetILBytes();
                var lines = new List<string>(); var refs = new List<string>(); int position = 0;
                while (position < bytes.Length)
                {
                    int offset = position; ushort code = bytes[position++];
                    if (code == 0xfe) code = (ushort)(0xfe00 | bytes[position++]);
                    var op = opcodes[code]; string operand = ""; int size = 0;
                    switch (op.OperandType)
                    {
                        case OperandType.InlineNone: break;
                        case OperandType.ShortInlineI: case OperandType.ShortInlineBrTarget: case OperandType.ShortInlineVar: size = 1; break;
                        case OperandType.InlineVar: size = 2; break;
                        case OperandType.InlineI: case OperandType.InlineBrTarget: case OperandType.ShortInlineR: size = 4; break;
                        case OperandType.InlineI8: case OperandType.InlineR: size = 8; break;
                        case OperandType.InlineSwitch: size = 4 + 4 * BitConverter.ToInt32(bytes, position); break;
                        case OperandType.InlineString:
                            operand = "string-sha256:" + Hash(reader.GetUserString(MetadataTokens.UserStringHandle(BitConverter.ToInt32(bytes, position) & 0xffffff))); size = 4; break;
                        case OperandType.InlineField: case OperandType.InlineMethod: case OperandType.InlineSig: case OperandType.InlineTok: case OperandType.InlineType:
                            operand = names.Entity(MetadataTokens.EntityHandle(BitConverter.ToInt32(bytes, position))); refs.Add(operand); size = 4; break;
                        default: throw new InvalidDataException("Unsupported consumer IL operand");
                    }
                    if (operand.Length == 0 && size > 0) operand = Convert.ToHexString(bytes.AsSpan(position, size));
                    if (op.OperandType == OperandType.InlineI) operand = BitConverter.ToInt32(bytes, position).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (op.OperandType == OperandType.ShortInlineI) operand = ((sbyte)bytes[position]).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    lines.Add(offset + ":" + op.Name + ":" + operand); position += size;
                }
                var locals = body.LocalSignature.IsNil ? "" : names.Entity(body.LocalSignature);
                var regions = body.ExceptionRegions.Select(region => region.Kind + ":" + region.TryOffset + ":" + region.TryLength + ":" + region.HandlerOffset + ":" + region.HandlerLength + ":" + region.FilterOffset + ":" + (region.CatchType.IsNil ? "" : names.Entity(region.CatchType)));
                var normalized = "max=" + body.MaxStack + ";init=" + body.LocalVariablesInitialized + ";locals=" + locals + "\n" + string.Join("\n", lines) + "\n" + string.Join("\n", regions);
                result.Add(new Row { Type = names.Entity(definition.GetDeclaringType()), Method = reader.GetString(definition.Name), Signature = names.MethodSignature(definition.DecodeSignature(names, (object)null)), BodySha256 = Hash(normalized), IlBytes = bytes.Length, References = refs.Distinct().OrderBy(value => value, StringComparer.Ordinal).ToArray(), ConfigurationInstructions = refs.Any(value => value.Contains("set_UiHang") || value.Contains("set_HandshakeTimeoutMs")) ? lines.ToArray() : new string[0] });
            }
            return result.ToArray();
        }
    }
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    private sealed class Names : ISignatureTypeProvider<string, object>
    {
        private readonly MetadataReader reader;
        public Names(MetadataReader reader) { this.reader = reader; }
        public string MethodSignature(MethodSignature<string> signature) => signature.Header.RawValue + ":g" + signature.GenericParameterCount + ":" + signature.ReturnType + "(" + string.Join(",", signature.ParameterTypes) + "):required=" + signature.RequiredParameterCount;
        public string Entity(EntityHandle handle)
        {
            if (handle.IsNil) return "nil";
            switch (handle.Kind)
            {
                case HandleKind.TypeDefinition:
                    var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle); var parent = type.GetDeclaringType();
                    return (parent.IsNil ? reader.GetString(type.Namespace) : Entity(parent)) + (parent.IsNil ? "." : "+") + reader.GetString(type.Name);
                case HandleKind.TypeReference:
                    var tr = reader.GetTypeReference((TypeReferenceHandle)handle);
                    return (tr.ResolutionScope.Kind == HandleKind.TypeReference ? Entity((TypeReferenceHandle)tr.ResolutionScope) + "+" : reader.GetString(tr.Namespace) + ".") + reader.GetString(tr.Name);
                case HandleKind.TypeSpecification: return reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(this, (object)null);
                case HandleKind.MethodDefinition:
                    var method = reader.GetMethodDefinition((MethodDefinitionHandle)handle);
                    return Entity(method.GetDeclaringType()) + "::" + reader.GetString(method.Name) + ":" + MethodSignature(method.DecodeSignature(this, (object)null));
                case HandleKind.FieldDefinition:
                    var field = reader.GetFieldDefinition((FieldDefinitionHandle)handle);
                    return Entity(field.GetDeclaringType()) + "::" + reader.GetString(field.Name) + ":" + field.DecodeSignature(this, (object)null);
                case HandleKind.MemberReference:
                    var member = reader.GetMemberReference((MemberReferenceHandle)handle);
                    return Entity(member.Parent) + "::" + reader.GetString(member.Name) + ":" + (member.GetKind() == MemberReferenceKind.Method ? MethodSignature(member.DecodeMethodSignature(this, (object)null)) : member.DecodeFieldSignature(this, (object)null));
                case HandleKind.MethodSpecification:
                    var specification = reader.GetMethodSpecification((MethodSpecificationHandle)handle);
                    return Entity(specification.Method) + "<" + string.Join(",", specification.DecodeSignature(this, (object)null)) + ">";
                case HandleKind.StandaloneSignature:
                    var standalone = reader.GetStandaloneSignature((StandaloneSignatureHandle)handle);
                    return standalone.GetKind() == StandaloneSignatureKind.LocalVariables ? "locals(" + string.Join(",", standalone.DecodeLocalSignature(this, (object)null)) + ")" : MethodSignature(standalone.DecodeMethodSignature(this, (object)null));
                case HandleKind.ModuleReference: return "module:" + reader.GetString(reader.GetModuleReference((ModuleReferenceHandle)handle).Name);
                default: return handle.Kind.ToString();
            }
        }
        public string GetArrayType(string element, ArrayShape shape) => element + "[rank=" + shape.Rank + ";size=" + string.Join(",", shape.Sizes) + ";lower=" + string.Join(",", shape.LowerBounds) + "]";
        public string GetByReferenceType(string element) => element + "&";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "function:" + MethodSignature(signature);
        public string GetGenericInstantiation(string generic, ImmutableArray<string> arguments) => generic + "<" + string.Join(",", arguments) + ">";
        public string GetGenericMethodParameter(object context, int index) => "!!" + index;
        public string GetGenericTypeParameter(object context, int index) => "!" + index;
        public string GetModifiedType(string modifier, string unmodified, bool required) => unmodified + (required ? " modreq(" : " modopt(") + modifier + ")";
        public string GetPinnedType(string element) => element + " pinned";
        public string GetPointerType(string element) => element + "*";
        public string GetPrimitiveType(PrimitiveTypeCode code) => code.ToString();
        public string GetSZArrayType(string element) => element + "[]";
        public string GetTypeFromDefinition(MetadataReader ignored, TypeDefinitionHandle handle, byte raw) => Entity(handle);
        public string GetTypeFromReference(MetadataReader ignored, TypeReferenceHandle handle, byte raw) => Entity(handle);
        public string GetTypeFromSpecification(MetadataReader ignored, object context, TypeSpecificationHandle handle, byte raw) => Entity(handle);
    }
}
