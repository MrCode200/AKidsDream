#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using AKidsDream.Commands;
using AKidsDream.Utilities.ArgumentUtils;
using AKidsDream.Utilities.Logging;
using AKidsDream.Utilities.TypeExtensions;
using Godot;
using Limbo.Console.Sharp;
using Serilog;

namespace AKidsDream.Util.Identifiers.Commands;

public abstract partial class ConsoleCommandBase<T> : GodotObject, IConsoleCommand where T : ConsoleCommandBase<T>
{
    protected static readonly ILogger Log = GameLogger.For(typeof(T));

    public abstract void Init(GameContext context, ConsoleRegistrar registrar);
    public abstract void Exit(ConsoleRegistrar registrar);
    
    // --- Print Methods ---
    private static void PrintError(string raw, Type finalType, string error)
    {
        LimboConsole.Error(error);
        Log.Here().Err("Parsing of '{RawInput}' to type {TargetType} failed: {ErrorMessage}",
            raw, finalType, error);
    }

    private static void PrintError(string raw, Type finalType, IEnumerable<string> errors)
    {
        foreach (var err in errors)
            PrintError(raw, finalType, err);
    }
    
    // --- Validation Methods ---

    protected static bool StringIn(string raw, string[] options)
    {
        if (options.Contains(raw))
            return true;
        PrintError(raw, typeof(string), $"'{raw}' is not a valid option. Valid options are: {string.Join(", ", options)}");
        return false;
    }

    protected static bool TryInt(
        string raw,
        string name,
        out int result,
        int? min = null,
        int? max = null,
        int[]? allowedValues = null
    )
    {
        if (!ArgParser.TryInt(raw, name, out result, out var parseErr))
        {
            PrintError(raw, typeof(int), parseErr);
            return false;
        }

        if (!ValidateInt(result, min, max, allowedValues))
            return false;

        return true;
    }

    protected static bool ValidateInt(       
        int value,
        int? min = null,
        int? max = null,
        int[]? allowedValues = null)
    {
        if (!ArgValidator.ValidateInt(value, out var validationErrors, min, max, allowedValues))
        {
            PrintError(value.ToString(), typeof(int), validationErrors);
            return false;
        }
        
        return true;
    }

    protected static bool TryEnum<TEnum>(string raw, string name, out TEnum result)
        where TEnum : struct
    {
        if (ArgParser.TryEnum(raw, name, out result, out var errMsg)) return true;
        PrintError(raw, typeof(TEnum), errMsg);
        return false;
    }
}