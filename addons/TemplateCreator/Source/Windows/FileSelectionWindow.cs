using System;
using System.IO;
using Godot;

namespace Addons.TemplateCreator.Source;

[Tool]
public partial class FileSelectionWindow : Window
{
    [ExportGroup("File Selection")] 
    [Export] public LineEdit FilePathEdit;
    [Export] public Button BrowseFileButton;
    [Export] public EditorFileDialog FileDialog;
    
    [ExportGroup("File Details")] 
    [Export] public LineEdit FileNameEdit;
    [Export] public LineEdit ExtensionEdit;
    
    [ExportGroup("Actions")] 
    [Export] public Button ConfirmButton;
    [Export] public Button CancelButton;
    
    private Action<string, string, string> _onConfirm;
    private string _selectedSourcePath;
    
    public override void _Ready()
    {
        CancelButton.Pressed += QueueFree;
        ConfirmButton.Pressed += OnConfirmPressed;
        BrowseFileButton.Pressed += OnBrowseFileButtonPressed;
        FileDialog.FileSelected += OnFileSelected;
        
        CloseRequested += QueueFree;
    }
    
    public void ShowDialog(Action<string, string, string> onConfirm)
    {
        _onConfirm = onConfirm;
        _selectedSourcePath = null;
        PopupCentered();
        FileNameEdit.GrabFocus();
    }
    
    private void OnBrowseFileButtonPressed()
    {
        FileDialog.PopupCentered();
    }
    
    private void OnFileSelected(string path)
    {
        var globalPath = ProjectSettings.GlobalizePath(path);
        _selectedSourcePath = globalPath;
        FilePathEdit.Text = globalPath;
        
        var fileName = Path.GetFileNameWithoutExtension(globalPath);
        var extension = Path.GetExtension(globalPath);
        
        FileNameEdit.Text = fileName;
        ExtensionEdit.Text = extension.StartsWith(".") ? extension : "." + extension;
    }
    
    private void OnConfirmPressed()
    {
        var fileName = FileNameEdit.Text.Trim();
        var extension = ExtensionEdit.Text.Trim();
        
        if (string.IsNullOrEmpty(fileName))
        {
            GD.PushError("File name cannot be empty");
            return;
        }
        
        if (string.IsNullOrEmpty(extension))
        {
            extension = ".txt";
        }
        else if (!extension.StartsWith("."))
        {
            extension = "." + extension;
        }
        
        if (fileName.ContainsAny(Path.GetInvalidFileNameChars()))
        {
            GD.PushError("File name contains invalid characters: " +
                         string.Join(", ", Path.GetInvalidFileNameChars()));
            return;
        }
        
        _onConfirm?.Invoke(fileName, extension, _selectedSourcePath ?? "");
        QueueFree();
    }
}
