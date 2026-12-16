using Godot;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class VariableInput : VBoxContainer
{
    [Export] public Label NameEdit;
    [Export] public Label UsageLabel;
    [Export] public LineEdit ValueEdit;
    [Export] public Label ErrorLabel;
    
    public void Init(string varName)
    {
        NameEdit.Text = varName;
        ValueEdit.Editable = true;
    }
    
    public void SetUsage(string usage)
    {
        UsageLabel.Text = usage;
    }
    
    public void SetError(string error)
    {
        ErrorLabel.Visible = true;
        ErrorLabel.Text = error;
    }

    public void ClearError()
    {
        ErrorLabel.Visible = false;
        ErrorLabel.Text = "";
    }
}