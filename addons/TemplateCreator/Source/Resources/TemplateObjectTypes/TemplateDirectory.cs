using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

[Tool]
[GlobalClass]
public partial class TemplateDirectory : TemplateObjectType
{
    public override string ActionName => "Add Folder";
    public override string FileExtension => "";

    [Export]
    public Array<TemplateObjectType> Content = [];

    public virtual bool CanContain(TemplateObjectType child)
    {
        return true;
    }
    
    public override string? Configure(Action onComplete = null)
    {
        Name = "New Folder";
        onComplete?.Invoke();
        return null;
    }
    
    public override void ConfigureItem(Tree tree, TreeItem item, System.Collections.Generic.Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);
        item.SetText(0, interpolatedName);
        item.SetIcon(0, ItemIcon);
    }

    public override void CreateFile(string parentDirPath, System.Collections.Generic.Dictionary<string, string> nameVarMap)
    {
        var directoryName = InterpolateVarNames(Name, nameVarMap);
        
        var newDirPath = parentDirPath + "/" + directoryName;
        Directory.CreateDirectory(newDirPath);
        
        foreach (var templObj in Content)
        {
            templObj.CreateFile(newDirPath, nameVarMap);
        }
    }

    public void AddChild(TemplateObjectType child)
    {
        Content.Add(child);
    }

    public bool ContainsChild(TemplateObjectType child, bool deepCheck = false)
    {
        if (Content.Contains(child))
            return true;
        
        if (deepCheck)
            return Content
                .OfType<TemplateDirectory>()
                .Any(dir => dir.ContainsChild(child, true));
        
        return false;
    }
    
    public void RemoveChild(TemplateObjectType child)
    {
        Content.Remove(child);
    }
}