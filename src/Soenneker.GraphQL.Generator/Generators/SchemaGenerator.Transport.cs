using Soenneker.Utils.PooledStringBuilders;
using Soenneker.GraphQL.Generator.Dtos;

namespace Soenneker.GraphQL.Generator.Generators;

/// <summary>
/// Generates transport types (request, response, error, client interfaces). Part of <see cref="SchemaGenerator"/>.
/// </summary>
internal sealed partial class SchemaGenerator
{
    private GeneratedFile GenerateGraphQlRequestFile()
    {
        var usings = CreateUsingSet(["System.Text.Json.Serialization"]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("public sealed class GraphQlRequest");
        sb.AppendLine("{");
        sb.AppendLine("    [JsonPropertyName(\"query\")]");
        sb.AppendLine("    public required string Query { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"variables\")]");
        sb.AppendLine("    public object? Variables { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"operationName\")]");
        sb.AppendLine("    public string? OperationName { get; init; }");
        sb.AppendLine("}");
        return new GeneratedFile("Transport/GraphQlRequest.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }

    private GeneratedFile GenerateGraphQlErrorFile()
    {
        var usings = CreateUsingSet(["System.Collections.Generic", "System.Text.Json.Serialization"]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("public sealed class GraphQlError");
        sb.AppendLine("{");
        sb.AppendLine("    [JsonPropertyName(\"message\")]");
        sb.AppendLine("    public string? Message { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"path\")]");
        sb.AppendLine("    public List<object>? Path { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"extensions\")]");
        sb.AppendLine("    public Dictionary<string, object>? Extensions { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"locations\")]");
        sb.AppendLine("    public List<GraphQlErrorLocation>? Locations { get; init; }");
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("public sealed class GraphQlErrorLocation");
        sb.AppendLine("{");
        sb.AppendLine("    [JsonPropertyName(\"line\")]");
        sb.AppendLine("    public int Line { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"column\")]");
        sb.AppendLine("    public int Column { get; init; }");
        sb.AppendLine("}");
        return new GeneratedFile("Transport/GraphQlError.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }

    private GeneratedFile GenerateGraphQlResponseFile()
    {
        var usings = CreateUsingSet(["System.Collections.Generic", "System.Text.Json.Serialization"]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("public sealed class GraphQlResponse<T>");
        sb.AppendLine("{");
        sb.AppendLine("    [JsonPropertyName(\"data\")]");
        sb.AppendLine("    public T? Data { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    [JsonPropertyName(\"errors\")]");
        sb.AppendLine("    public List<GraphQlError>? Errors { get; init; }");
        sb.AppendLine();
        sb.AppendLine("    public bool HasErrors => Errors is { Count: > 0 };");
        sb.AppendLine("}");
        return new GeneratedFile("Transport/GraphQlResponse.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }

    private GeneratedFile GenerateIGraphQlClientFile()
    {
        var usings = CreateUsingSet(["System.Threading", "System.Threading.Tasks"]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("public interface IGraphQlClient");
        sb.AppendLine("{");
        sb.AppendLine("    /// <remarks>Custom response and variable types require explicit JSON metadata in the client serializer options.</remarks>");
        sb.AppendLine("    ValueTask<GraphQlResponse<T>> Execute<T>(");
        sb.AppendLine("        string query,");
        sb.AppendLine("        object? variables = null,");
        sb.AppendLine("        CancellationToken cancellationToken = default);");
        sb.AppendLine("}");
        return new GeneratedFile("Transport/IGraphQlClient.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }

    private GeneratedFile GenerateGraphQlHttpClientFile()
    {
        var usings = CreateUsingSet(
        [
            "System",
            "System.Net.Http",
            "System.Net.Http.Json",
            "System.Text.Json",
            "System.Text.Json.Serialization.Metadata",
            "System.Threading",
            "System.Threading.Tasks"
        ]);
        var sb = new PooledStringBuilder();
        try
        {
        AppendHeader(ref sb, usings);
        sb.AppendLine("public sealed class GraphQlHttpClient : IGraphQlClient");
        sb.AppendLine("{");
        if (_config.EmitJsonSerializerContext)
            sb.AppendLine("    private static readonly JsonSerializerOptions _defaults = CreateDefaults();");
        sb.AppendLine("    private readonly HttpClient _httpClient;");
        sb.AppendLine("    private readonly JsonSerializerOptions _serializerOptions;");
        sb.AppendLine();
        if (_config.EmitJsonSerializerContext)
        {
            sb.AppendLine("    private static JsonSerializerOptions CreateDefaults()");
            sb.AppendLine("    {");
            sb.AppendLine($"        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) {{ TypeInfoResolver = {_config.JsonSerializerContextName}.Default }};");
            sb.AppendLine("        options.MakeReadOnly();");
            sb.AppendLine("        return options;");
            sb.AppendLine("    }");
            sb.AppendLine();
        }
        sb.AppendLine("    public GraphQlHttpClient(HttpClient httpClient, JsonSerializerOptions? serializerOptions = null)");
        sb.AppendLine("    {");
        sb.AppendLine("        _httpClient = httpClient;");
        if (_config.EmitJsonSerializerContext)
        {
            sb.AppendLine("        if (serializerOptions is null)");
            sb.AppendLine("        {");
            sb.AppendLine("            _serializerOptions = _defaults;");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            sb.AppendLine();
        }
        else
            sb.AppendLine("        if (serializerOptions is null) throw new ArgumentException(\"A JSON metadata resolver is required when context generation is disabled.\", nameof(serializerOptions));");
        sb.AppendLine("        _serializerOptions = new JsonSerializerOptions(serializerOptions);");
        if (_config.EmitJsonSerializerContext)
            sb.AppendLine($"        _serializerOptions.TypeInfoResolver ??= {_config.JsonSerializerContextName}.Default;");
        else
            sb.AppendLine("        if (_serializerOptions.TypeInfoResolver is null) throw new ArgumentException(\"A JSON metadata resolver is required when context generation is disabled.\", nameof(serializerOptions));");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public async ValueTask<GraphQlResponse<T>> Execute<T>(");
        sb.AppendLine("        string query,");
        sb.AppendLine("        object? variables = null,");
        sb.AppendLine("        CancellationToken cancellationToken = default)");
        sb.AppendLine("    {");
        sb.AppendLine("        var request = new GraphQlRequest");
        sb.AppendLine("        {");
        sb.AppendLine("            Query = query,");
        sb.AppendLine("            Variables = variables");
        sb.AppendLine("        };");
        sb.AppendLine();
        sb.AppendLine("        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(string.Empty, request, (JsonTypeInfo<GraphQlRequest>)_serializerOptions.GetTypeInfo(typeof(GraphQlRequest)), cancellationToken).ConfigureAwait(false);");
        sb.AppendLine("        response.EnsureSuccessStatusCode();");
        sb.AppendLine();
        sb.AppendLine("        GraphQlResponse<T>? payload = await response.Content.ReadFromJsonAsync((JsonTypeInfo<GraphQlResponse<T>>)_serializerOptions.GetTypeInfo(typeof(GraphQlResponse<T>)), cancellationToken).ConfigureAwait(false);");
        sb.AppendLine("        return payload ?? throw new InvalidOperationException(\"GraphQL response body was null.\");");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return new GeneratedFile("Transport/GraphQlHttpClient.cs", sb.ToString());
        }
        finally
        {
            sb.Dispose();
        }
    }
}
