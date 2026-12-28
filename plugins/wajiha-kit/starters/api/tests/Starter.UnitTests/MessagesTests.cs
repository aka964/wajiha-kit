using System.Collections;
using System.Globalization;
using System.Resources;
using Starter.Api.Http;
using Starter.Application.Notifications;
using Starter.Domain;

namespace Starter.UnitTests;

/// <summary>A code or a validation message with no text would show its key to the user.</summary>
public class MessagesTests
{
    [Theory]
    [InlineData("")]
    [InlineData("ar")]
    public void EveryErrorCode_HasAMessage(string language)
    {
        var codes = typeof(ErrorCodes).GetFields().Select(field => (string)field.GetValue(null)!);

        Assert.Empty(codes.Except(KeysOf(language)));
    }

    [Fact]
    public void EveryNotice_HasATitleAndAText() =>
        Assert.Empty(Notices.Kinds.SelectMany(kind => new[] { $"NOTICE_{kind}", $"NOTICE_{kind}_TEXT" }).Except(KeysOf("")));

    [Fact]
    public void BothLanguages_HaveTheSameMessages() => Assert.Equal(KeysOf("").Order(), KeysOf("ar").Order());

    private static string[] KeysOf(string language)
    {
        var resources = new ResourceManager(typeof(Messages))
            .GetResourceSet(CultureInfo.GetCultureInfo(language), createIfNotExists: true, tryParents: false)!;
        return [.. resources.Cast<DictionaryEntry>().Select(entry => (string)entry.Key)];
    }
}
