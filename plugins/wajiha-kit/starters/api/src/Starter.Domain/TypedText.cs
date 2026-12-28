namespace Starter.Domain;

/// <summary>
/// What text a person typed may hold. Control characters are refused: nobody sees them, and PostgreSQL cannot store the
/// zero one, so without this rule it would be an error on our side.
/// </summary>
public static class TypedText
{
    /// <summary>One line: names, codes, and what is searched for.</summary>
    public const string OneLine = @"^[^\u0000-\u001F\u007F-\u009F]*$";

    /// <summary>Several lines: notes.</summary>
    public const string Lines = @"^[^\u0000]*$";
}
