using System;
using AKidsDream.Commands;
using AKidsDream.Core.Content;
using AKidsDream.Utilities.Logging;
using AKidsDream.Managers.SaveSystems;
using Godot;
using Serilog;

namespace AKidsDream.Core.Managers.GameModeManager;

public interface IGameMode
{
    public void Init(GameContext ctx);
    public void OnNewGame(GameContext ctx);
}

public partial class GameModeLoader : Node
{
    private string _gameModeName;
    private Node _gameModeNode;
    private IGameMode _gameMode;
    private GameModeDefinition _gameModeDefinition;
    
    public Node GameModeNode => _gameModeNode;
    public IGameMode GameMode => _gameMode;
    public string GameModeName => _gameModeName;
    public GameModeDefinition GameModeDefinition => _gameModeDefinition;

    public void Init(string mode, GameContext ctx, bool isNewGame = false)
    {
        var gameModeDef = Global.GameModeRegistry.Get(mode);
        IGameMode gameMode = gameModeDef.Factory(ctx);
        gameMode.Init(ctx);
        if (isNewGame)
            gameMode.OnNewGame(ctx);

        if (gameMode is not Node node) 
            throw new Exception($"Game mode {mode} is not of type node");
        
        AddChild(node);

        _gameModeDefinition = gameModeDef;
        _gameModeNode = node;
        _gameMode = gameMode;
        _gameModeName = mode;
    }
}