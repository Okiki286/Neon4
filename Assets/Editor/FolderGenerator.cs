using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to automatically generate Neon Core Defense folder structure
/// Place this script in Assets/Editor/ folder and use Tools > Setup Project Folders
/// </summary>
public class FolderGenerator : MonoBehaviour
{
    [MenuItem("Tools/Setup Project Folders")]
    public static void CreateProjectFolders()
    {
        string[] folders = new string[]
        {
            "Assets/_Project",
            "Assets/_Project/Art",
            "Assets/_Project/Art/Materials",
            "Assets/_Project/Art/Models",
            "Assets/_Project/Art/Textures",
            "Assets/_Project/Art/UI",
            "Assets/_Project/Prefabs",
            "Assets/_Project/Prefabs/Player",
            "Assets/_Project/Prefabs/Enemies",
            "Assets/_Project/Prefabs/Obstacles",
            "Assets/_Project/Prefabs/PowerUps",
            "Assets/_Project/Prefabs/VFX",
            "Assets/_Project/Scenes",
            "Assets/_Project/Scripts",
            "Assets/_Project/Scripts/Core",
            "Assets/_Project/Scripts/Player",
            "Assets/_Project/Scripts/Enemies",
            "Assets/_Project/Scripts/Obstacles",
            "Assets/_Project/Scripts/PowerUps",
            "Assets/_Project/Scripts/UI",
            "Assets/_Project/Scripts/Audio",
            "Assets/_Project/Scripts/Data",
            "Assets/_Project/Scripts/Utilities",
            "Assets/_Project/ScriptableObjects",
            "Assets/_Project/ScriptableObjects/Data",
            "Assets/_Project/Audio",
            "Assets/_Project/Audio/Music",
            "Assets/_Project/Audio/SFX",
            "Assets/_Project/Resources",
            "Assets/Plugins",
            "Assets/Editor"
        };

        int created = 0;
        int skipped = 0;

        foreach (string folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
                created++;
            }
            else
            {
                skipped++;
            }
        }

        AssetDatabase.Refresh();
        
        Debug.Log($"<color=green>[Folder Generator] Complete!</color>\n" +
                  $"✓ Created: {created} folders\n" +
                  $"• Skipped: {skipped} (already exist)\n" +
                  $"<color=cyan>Project structure ready! 🚀</color>");
    }
}
