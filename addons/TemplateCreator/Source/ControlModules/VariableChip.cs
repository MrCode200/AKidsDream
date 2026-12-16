using Godot;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class VariableChip : PanelContainer
{ 
    [Export] public Label NameLabel;
    public void Display(string variableName)
    {
        NameLabel.Text = variableName;
        TooltipText = variableName;
    }
}