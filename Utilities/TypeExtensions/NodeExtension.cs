using Godot;

namespace AKidsDream.Utilities.TypeExtensions;

public static class NodeExtension
{
    // TODO: enable caching?
    public static T GetNodeByType<T>(this Node node, bool recursive = false) where T : Node
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is T childOfType)
                return childOfType;

            if (recursive)
            {
                var subchildOfType = child.GetNodeByType<T>(true);
                if (subchildOfType != null)
                    return subchildOfType;
            }
        }

        return null;
    }
    
    public static bool TryGetNodeByType<T>(this Node node, out T nodeOfType, bool recursive = false) where T : Node
    {
        nodeOfType = node.GetNodeByType<T>(recursive);
        return nodeOfType != null;
    }
}