#nullable enable
using AKidsDream.Utilities;
using AKidsDream.Utilities.Logging;
using AKidsDream.Controllers;
using AKidsDream.Core.Managers;
using AKidsDream.Core.Managers.ModManager;
using AKidsDream.Entities.Cards;
using AKidsDream.Util.Identifiers;
using AKidsDream.Util.Identifiers.Commands;
using Godot;
using Serilog;

namespace AKidsDream.Core.Content;

public static class CoreContentInitializer
{
    private static readonly ILogger Log = GameLogger.For(typeof(CoreContentInitializer));
    
    public static void RegisterCoreContent(IContentRegistrar? registrar = null)
    {
        registrar ??= new ContentRegistrar(NamespacedKey.DefaultNamespace);

        // Register core units
        registrar.RegisterUnit("soldier", new UnitDefinition(
            DisplayName: "Soldier",
            Description: "Standard melee warrior",
            Icon: null,
            Prefab: ResourceLoader.Load<PackedScene>(UnitPaths.SoldierScene),
            DefaultStats: ResourceLoader.Load<UnitStatsData>(UnitPaths.SoldierStats)
        ));

        // Register core cards
        var soldierCardData = ResourceLoader.Load<AbilityCardData>(CardPaths.SoldierCardData);
        if (soldierCardData != null)
        {
            registrar.RegisterCard(CardIds.SpawnSoldier, new CardDefinition(
                CardData: soldierCardData
            ));
        }

        // Register core game modes
        registrar.RegisterGameMode(GameModeIds.KingSlayer, new GameModeDefinition(
            DisplayName: "King Slayer",
            Description: "Defeat the enemy king to win",
            Factory: ctx => new KingSlayerGameMode()
        ));

        // Register core controllers
        var controllerPath = nameof(ControllerType.PlayerInteractionController).ToSnakeCase();
        registrar.RegisterController(controllerPath, new ControllerDefinition(
            DisplayName: "Player Interaction Controller",
            Description: "Standard player interaction controller",
            Factory: (ctx, playerData) => new PlayerInteractionController(ctx, playerData)
        ));

        // Register core console commands
        registrar.RegisterConsoleCommand(CommandIds.CrudUnitCommand, new ConsoleCommandDefinition(
            Command: new UnitCrudConsoleCommands()
        ));
        
        Log.Here().Info("Core content registered");
    }
}
