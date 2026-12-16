using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

[GlobalClass]
[Tool]
public partial class TemplateResource : TemplateObjectType
{
    [Export] public Script ResourceScript;

    public override string ActionName { get; } = "Add Resource";
    public override string FileExtension { get; } = ".tres";

    public override string Configure(Action onComplete = null)
    {
        EditorInterface.Singleton.PopupCreateDialog(
            Callable.From<string>(chosen => OnResourceTypeChosen(chosen, onComplete)),
            "Resource", "", "Select Resource");
        
        return null;
    }

    private void OnResourceTypeChosen(string path, Action onComplete)
    {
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

        ResourceScript = script;
        Name = Path.GetFileNameWithoutExtension(path);
        onComplete?.Invoke();
    }

    public override void ConfigureItem(Tree tree, TreeItem item, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);
        item.SetText(0, interpolatedName + FileExtension);
        item.SetIcon(0, ItemIcon);
    }

    public override void CreateFile(string parentDirPath, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);

        Resource newResource = ResourceScript switch
        {
            CSharpScript cs => (Resource)cs.New(),
            GDScript gd => (Resource)gd.New(),
            _ => null
        };

        if (newResource == null)
        {
            GD.PushError("Failed to create instance from script.");
            return;
        }

        var filePath = parentDirPath + "/" + interpolatedName + FileExtension;
        var error = ResourceSaver.Save(newResource, filePath);
        if (error != Error.Ok)
            GD.PushError($"Failed to create resource at: {filePath}. Error: {error}");
    }
}   