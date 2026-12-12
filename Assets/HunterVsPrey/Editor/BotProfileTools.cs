using System.IO;
using UnityEditor;
using UnityEngine;

namespace HunterVsPrey.EditorTools
{
    /// <summary>Menu: Hunter vs Prey → Bot Profiles. Creates the Robot / Human / Easy profile assets and jumps to the active one.</summary>
    public static class BotProfileTools
    {
        const string Folder = "Assets/HunterVsPrey/Resources/BotProfiles";
        static readonly BotProfile.Preset[] Presets = { BotProfile.Preset.Robot, BotProfile.Preset.Human, BotProfile.Preset.Easy };

        static string PathOf(BotProfile.Preset p) => $"{Folder}/{BotProfiles.Prefix}{p}.asset";

        /// <summary>Select the profile the menu picked, so its values show in the Inspector (works during Play).</summary>
        [MenuItem("Hunter vs Prey/Bot Profiles/Select Active Profile", priority = 20)]
        public static void SelectActive()
        {
            BotProfiles.Refresh();
            var p = BotProfiles.Active;
            Selection.activeObject = p;
            EditorGUIUtility.PingObject(p);
        }

        [MenuItem("Hunter vs Prey/Bot Profiles/Create Missing Default Profiles", priority = 21)]
        public static void CreateMissing()
        {
            Directory.CreateDirectory(Folder);
            foreach (var preset in Presets)
            {
                string path = PathOf(preset);
                if (AssetDatabase.LoadAssetAtPath<BotProfile>(path)) continue;
                var asset = ScriptableObject.CreateInstance<BotProfile>();
                asset.Apply(preset);
                AssetDatabase.CreateAsset(asset, path);
            }
            AssetDatabase.SaveAssets();
            BotProfiles.Refresh();
        }

        [MenuItem("Hunter vs Prey/Bot Profiles/Reset Robot, Human and Easy to Defaults", priority = 22)]
        public static void ResetDefaults()
        {
            if (!EditorUtility.DisplayDialog("Reset bot profiles",
                    "Overwrite every value in BotProfile_Robot, _Human and _Easy with the starting values?\n" +
                    "Your own copies (e.g. BotProfile_Human_Sorin) are not touched.", "Reset", "Cancel")) return;
            CreateMissing();
            foreach (var preset in Presets)
            {
                var asset = AssetDatabase.LoadAssetAtPath<BotProfile>(PathOf(preset));
                Undo.RecordObject(asset, "Reset bot profile");
                asset.Apply(preset);
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Shows a MinMax on one line: "Reaction Time   min [0.3]  max [0.5]".</summary>
    [CustomPropertyDrawer(typeof(MinMax))]
    public class MinMaxDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            Rect r = EditorGUI.PrefixLabel(position, label);
            int indent = EditorGUI.indentLevel;
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUI.indentLevel = 0;
            EditorGUIUtility.labelWidth = 28f;
            float half = (r.width - 4f) / 2f;
            EditorGUI.PropertyField(new Rect(r.x, r.y, half, r.height), property.FindPropertyRelative("min"), new GUIContent("min"));
            EditorGUI.PropertyField(new Rect(r.x + half + 4f, r.y, half, r.height), property.FindPropertyRelative("max"), new GUIContent("max"));
            EditorGUIUtility.labelWidth = labelWidth;
            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }
    }
}
