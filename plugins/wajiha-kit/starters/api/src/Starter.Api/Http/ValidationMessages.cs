using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Starter.Api.Http;

/// <summary>The class that names <c>Messages.*.resx</c>: every text a user can read, in each language.</summary>
public sealed class Messages;

/// <summary>
/// Points the standard validation attributes at the message files, so a model only says <c>[Required]</c> and the user
/// reads it in their language.
/// </summary>
internal sealed class ValidationMessages : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        // A query parameter renamed with [FromQuery(Name = "q")] is validated under that name too. Without this the
        // framework looks for the property's own name, finds nothing, and refuses the request with no reason.
        var wireName = context.Attributes.OfType<IModelNameProvider>().Select(source => source.Name).FirstOrDefault();
        if (wireName is not null)
        {
            context.ValidationMetadata.ValidationModelName = wireName;
        }

        foreach (var rule in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            // The email rule brings an English text of its own, so it is replaced rather than filled in.
            if (rule is EmailAddressAttribute)
            {
                rule.ErrorMessage = "InvalidEmail";
            }

            rule.ErrorMessage ??= rule switch
            {
                RequiredAttribute => "Required",
                StringLengthAttribute { MinimumLength: > 0 } => "LengthBetween",
                StringLengthAttribute => "TooLong",
                RangeAttribute => "OutOfRange",
                _ => "InvalidValue",
            };
        }
    }

    /// <summary>The same for a value that cannot even be read, such as <c>?page=abc</c>.</summary>
    public static void ApplyTo(DefaultModelBindingMessageProvider provider)
    {
        // Read when an error happens, in that request's language.
        provider.SetAttemptedValueIsInvalidAccessor((_, _) => Text("InvalidValue"));
        provider.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => Text("InvalidValue"));
        provider.SetUnknownValueIsInvalidAccessor(_ => Text("InvalidValue"));
        provider.SetNonPropertyUnknownValueIsInvalidAccessor(() => Text("InvalidValue"));
        provider.SetValueIsInvalidAccessor(_ => Text("InvalidValue"));
        provider.SetValueMustBeANumberAccessor(_ => Text("InvalidValue"));
        provider.SetNonPropertyValueMustBeANumberAccessor(() => Text("InvalidValue"));
        provider.SetValueMustNotBeNullAccessor(_ => Text("Required"));
        provider.SetMissingBindRequiredValueAccessor(_ => Text("Required"));
        provider.SetMissingKeyOrValueAccessor(() => Text("Required"));
        provider.SetMissingRequestBodyRequiredValueAccessor(() => Text("Required"));
    }

    private static readonly System.Resources.ResourceManager Resources = new(typeof(Messages));

    private static string Text(string key) =>
        Resources.GetString(key, System.Globalization.CultureInfo.CurrentUICulture) ?? key;
}
