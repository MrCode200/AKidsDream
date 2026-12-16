#if TOOLS
using System.IO;
using Addons.TemplateCreator.Source;
using Godot;

namespace Addons.TemplateCreator;

[Tool]
public partial class TemplateCreatorPlugin : EditorPlugin
{
    private CreateTemplateContextMenu _menu;
    
    public override void _EnterTree()
    {
        if (!Directory.Exists(Constants.TemplateSavePathGlobal))
        {
            Directory.CreateDirectory(Constants.TemplateSavePathGlobal);
            return;
        }
        
        _menu = new CreateTemplateContextMenu();
        AddContextMenuPlugin(EditorContextMenuPlugin.ContextMenuSlot.Filesystem, _menu);
    }

    public override void _Ready()
    {
        TemplatesManager.ValidateTemplates();
    }

    public override void _ExitTree()
    {
        if (_menu is null)
            return;
        
        RemoveContextMenuPlugin(_menu);
        _menu = null;
    }
}
#endif