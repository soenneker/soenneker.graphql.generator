using Soenneker.Utils.PooledStringBuilders;
using GraphQLParser.AST;
using Soenneker.GraphQL.Generator.Dtos;
using Soenneker.GraphQL.Generator.Utils;

namespace Soenneker.GraphQL.Generator.Generators;

/// <summary>
/// Generates the JsonSerializerContext for source-generated serialization. Part of <see cref="SchemaGenerator"/>.
/// </summary>
internal sealed partial class SchemaGenerator
{
    private GeneratedFile GenerateJsonContext(GraphQLDocument document)
    {
        var allTypes = new HashSet<string>(StringComparer.Ordinal);

        foreach (ASTNode definition in document.Definitions)
        {
            switch (definition)
            {
                case GraphQLObjectTypeDefinition obj:
                    if (!IsBuiltInRootType(NameOf(obj.Name)) || _config.EmitRootTypes)
                        allTypes.Add(CSharpNaming.ToClrTypeName(NameOf(obj.Name)));
                    break;
                case GraphQLInputObjectTypeDefinition input:
                    allTypes.Add(CSharpNaming.ToClrTypeName(NameOf(input.Name)));
                    break;
                case GraphQLEnumTypeDefinition enm:
                    allTypes.Add(CSharpNaming.ToClrTypeName(NameOf(enm.Name)));
                    break;
            }
        }

        allTypes.Add("GraphQlRequest");
        allTypes.Add("GraphQlError");
        allTypes.Add("GraphQlErrorLocation");

        GraphQLObjectTypeDefinition? queryRoot = FindObjectType(_config.QueryRootTypeName);
        GraphQLObjectTypeDefinition? mutationRoot = FindObjectType(_config.MutationRootTypeName);

        if (queryRoot?.Fields?.Items is { Count: > 0 })
        {
            foreach (GraphQLFieldDefinition field in queryRoot.Fields.Items)
            {
                allTypes.Add(CSharpNaming.ToOperationDataTypeName(NameOf(field.Name), "Query"));
                if (field.Arguments?.Items is { Count: > 0 })
                    allTypes.Add(CSharpNaming.ToOperationRequestName(NameOf(field.Name), "Query"));
            }
        }

        if (mutationRoot?.Fields?.Items is { Count: > 0 })
        {
            foreach (GraphQLFieldDefinition field in mutationRoot.Fields.Items)
            {
                allTypes.Add(CSharpNaming.ToOperationDataTypeName(NameOf(field.Name), "Mutation"));
                if (field.Arguments?.Items is { Count: > 0 })
                    allTypes.Add(CSharpNaming.ToOperationRequestName(NameOf(field.Name), "Mutation"));
            }
        }

        var usings = CreateUsingSet(["System.Text.Json.Serialization"]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("[JsonSourceGenerationOptions(");
        sb.AppendLine("    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,");
        sb.AppendLine("    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,");
        sb.AppendLine("    WriteIndented = true)]");
        foreach (string type in allTypes.OrderBy(static x => x, StringComparer.Ordinal))
        {
            // The error path contains List<object>, which has the same inferred name as List<Schema.Object>.
            if (type == "Object")
                sb.AppendLine("[JsonSerializable(typeof(global::System.Collections.Generic.List<Object>), TypeInfoPropertyName = \"SchemaObjectListMetadata\")]");

            sb.Append("[JsonSerializable(typeof(");
            sb.Append(type);
            sb.Append(")");
            // Schema types can otherwise collide with System.Object or inferred List<T> metadata names.
            if (type == "Object" || (type.StartsWith("List", StringComparison.Ordinal) &&
                (allTypes.Contains(type[4..]) || _interfaceTypes.ContainsKey(type[4..]))))
            {
                sb.Append(", TypeInfoPropertyName = \"Schema");
                sb.Append(type);
                sb.Append("Metadata\"");
            }
            sb.AppendLine(")]");
            sb.Append("[JsonSerializable(typeof(GraphQlResponse<");
            sb.Append(type);
            sb.AppendLine(">))]");
        }
        sb.Append("public partial class ");
        sb.Append(_config.JsonSerializerContextName);
        sb.Append(" : JsonSerializerContext");
        sb.AppendLine();
        sb.AppendLine("{");
        sb.AppendLine("}");
        return new GeneratedFile($"Transport/{_config.JsonSerializerContextName}.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }
}
