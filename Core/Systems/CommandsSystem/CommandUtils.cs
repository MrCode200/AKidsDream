#nullable enable
using System.Threading.Tasks;
using AKidsDream.Utilities.Errors;
using AKidsDream.Utilities.Results;
using AKidsDream.Core.Managers;
using AKidsDream.Core.Managers.Audio;
using AKidsDream.Core.Managers.GameModeManager;
using AKidsDream.Core.Teams;
using AKidsDream.Entities.Cards;
using AKidsDream.GameBoard;
using AKidsDream.Managers;
using AKidsDream.Managers.SaveSystems;
using Godot;

namespace AKidsDream.Commands;

/// <summary>
/// Base interface for all commands.
/// </summary>
public interface IBaseCommand { }

/// <summary>
/// A command that can be executed in the game.
/// </summary>
public interface IGameCommand : IBaseCommand
{
    Result<GameError> Execute(GameContext context);
}

/// <summary>
/// An async command that can be executed in the game.
/// </summary>
public interface IAsyncGameBaseCommand : IBaseCommand
{
    Task<Result<GameError>> ExecuteAsync(GameContext context);
}

public sealed class GameContext(
    GameManager gameManager,
    PlayerTeamRegistry playerTeamRegistry,
    TeamRelationResolver teamRelationResolver,
    Board board,
    EventBus eventBus,
    GameLoopManager gameLoopManager,
    GameModeLoader gameModeLoader,
    AbilityVisualizer abilityVisualizer,
    AudioManager audioManager,
    BlockingManager blockingManager,
    Node entityLayer,
    CommandExecutor commandExecutor,
    PlayerHand playerHand
)
{
    public GameManager GameManager { get; } = gameManager;
    public Board Board { get; } = board;
    public EventBus EventBus { get; } = eventBus;
    public GameLoopManager GameLoopManager { get; } = gameLoopManager;
    public GameModeLoader GameModeLoader { get; } = gameModeLoader;
    public AbilityVisualizer AbilityVisualizer { get; } = abilityVisualizer;
    public AudioManager AudioManager { get; } = audioManager;
    public BlockingManager BlockingManager { get; } = blockingManager;
    public Node EntityLayer { get; } = entityLayer;
    public CommandExecutor CommandExecutor { get; } = commandExecutor;
    public PlayerTeamRegistry PlayerTeamRegistry { get; } = playerTeamRegistry;
    public TeamRelationResolver TeamRelationResolver { get; } = teamRelationResolver;
    public PlayerHand PlayerHand { get; } = playerHand;

    public SceneTree GetTree() => GameManager.GetTree();
}
