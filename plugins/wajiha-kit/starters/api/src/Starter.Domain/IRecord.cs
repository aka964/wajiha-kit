namespace Starter.Domain;

/// <summary>
/// A record people work with. Every saved change to one is written to the change log by itself, under this name, so the log
/// can still say what a deleted record was.
/// </summary>
public interface IRecord
{
    Guid Id { get; }

    string RecordName { get; }
}
