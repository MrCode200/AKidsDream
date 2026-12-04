#nullable enable
using Godot;
using System;
using AKidsDream.Abilities;
using AKidsDream.Managers.SaveSystems;
using AKidsDream.Utilities;
using Addons.TweenComp.Resources.Blueprint;

public partial class PoolBar : Control
{
    [Export] public PackedScene PoolItem = null!;
    [Export] public Node PoolItemsContainer = null!;

    private AbilityComponent? _selectedAbilityComp;
    private readonly System.Collections.Generic.Dictionary<StringName, PoolItem> _poolItemsMap = new();

    // -- LOGIC --
    public override void _Ready()
    {
        EventBus.Instance.AbilityCostUpdated += OnAbilityCostUpdated;
        EventBus.Instance.NewTileHovered += OnNewTileHovered;
        EventBus.Instance.AbilityDeselected += OnAbilityDeselected;
    }

    public override void _ExitTree()
    {
        EventBus.Instance.AbilityCostUpdated -= OnAbilityCostUpdated;
        EventBus.Instance.NewTileHovered -= OnNewTileHovered;
        EventBus.Instance.AbilityDeselected -= OnAbilityDeselected;
    }

    public void SetPool(AbilityComponent abilityComp)
    {
        if (_selectedAbilityComp?.Unit.UnitId == abilityComp.Unit.UnitId)
        {
            SetPoolItems(setAll: true);
            return;
        }

        _selectedAbilityComp = abilityComp;
        _poolItemsMap.Clear();

        foreach (var child in PoolItemsContainer.GetChildren())
        {
            child.QueueFree();
        }

        foreach (var (_, poolData) in _selectedAbilityComp.Pools)
        {
            var poolItem = PoolItem.Instantiate() as PoolItem;
            PoolItem.ResourceName = poolData.Name;
            poolItem!.SetPoolItem(poolData);
            PoolItemsContainer.AddChild(poolItem);
            _poolItemsMap[poolData.Name] = poolItem;
        }
    }

    private void SetPoolItems(StringName[]? poolsToSet = null, bool setAll = false)
    {
        if (_selectedAbilityComp == null) return;

        foreach (var (_, poolData) in _selectedAbilityComp.Pools)
        {
            if (!setAll && !poolsToSet.Contains(poolData.Name)) continue;
            if (_poolItemsMap.TryGetValue(poolData.Name, out var poolItem))
            {
                poolItem.SetPoolItem(poolData);
            }
        }
    }

    // -- EVENT HANDLERS --

    private void OnNewTileHovered(Unit caster, AbilityContext ctx, AbilityPayload payload)
    {
        if (_selectedAbilityComp?.Unit.UnitId != caster.UnitId || 
            !_poolItemsMap.TryGetValue(ctx.Ability.PoolName, out var poolItem)) return;

        if (payload.AccumulatedTargets.Count == 0)
        {
            ResetPoolPreviews();
            return;
        }
        
        var previewCost = ctx.Ability.GetCost(ctx, payload);

        poolItem.UpdatePoolPreview(previewCost);
    }

    private void OnAbilityCostUpdated(Unit unit, Ability ability, int newCount)
    {
        if (_selectedAbilityComp?.Unit.UnitId == unit.UnitId)
        {
            SetPoolItems([ability.PoolName]);
        }
    }

    private void OnAbilityDeselected(Unit unit)
    {
        if (_selectedAbilityComp?.Unit.UnitId == unit.UnitId)
            ResetPoolPreviews();
    }

    private void ResetPoolPreviews()
    {
        foreach (var poolItem in _poolItemsMap.Values)
        {
            poolItem.ResetPoolPreview();
        }
    }
}