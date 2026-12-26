using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi;
using Starter.Api.Http;

namespace Starter.Api.OpenApi;

/// <summary>
/// The OpenAPI document. The framework writes the paths and schemas from the controllers; this adds what it cannot see:
/// the error answers, the permission of each operation, and the headers.
/// </summary>
public static class ApiDocument
{
    private const string BearerScheme = "bearer";
    private const string ProblemJson = "application/problem+json";

    public static IServiceCollection AddApiDocument(this IServiceCollection services) => services.AddOpenApi("v1", options =>
    {
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo { Title = "Starter API", Version = "v1" };
            // The host differs per environment, and the test that writes the file would put its own here.
            document.Servers = [];
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                [BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "The accessToken of signIn.",
                },
            };
            return Task.CompletedTask;
        });
        options.AddOperationTransformer(DescribeOperationAsync);
        options.AddSchemaTransformer((schema, context, _) =>
        {
            schema.Description = SameOnEverySystem(schema.Description);
            if (context.JsonPropertyInfo?.AttributeProvider is { } property)
            {
                DescribeProperty(schema, property.GetCustomAttributes(inherit: true));
            }

            return Task.CompletedTask;
        });
    });

    /// <summary>
    /// A comment of several lines comes out with the line ending of the machine that built it. The document is committed, so
    /// Windows and Linux must write the same one.
    /// </summary>
    private static string? SameOnEverySystem(string? text) => text?.ReplaceLineEndings("\n");

    /// <summary>Says in the schema what the attributes of a property mean and the framework leaves out.</summary>
    private static void DescribeProperty(OpenApiSchema schema, object[] attributes)
    {
        schema.ReadOnly |= attributes.OfType<ReadOnlyAttribute>().Any();
        if (attributes.OfType<EmailAddressAttribute>().Any())
        {
            schema.Format = "email";
        }

        if (attributes.OfType<DataTypeAttribute>().Any(type => type.DataType is DataType.Password))
        {
            schema.Format = "password";
            schema.WriteOnly = true;
        }

        if (schema.MinLength is null or 0)
        {
            schema.MinLength = attributes.OfType<RequiredAttribute>().Any() ? 1 : null;
        }

        // Left out when empty, so null never travels.
        if (attributes.OfType<JsonIgnoreAttribute>().Any(rule => rule.Condition is JsonIgnoreCondition.WhenWritingNull))
        {
            schema.Type &= ~JsonSchemaType.Null;
        }
    }

    private static async Task DescribeOperationAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var failures = metadata.OfType<FailsWithAttribute>().ToList();
        operation.Responses ??= [];
        operation.Summary = SameOnEverySystem(operation.Summary);
        operation.Description = SameOnEverySystem(operation.Description);
        DescribeRequest(operation, context);

        if (operation.Parameters is { Count: > 0 } || operation.RequestBody is not null)
        {
            failures.Insert(0, new FailsWithAttribute(400, ApiProblems.CodeOf(400)));
        }

        if (!metadata.OfType<IAllowAnonymous>().Any())
        {
            var permission = metadata.OfType<IAuthorizeData>().Select(rule => rule.Policy).FirstOrDefault(name => name is not null);
            operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [] }];
            failures.Add(new FailsWithAttribute(401, ApiProblems.CodeOf(401)));
            if (permission is not null)
            {
                operation.AddExtension("x-permissions", new JsonNodeExtension(new JsonArray(permission)));
                failures.Add(new FailsWithAttribute(403, ApiProblems.CodeOf(403)));
            }
        }

        if (metadata.OfType<AcceptsIfMatchAttribute>().Any())
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Description = "The ETag of the version being changed.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                Example = JsonValue.Create("\"812\""),
            });
        }

        foreach (var (status, response) in operation.Responses)
        {
            if (status.StartsWith('2') && response is OpenApiResponse success)
            {
                DescribeSuccess(success, status, metadata);
            }
        }

        var problem = await context.GetOrCreateSchemaAsync(typeof(ApiProblem), null, cancellationToken);
        context.Document?.AddComponent(nameof(ApiProblem), problem);
        foreach (var group in failures.GroupBy(failure => failure.Status).OrderBy(group => group.Key))
        {
            operation.Responses[group.Key.ToString(CultureInfo.InvariantCulture)] = new OpenApiResponse
            {
                Description = $"{ReasonPhrases.GetReasonPhrase(group.Key)}: {string.Join(", ", group.Select(failure => failure.Code))}",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    [ProblemJson] = new OpenApiMediaType
                    {
                        Schema = new OpenApiSchemaReference(nameof(ApiProblem), context.Document),
                        Examples = group.ToDictionary(failure => failure.Code, ExampleOf),
                    },
                },
            };
        }
    }

    private static void DescribeRequest(OpenApiOperation operation, OpenApiOperationTransformerContext context)
    {
        foreach (var source in context.Description.ParameterDescriptions)
        {
            if (source.ModelMetadata is DefaultModelMetadata metadata
                && operation.Parameters?.FirstOrDefault(row => row.Name == source.Name) is OpenApiParameter parameter)
            {
                parameter.Description ??= metadata.Attributes.Attributes.OfType<DescriptionAttribute>().FirstOrDefault()?.Description;
                if (parameter.Schema is OpenApiSchema { MinLength: 0 } schema)
                {
                    schema.MinLength = null;
                }
            }
        }

        if (operation.RequestBody is OpenApiRequestBody body)
        {
            body.Content = JsonOnly(body.Content);
            // A body that may be left out is described as "null or the model". "Not required" says it better.
            foreach (var media in body.Content!.Values)
            {
                if (media.Schema is { OneOf: { Count: 2 } choices } && choices.OfType<OpenApiSchemaReference>().SingleOrDefault() is { } model)
                {
                    media.Schema = model;
                    body.Required = false;
                }
            }
        }
    }

    /// <summary>The API reads and writes JSON; the framework also lists text/plain, text/json and others.</summary>
    private static IDictionary<string, OpenApiMediaType>? JsonOnly(IDictionary<string, OpenApiMediaType>? content) =>
        content is not null && content.TryGetValue("application/json", out var json)
            ? new Dictionary<string, OpenApiMediaType> { ["application/json"] = json }
            : content;

    private static void DescribeSuccess(OpenApiResponse success, string status, IList<object> metadata)
    {
        success.Content = JsonOnly(success.Content);
        if (metadata.OfType<HasEntityTagAttribute>().Any())
        {
            AddHeader(success, "ETag", "The version of the record.");
        }

        if (status is "201")
        {
            AddHeader(success, "Location", "Where the new record is.");
        }
    }

    private static void AddHeader(OpenApiResponse response, string name, string description)
    {
        response.Headers ??= new Dictionary<string, IOpenApiHeader>();
        response.Headers[name] = new OpenApiHeader
        {
            Description = description,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        };
    }

    private static IOpenApiExample ExampleOf(FailsWithAttribute failure)
    {
        var message = Text(failure.Code);
        var body = new JsonObject
        {
            ["type"] = "about:blank",
            ["title"] = ReasonPhrases.GetReasonPhrase(failure.Status),
            ["status"] = failure.Status,
            ["detail"] = message,
            ["code"] = failure.Code,
        };
        if (failure.Field is not null)
        {
            body["errors"] = new JsonObject { [failure.Field] = new JsonArray(message) };
        }

        return new OpenApiExample { Value = body };
    }

    /// <summary>Always English, whatever language asked for the document.</summary>
    private static string Text(string code) =>
        new System.Resources.ResourceManager(typeof(Messages)).GetString(code, CultureInfo.InvariantCulture) ?? code;
}
