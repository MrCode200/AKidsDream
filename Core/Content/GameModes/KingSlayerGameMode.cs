using System;
using System.Linq;
using AKidsDream.Abilities.Effects;
using AKidsDream.Commands;
using AKidsDream.Core.Content;
using AKidsDream.Utilities;
using AKidsDream.Core.Managers.GameModeManager;
using AKidsDream.GameBoard;
using AKidsDream.Managers.SaveSystem.Resources;
using AKidsDream.Managers.SaveSystems;
using Godot;

namespace AKidsDream.Core.Managers;

public partial class KingSlayerGameMode : Node, IGameMode
{
    private PlayerTeamRegistry _playerTeamRegistry;
    private int _remainingPlayers;

    public override void _Ready()
    {
        EventBus.Instance.UnitKilled += OnUnitKilled;
    }

    public override void _ExitTree()
    {
        EventBus.Instance.UnitKilled -= OnUnitKilled;
    }

    public void Init(GameContext ctx)
    {
        _playerTeamRegistry = ctx.PlayerTeamRegistry;
        _remainingPlayers = _playerTeamRegistry.PlayerCount;
    }

    public void OnNewGame(GameContext ctx)
    {
        SetupPlayers(ctx.Board.State);
        SpawnKings(ctx.Board, ctx.EntityLayer);
    }

    private void SetupPlayers(BoardState boardState)
    {
        var i = 0;
        foreach (var player in _playerTeamRegistry.GetAllPlayers())
        {
            var spawnPattern = new RectPattern();
            spawnPattern.FromCenter = true;

            switch (i)
            {
                case 0:
                    player.OwnedOriginTile = new Vector2I((boardState.Width - 1) / 2, boardState.Height - 1);
                    spawnPattern.Size = new Vector2I(boardState.Width, 2);
                    break;
                case 1:
                    player.OwnedOriginTile = new Vector2I((boardState.Width - 1) / 2, 0);
                    spawnPattern.Size = new Vector2I(boardState.Width, 4);
                    break;
                case 2:
                    player.OwnedOriginTile = new Vector2I(boardState.Width - 1, (boardState.Height + 1) / 2);
                    spawnPattern.Size = new Vector2I(2, boardState.Height);
                    break;
                case 3:
                    player.OwnedOriginTile = new Vector2I(0, (boardState.Height + 1) / 2);
                    spawnPattern.Size = new Vector2I(2, boardState.Height);
                    break;
                default:
                    throw new NotSupportedException("Player's count above 4 is not Support for this game Mode");
            }

            player.OwnedAreaPatter = spawnPattern;
            i++;
        }
    }

    private void SpawnKings(Board board, Node entityLayer)
    {
        var kingPrefab = ResourceLoader.Load<PackedScene>(UnitPaths.KingScene);
        var kingDefinition = Global.UnitRegistry.Get(nameof(UnitTypeName.King));
        
        foreach (var player in _playerTeamRegistry.GetAllPlayers())
        {
            var newKing = kingPrefab.Instantiate<Unit>();
            newKing.Init(
                player,
                player.OwnedOriginTile,
                board,
                displayName: kingDefinition?.DisplayName
            );
            entityLayer.AddChild(newKing);
        }
    }
    // ----------------------------------------------- SIGNAL HANDLERS -----------------------------------------------

    // CHECK:
    // how to create a moddable end screen...
    // IDEA: add another system to display screens? controls? at x place at the center
    // it would add it to the ui tree, its like a transparent screen overlay...
    // IDEA: hold reference in ctx to (this relative screen node which is always centered where also the cards lie...)?
    // Allow to disable the win screen to go over the battlefield again, but battlefield all functions need to be blocked
    // thus create a unviersal method which blocks all in BlockManager (?... good idea?)
    private void OnUnitKilled(Unit unit)
    {
        if (unit.UnitTypeName != nameof(UnitTypeName.King))
            return;

        _playerTeamRegistry.GetPlayer(unit.OwnerId).Defeated = true;
        _remainingPlayers--;

        // run check at the end so that when damaging unit, it can still draw, on after all abilities have ended
        if (_remainingPlayers == 1)
        {
            var winner = _playerTeamRegistry.GetAllPlayers().First(p => !p.Defeated);
            GD.Print($"{winner.Name} wins!");
        }
        else if (_remainingPlayers == 0)
        {
            // Theoretically draw impossible
            // Though in future when adding controlled calls, then at the end when check is done 
            // could happen that all unit state changes happen then game mode result is checked
            // No-te: the above would make it less efficient (each round call vs each death call) 
            // Is draw liked to have?
            // if not one could move check if all kings dead through registration of check at the end here, then remove 
            // ergo: its own registration again (so when king die, check at end of round how many alive, else dont check)
            GD.Print("Draw...");
        }
    }
}