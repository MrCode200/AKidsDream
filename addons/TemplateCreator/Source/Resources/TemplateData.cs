using Godot;
using Godot.Collections;

namespace Addons.TemplateCreator.Resources;

public partial class TemplateData : Resource
{
    [Export] public string Name { get; set; }
    [Export] public string Description { get; set; }
    [Export] public string[] Vars { get; set; }
    
    // Tree consists of Objects (where Object = File) and Dictionaries (where Dictionary = Folder)
    // for Dictionary (key = File Name, value = Object or Dictionary)
    [Export] public Dictionary Tree { get; set; }
}