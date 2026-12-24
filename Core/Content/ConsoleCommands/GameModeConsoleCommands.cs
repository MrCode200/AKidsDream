using System;
using AKidsDream.Commands;
using AKidsDream.Utilities.Logging;
using Godot;
using Limbo.Console.Sharp;

namespace AKidsDream.Util.Identifiers.Commands;

public partial class GameModeConsoleCommands : ConsoleCommandBase<GameModeConsoleCommands>
{
    private GameContext _context = null!;
    
    public override void Init(GameContext context)
    {
        _context = context;
        
        LimboConsole.AddAlias("gm", "game_mode");
        LimboConsole.AddAlias("ong", "on_new_game");
        
        LimboConsole.RegisterCommand(new Callable(this, nameof(GetGameMode)), "game_mode get", 
            "Returns the current active game mode.");
        LimboConsole.RegisterCommand(new Callable(this, nameof(OnNewGame)), "game_mode on_new_game", 
            "Runs the the OnNewGame function of the GameMode.");
    }

    public override void Exit()
    {
        LimboConsole.RemoveAlias("gm");
        LimboConsole.RemoveAlias("ong");
        LimboConsole.UnregisterCommand("game_mode get");
        LimboConsole.UnregisterCommand("game_mode on_new_game");
    }
    
    public void GetGameMode()
    {
        LimboConsole.Info($"GameMode: {_context.GameModeLoader.GameModeName}");
        LimboConsole.PrintBoxed(_context.GameModeLoader.GameModeName);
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