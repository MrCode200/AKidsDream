using Addons.TemplateCreator.Resources.TemplateObjectType;
using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Resources;

[Tool]
[GlobalClass]
public partial class TemplateData : Resource
{
    [Export] public string Name { get; set; }
    [Export] public string Description { get; set; }
    [Export] public string[] Vars { get; set; }
    
    [Export] public TemplateRoot Root { get; set; }
}