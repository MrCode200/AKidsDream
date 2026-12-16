using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

// TODO: support inherited Nodes 
// TODO: -> support already created scenes to clone / inherit from
[Tool]
[GlobalClass]
public partial class TemplateScene : TemplateObjectType
{
    public override string ActionName { get; } = "Add Scene";
    public override string FileExtension { get; } = ".tscn";
    
    [Export] public Script NodeScript { get; set; }
    [Export] public string NodeClassName { get; set; }

    public override string Configure(Action onComplete = null)
    {
        EditorInterface.Singleton.PopupCreateDialog(
            Callable.From<string>(chosen => OnNodeChosen(chosen, onComplete)),
            "Node", "", "Select Node");
        
        return null;
    }

    private void OnNodeChosen(string path, Action onComplete)
    {
        if (string.IsNullOrEmpty(path))
            return;
        
        if (ClassDB.CanInstantiate(path))
        {
            NodeClassName = path;
            NodeScript = null;
            Name = path;
            
            onComplete?.Invoke();
            return;
        }
        
        Script script;
        if (path.EndsWith(".cs"))
            script = ResourceLoader.Load<CSharpScript>(path);
        else if (path.EndsWith(".gd"))
            script = ResourceLoader.Load<GDScript>(path);
        else
        {
            GD.PushError($"Unsupported script type: {path}");
            return;
        }

        if (script == null)
        {
            GD.PushError($"Failed to load script at: {path}");
            return;
        }

        NodeScript = script;
        NodeClassName = null;
        Name = Path.GetFileNameWithoutExtension(path);
        onComplete?.Invoke();
    }
    
    public override void ConfigureItem(Tree tree, TreeItem item, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);
        
        if (NodeClassName != null)
        {
            var icon = GetNodeIcon(NodeClassName);
            item.SetIcon(0, icon ?? ItemIcon);
        }
        else if (NodeScript != null)
        {
            var icon = GetNodeIcon(NodeScript.GetPath(), new Vector2I(16, 16));
            item.SetIcon(0, icon ?? ItemIcon);
        }
        
        item.SetText(0, interpolatedName + FileExtension);
    }
    
    private Texture2D GetNodeIcon(string nodePath, Vector2I? size = null)
    {
        foreach (var info in ProjectSettings.GetGlobalClassList())
        {
            if ((string)info["path"] != nodePath)
                continue;

            string iconPath = (string)info["icon"];
            if (string.IsNullOrEmpty(iconPath))
                continue;
            
            if (size.HasValue)
                return LoadScaledIcon(iconPath, size.Value);
            
            return ResourceLoader.Load<Texture2D>(iconPath);
        }
        
        Texture2D baseIcon = 
            EditorInterface.Singleton.GetEditorTheme().GetIcon(nodePath, "EditorIcons");
        return baseIcon;
    }
    
    private Texture2D LoadScaledIcon(string path, Vector2I target)
    {
        var tex = ResourceLoader.Load<Texture2D>(path);
        if (tex == null)
            return null;

        if (tex.GetWidth() == target.X && tex.GetHeight() == target.Y)
            return tex;

        Image img = tex.GetImage();
        if (img == null)
            return tex;

        img.Resize(target.X, target.Y);
        return ImageTexture.CreateFromImage(img);
    }
    
    public override void CreateFile(string parentDirPath, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);

        Node newNode;
        
        // If custom scripted node
        if (NodeScript is not null)
        {
            newNode = NodeScript switch
            {
                CSharpScript cs => (Node)cs.New(),
                GDScript gd => (Node)gd.New(),
                _ => null
            };
        }
        // Else if inbuilt node
        else if (NodeClassName is not null)
        {
            newNode = (Node)ClassDB.Instantiate(NodeClassName);
        }
        else // Report Missing Configuration
        {
            GD.PrintErr("NodeScript and NodeClassName are both null.");
            return;
        }

        if (newNode == null)
        {
            GD.PushError("Failed to create Node Object from script.");
            return;
        }

        var packedScene = new PackedScene();
        var packErr = packedScene.Pack(newNode);
        if (packErr != Error.Ok)
        {
            GD.PushError($"Failed to pack Node Object into PackedScene. Error: {packErr}");
            return;
        }

        var filePath = parentDirPath + "/" + interpolatedName + FileExtension;
        var saveErr = ResourceSaver.Save(packedScene, filePath);
        
        if (saveErr != Error.Ok)
            GD.PushError($"Failed to create scene at: {filePath}. Error: {saveErr}");
    }
}