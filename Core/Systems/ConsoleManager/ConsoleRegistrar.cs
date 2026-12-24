#nullable enable
using Godot;
using Limbo.Console.Sharp;

namespace AKidsDream.Util.Identifiers.Commands;

public class ConsoleRegistrar
{
    private readonly string? _namespace;

    /// <summary>
    /// Creates a new ConsoleRegistrar with an optional mod key prefix to prevent conflicts.
    /// Commands are namespaced as "{modKey} {commandName}" when modKey is provided.
    /// </summary>
    public ConsoleRegistrar(string? @namespace = null)
    {
        _namespace = @namespace;
    }

    /// <summary>
    /// Registers a new command with the mod key prefix if set.
    /// </summary>
    public void RegisterCommand(Callable pFunc, string pName = "", string pDesc = "")
    {
        var namespacedCommand = NamespaceCommand(pName);
        LimboConsole.RegisterCommand(pFunc, namespacedCommand, pDesc);
    }

    /// <summary>
    /// Unregisters a command by its callable.
    /// </summary>
    public void UnregisterCommand(Callable pFunc)
    {
        LimboConsole.UnregisterCommand(pFunc);
    }

    /// <summary>
    /// Unregisters a command by its name.
    /// </summary>
    public void UnregisterCommand(string pName)
    {
        var namespacedName = NamespaceCommand(pName);
        LimboConsole.UnregisterCommand(namespacedName);
    }

    /// <summary>
    /// Checks if a command or alias is registered by the given name.
    /// </summary>
    public bool HasCommand(string pName)
    {
        var namespacedName = NamespaceCommand(pName);
        return LimboConsole.HasCommand(namespacedName);
    }

    /// <summary>
    /// Gets the description of a command by its name.
    /// </summary>
    public string GetCommandDescription(string pName)
    {
        var namespacedName = NamespaceCommand(pName);
        return LimboConsole.GetCommandDescription(namespacedName);
    }

    /// <summary>
    /// Registers an alias for a command.
    /// Aliases are namespaced with the mod key if set.
    /// </summary>
    public void AddAlias(string alias, string pCommandToRun)
    {
        var namespacedAlias = NamespaceCommand(alias);
        var namespacedCommand = NamespaceCommand(pCommandToRun);
        LimboConsole.AddAlias(namespacedAlias, namespacedCommand);
    }

    /// <summary>
    /// Removes an alias by name.
    /// </summary>
    public void RemoveAlias(string pName)
    {
        var namespacedName = NamespaceCommand(pName);
        LimboConsole.RemoveAlias(namespacedName);
    }

    /// <summary>
    /// Checks if an alias is registered by the given name.
    /// </summary>
    public bool HasAlias(string pName)
    {
        var namespacedName = NamespaceCommand(pName);
        return LimboConsole.HasAlias(namespacedName);
    }

    /// <summary>
    /// Gets the alias's actual command as an argument vector.
    /// </summary>
    public string[] GetAliasArgv(string pAlias)
    {
        var namespacedAlias = NamespaceCommand(pAlias);
        return LimboConsole.GetAliasArgv(namespacedAlias);
    }

    /// <summary>
    /// Registers a callable that should return an array of possible values for the given argument and command.
    /// The command name is namespaced with the mod key if set.
    /// </summary>
    public void AddArgumentAutocompleteSource(
        string pCommand,
        int pArgument,
        Callable pSource)
    {
        var namespacedCommand = NamespaceCommand(pCommand);
        LimboConsole.AddArgumentAutocompleteSource(namespacedCommand, pArgument, pSource);
    }

    /// <summary>
    /// Helper method to namespace a command name with the mod key.
    /// If modKey is null or empty, returns the original name.
    /// Otherwise returns "{modKey} {name}" format for LimboConsole.
    /// </summary>
    private string NamespaceCommand(string name)
    {
        if (string.IsNullOrEmpty(_namespace))
            return name;
        
        return $"{_namespace} {name}";
    }

    // -- Console Output Methods --

    /// <summary>Prints an info message to the console and the output</summary>
    public void Info(string pLine)
    {
        LimboConsole.Info(pLine);
    }

    /// <summary>Prints an error message to the console and the output</summary>
    public void Error(string pLine)
    {
        LimboConsole.Error(pLine);
    }

    /// <summary>Prints a warning message to the console and the output</summary>
    public void Warn(string pLine)
    {
        LimboConsole.Warn(pLine);
    }

    /// <summary>Prints a debug message to the console and the output</summary>
    public void Debug(string pLine)
    {
        LimboConsole.Debug(pLine);
    }
}