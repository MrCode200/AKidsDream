using System;
using System.Collections.Generic;
using Addons.TemplateCreator.Resources;
using Addons.TemplateCreator.Resources.TemplateObjectType;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class TemplateDisplayTree : Tree
{
    //------ FIELDS ------
    private readonly System.Collections.Generic.Dictionary<TreeItem, TemplateObjectType> _treeItemTemplateObjectMap =
        new();

    private TreeItem _rootTreeItem;
    private TemplateRoot _rootTemplate;

    //------ EVENTS ------
    [Signal] public delegate void DraggedItemEventHandler();
    
    public void BuildPreviewTree(TemplateData templateData, 
        System.Collections.Generic.Dictionary<string, string> filledVarNameMap)
    {
        Clear();
        _rootTemplate = templateData.Root;
        var rootItem = CreateItem();
        templateData.Root.ConfigureItem(this, rootItem, filledVarNameMap);

        PopulateTreeItems(templateData.Root.Content, rootItem, filledVarNameMap);
    }

    /// <summary>
    /// Builds an editable tree from a TemplateRoot (used by CreateTemplateWindow)
    /// </summary>
    public TreeItem BuildEditableTree(TemplateRoot rootTemplate)
    {
        Clear();
        _rootTemplate = rootTemplate;
        
        _rootTreeItem = CreateItem();
        rootTemplate.ConfigureItem(this, _rootTreeItem, []);
        _treeItemTemplateObjectMap[_rootTreeItem] = rootTemplate;
        PopulateTreeItems(rootTemplate.Content, _rootTreeItem, [], _treeItemTemplateObjectMap);
        
        return _rootTreeItem;
    }

    /// <summary>
    /// Populates tree items recursively from template objects
    /// </summary>
    private void PopulateTreeItems(Array<TemplateObjectType> templateObjects, TreeItem parentItem, 
        System.Collections.Generic.Dictionary<string, string> nameVarMap, 
        System.Collections.Generic.Dictionary<TreeItem, TemplateObjectType> itemMap = null)
    {
        foreach (var templObj in templateObjects)
        {
            var childItem = CreateItem(parentItem);
            templObj.ConfigureItem(this, childItem, nameVarMap);
            
            if (itemMap != null)
                itemMap[childItem] = templObj;

            if (templObj is TemplateDirectory templDir)
                PopulateTreeItems(templDir.Content, childItem, nameVarMap, itemMap);
        }
    }
    
    // ------ API METHODS ------
    public TemplateObjectType GetTemplateObject(TreeItem item) 
        => _treeItemTemplateObjectMap.GetValueOrDefault(item);
    
    public bool TryAddTemplateObject(TreeItem item, TemplateObjectType obj) 
        => _treeItemTemplateObjectMap.TryAdd(item, obj);

    public bool RemoveTemplateObject(TreeItem item) => _treeItemTemplateObjectMap.Remove(item);

    public TreeItem GetRootItem() => _rootTreeItem;
    public TemplateRoot GetRootTemplate() => _rootTemplate;
    
    // ------ DRAGGING ------
    private Control CreateDragPreview(TreeItem item)
    {
        var icon = new TextureRect
        {
            Texture = item.GetIcon(0),
            Modulate = item.GetIconModulate(0),
            CustomMinimumSize = new Vector2(16, 16),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };

        var label = new Label
        {
            Text = item.GetText(0),
            MouseFilter = MouseFilterEnum.Ignore
        };

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(icon);
        row.AddChild(label);

        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.16f, 0.17f, 0.20f, 0.92f),
            BorderColor = new Color(1f, 1f, 1f, 0.15f)
        };
        style.SetCornerRadiusAll(6);
        style.SetBorderWidthAll(1);
        style.ContentMarginLeft = 8;
        style.ContentMarginRight = 10;
        style.ContentMarginTop = 4;
        style.ContentMarginBottom = 4;

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", style);
        panel.AddChild(row);

        // Godot pins the preview's top-left to the cursor.
        // Wrapping it lets us offset it so the cursor doesn't cover it.
        var root = new Control { MouseFilter = MouseFilterEnum.Ignore };
        root.AddChild(panel);
        panel.Position = new Vector2(12, 12);

        GD.Print("Drag preview created");
        return root;
    }
    
    public override Variant _GetDragData(Vector2 atPosition)
    {
        TreeItem item = GetItemAtPosition(atPosition);
        if (item is null)
            return default;

        if (GetTemplateObject(item) is null or TemplateRoot)
            return default;
        
        SetDragPreview(CreateDragPreview(item));
        return item;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        var draggedItem = data.As<TreeItem>();
        if (draggedItem is null)
            return false;

        var ontoItem = GetItemAtPosition(atPosition);
        if (ontoItem is null)
            return false;
        
        var draggedTemplObj = GetTemplateObject(draggedItem);
        var ontoTemplObj = GetTemplateObject(ontoItem);
        
        // Cannot drag root item
        if (draggedTemplObj is TemplateRoot)
            return false;
        
        // Cannot be dropped into its own child directory
        if (draggedTemplObj is TemplateDirectory draggedDir && draggedDir.ContainsChild(ontoTemplObj))
            return false;
        
        // Cannot be dropped into parent directory of ontoTemplObj if doesnt support
        if (ontoTemplObj is not TemplateDirectory && 
            GetTemplateObject(ontoItem.GetParent()) is TemplateDirectory ontoParentDir &&
            !ontoParentDir.CanContain(draggedTemplObj))
            return false;
        
        // Cannot be dropped onto itself or onto directory which doesnt support the draggedTemplObj
        return draggedItem != ontoItem && 
               (ontoTemplObj is TemplateDirectory dir && dir.CanContain(draggedTemplObj) ||
                ontoTemplObj is not null);
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        var draggedItem = data.As<TreeItem>();
        var ontoItem = GetItemAtPosition(atPosition);
        var draggedTemplObj = GetTemplateObject(draggedItem);
        var ontoTemplObj = GetTemplateObject(ontoItem);
        
        var draggedItemParent = draggedItem.GetParent();
        if (GetTemplateObject(draggedItemParent) is not TemplateDirectory draggedTemplDirParent)
            // Shouldn't happen but in Production Safety
            return;
        
        // Remove dragged item its current templDir
        draggedTemplDirParent.RemoveChild(draggedTemplObj);
        
        // If is Directory onto then move inside
        if (ontoTemplObj is TemplateDirectory ontoTemplDir)
        {
            draggedItemParent.RemoveChild(draggedItem);
            ontoItem.AddChild(draggedItem);
            ontoTemplDir.AddChild(draggedTemplObj);
        }
        // Else move above unit (move onto parent to add as last item
        else if (GetTemplateObject(ontoItem.GetParent()) is TemplateDirectory ontoParentDir)
        {
            draggedItem.MoveBefore(ontoItem);
            ontoParentDir.AddChild(draggedTemplObj);
        }
        
        EmitSignal(SignalName.DraggedItem);
    }
}