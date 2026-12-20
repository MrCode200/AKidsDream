using System;
using System.Collections.Generic;
using System.IO;
using Addons.TemplateCreator.Source;
using Godot;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

[Tool]
[GlobalClass]
public partial class TemplateTextFile : TemplateObjectType
{
    [Export] public string SourceFilePath;
    
    public override string ActionName { get; } = "Add File";
    
    [Export] public string SelectedFileExtension = "";
    public override string FileExtension 
        => string.IsNullOrEmpty(SelectedFileExtension) ? ".(any)" : SelectedFileExtension;
    
    public override string Configure(Action onComplete = null)
    {
        var window = Utils.Utils.LoadWindow<FileSelectionWindow>(Constants.FileSelectionScenePath);
        window.ShowDialog((fileName, extension, sourcePath) =>
        {
            Name = fileName;
            SelectedFileExtension = extension;
            SourceFilePath = sourcePath;
            onComplete?.Invoke();
        });
        
        return null;
    }
    
    public override string GetFileNameWithExtension(Dictionary<string, string> nameVarMap = null) 
        => nameVarMap is not null 
            ? InterpolateVarNames(Name + FileExtension, nameVarMap) 
            : Name + FileExtension;

    public override string[] GetVarNames()
    {
        return ParseVarNames(Name + FileExtension);
    }

    public override void ConfigureItem(Tree tree, TreeItem item, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);
        var interpolatedExtension = InterpolateVarNames(FileExtension, nameVarMap);
        item.SetText(0, interpolatedName + interpolatedExtension);
        item.SetIcon(0, ItemIcon);
    }

    public override void CreateFile(string parentDirPath, Dictionary<string, string> nameVarMap)
    {
        var interpolatedName = InterpolateVarNames(Name, nameVarMap);
        var interpolatedExtension = InterpolateVarNames(FileExtension, nameVarMap);
        var filePath = Path.Join(parentDirPath, interpolatedName + interpolatedExtension);
        
        if (!string.IsNullOrEmpty(SourceFilePath) && File.Exists(SourceFilePath))
        {
            File.Copy(SourceFilePath, filePath, true);
        }
        else
        {
            File.WriteAllText(filePath, "");
        }
    }
}