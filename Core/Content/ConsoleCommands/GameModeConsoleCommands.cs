using System;
using AKidsDream.Commands;
using AKidsDream.Utilities.Logging;
using Godot;
using Limbo.Console.Sharp;

namespace AKidsDream.Util.Identifiers.Commands;

public partial class GameModeConsoleCommands : ConsoleCommandBase<GameModeConsoleCommands>
{
    private GameContext _context = null!;
    
    public override void Init(GameContext context, ConsoleRegistrar registrar)
    {
        _context = context;
        
        registrar.AddAlias("gm", "game_mode");
        registrar.AddAlias("ong", "on_new_game");
        
        registrar.RegisterCommand(new Callable(this, nameof(GetGameMode)), "game_mode get", 
            "Returns the current active game mode.");
        registrar.RegisterCommand(new Callable(this, nameof(OnNewGame)), "game_mode on_new_game", 
            "Runs the the OnNewGame function of the GameMode.");
    }

    public override void Exit(ConsoleRegistrar registrar)
    {
        registrar.RemoveAlias("gm");
        registrar.RemoveAlias("ong");
        registrar.UnregisterCommand("game_mode get");
        registrar.UnregisterCommand("game_mode on_new_game");
    }
    
    public void GetGameMode()
    {
        LimboConsole.PrintBoxed(_context.GameModeLoader.GameModeName);
        
        LimboConsole.Info($"GameMode: {_context.GameModeLoader.GameModeDefinition.DisplayName}");
        LimboConsole.Info($"ID: {_context.GameModeLoader.GameModeDefinition.Id}");
        LimboConsole.Info($"Description:" + _context.GameModeLoader.GameModeDefinition.Description);
    }

    public void OnNewGame()
    {
        try
        {
            _context.GameModeLoader.GameMode.OnNewGame(_context);
            LimboConsole.Info("IGameMode.OnNewGame() ran successfully");
            Log.Here().Debug("IGameMode.OnNewGame() ran successfully");
        }
        catch (Exception e)
        {
            LimboConsole.Error(e.Message);
            Log.Here().Err(e, "Error running IGameMode.OnNewGame()");
        }
    }
}