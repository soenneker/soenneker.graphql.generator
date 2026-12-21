using System.Linq;
using System.Threading.Tasks;
using Soenneker.GraphQL.Generator.Config;
using Soenneker.GraphQL.Generator.Dtos;
using Soenneker.Tests.HostedUnit;
using System.Threading;

namespace Soenneker.GraphQL.Generator.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class GraphQlGeneratorTests : HostedUnitTest
{
    public GraphQlGeneratorTests(Host host) : base(host)
    {
    }

    [Test]
    public async ValueTask Descriptions_and_multiple_arguments_preserve_escaping_and_order()
    {
        const string schema = "type Item { \"\"\"A & B < C > D\nNext &amp;\"\"\" label: String } " +
                              "type Query { item(id: ID!, limit: Int): Item }";
        GenerationResult result = new GraphQlGenerator().Generate(schema, new GeneratorConfig
        {
            Namespace = "Generated",
            OutputDirectory = "generated"
        });

        GeneratedFile model = result.Files.Single(file => file.RelativePath.EndsWith("/Item.cs"));
        await Assert.That(model.Content).Contains("/// A &amp; B &lt; C &gt; D");
        await Assert.That(model.Content).Contains("/// Next &amp;amp;");
        GeneratedFile builder = result.Files.Single(file => file.RelativePath.EndsWith("GetItemRequestBuilder.cs"));
        await Assert.That(builder.Content).Contains("$id: ID!, $limit: Int");
        await Assert.That(builder.Content).Contains("id: $id, limit: $limit");
    }

    [Test]
    public async ValueTask Repeated_result_types_keep_connection_fields_and_respect_cycles(CancellationToken cancellationToken)
    {
        const string schema = "type Item { item_id: ID! related: Item children: ItemConnection } " +
                              "type ItemConnection { nodes: [Child!]! } type Child { title: String } " +
                              "type Query { first_item: Item second_item: [Item!]! }";
        GenerationResult result = new GraphQlGenerator().Generate(schema, new GeneratorConfig
        {
            Namespace = "Generated",
            OutputDirectory = "generated",
            EmitJsonSerializerContext = false
        });

        foreach (string file in new[] { "GetFirstItemRequestBuilder.cs", "GetSecondItemRequestBuilder.cs" })
        {
            GeneratedFile builder = result.Files.Single(item => item.RelativePath.EndsWith(file));
            await Assert.That(builder.Content).Contains("{ item_id children { nodes { title } } }");
        }
        GeneratedFile transport = result.Files.Single(file => file.RelativePath.EndsWith("GraphQlHttpClient.cs"));
        await Assert.That(transport.Content).DoesNotContain("GraphQlJsonContext");
        await Assert.That(transport.Content).Contains("A JSON metadata resolver is required");
    }

    [Test]
    public async ValueTask Json_context_disambiguates_schema_and_collection_metadata()
    {
        const string schema = """
            interface BlockContent { id: ID! }
            type ListBlockContent implements BlockContent { id: ID! }
            type Object { content: [BlockContent!]! }
            type Query { objects: [Object!]! }
            """;
        GenerationResult result = new GraphQlGenerator().Generate(schema, new GeneratorConfig
        {
            Namespace = "Generated",
            OutputDirectory = "generated"
        });

        GeneratedFile context = result.Files.Single(file => file.RelativePath.EndsWith("GraphQlJsonContext.cs"));
        await Assert.That(context.Content).Contains("typeof(ListBlockContent), TypeInfoPropertyName = \"SchemaListBlockContentMetadata\"");
        await Assert.That(context.Content).Contains("typeof(global::System.Collections.Generic.List<Object>), TypeInfoPropertyName = \"SchemaObjectListMetadata\"");
    }

    [Test]
    public async ValueTask Json_context_includes_operation_variables_and_transport_envelope(CancellationToken cancellationToken)
    {
        var generator = new GraphQlGenerator();
        GenerationResult result = generator.Generate("type Query { item(id: String!): String }", new GeneratorConfig
        {
            Namespace = "Generated",
            OutputDirectory = "generated"
        });
        GeneratedFile context = result.Files.Single(file => file.RelativePath.EndsWith("GraphQlJsonContext.cs"));
        await Assert.That(context.Content).Contains("typeof(GraphQlRequest)");
        await Assert.That(context.Content).Contains("typeof(GetItemVariables)");
        GeneratedFile http = result.Files.Single(file => file.RelativePath.EndsWith("GraphQlHttpClient.cs"));
        await Assert.That(http.Content).Contains("options.MakeReadOnly();");
        await Assert.That(http.Content).Contains("new JsonSerializerOptions(serializerOptions)");
        await Assert.That(http.Content).Contains("JsonTypeInfo<GraphQlRequest>");
        await Assert.That(http.Content).Contains("JsonTypeInfo<GraphQlResponse<T>>");
    }

    [Test]
    public async ValueTask Request_builder_with_list_result_should_include_generic_collections_using(CancellationToken cancellationToken)
    {
        const string schema = "type Query { items: [String!]! }";
        var generator = new GraphQlGenerator();
        var config = new GeneratorConfig
        {
            Namespace = "Generated",
            OutputDirectory = "generated"
        };

        GenerationResult result = generator.Generate(schema, config);
        GeneratedFile requestBuilder = result.Files.Single(file => file.RelativePath.EndsWith("GetItemsRequestBuilder.cs"));

        await Assert.That(requestBuilder.Content).Contains("using System.Collections.Generic;");
        await Assert.That(requestBuilder.Content).Contains("ValueTask<List<string>?> GetValue");
        await Assert.That(requestBuilder.Content).Contains(".ConfigureAwait(false)");
        await Assert.That(requestBuilder.Content).DoesNotContain("Soenneker.Extensions");

        GeneratedFile httpClient = result.Files.Single(file => file.RelativePath.EndsWith("GraphQlHttpClient.cs"));
        await Assert.That(httpClient.Content).Contains(".ConfigureAwait(false)");
        await Assert.That(httpClient.Content).DoesNotContain("Soenneker.Extensions");
    }
}
