using System.Collections.Generic;
using Godot;

namespace Addons.TemplateCreator.Resources.TemplateObjectType;

[GlobalClass]
[Tool]
public partial class TemplateRoot : TemplateDirectory
{
    public override string ActionName => "Root:This Option shouldn't Appear";
    public override string FileExtension => "";

    public override void ConfigureItem(Tree tree, TreeItem item, Dictionary<string, string> nameVarMap)
    {
        item.SetText(0, "root");
        item.SetEditable(0, false);
        item.SetIcon(0, ItemIcon);
    }

    public override void CreateFile(string parentDirPath, Dictionary<string, string> nameVarMap)
    {
        foreach (var templObj in Content)
        {
            templObj.CreateFile(parentDirPath, nameVarMap);
        }
    }
}
