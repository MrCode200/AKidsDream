#nullable enable

using System;

namespace AKidsDream.Utilities.Errors;

public interface IGameError
{
    string Code { get; }
    string Message { get; }
}

public abstract record GameError(string Code, string Message) : IGameError
{
    public override string ToString() => $"[{Code}] {Message}";
}

public record UnexpectedError(Exception Error) : GameError("UNEXPECTED_ERROR", $"Unexpected error: {Error}");
public record NodeNotFoundError(string NodeName) : GameError("NODE_NOT_FOUND", $"Node not found: {NodeName}");