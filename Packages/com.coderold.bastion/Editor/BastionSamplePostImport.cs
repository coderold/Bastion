using UnityEditor;
using UnityEngine;

namespace Bastion.Editor
{
    /// <summary>
    /// After the Quick Start Demo sample is imported, automatically fills the
    /// copied BastionConfig.asset with the credentials saved by the setup wizard,
    /// so the demo scene works immediately without any manual wiring.
    /// </summary>
    internal class BastionSamplePostImport : AssetPostprocessor
    {
        private const string PrefUrl    = "Bastion.Setup.Url";
        private const string WizardAsset = "Assets/BastionConfig.asset";

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            foreach (var path in importedAssets)
            {
                // Only act on a BastionConfig that landed inside a Samples folder.
                if (!path.Contains("Samples") || !path.EndsWith("BastionConfig.asset"))
                    continue;

                var sampleConfig = AssetDatabase.LoadAssetAtPath<BastionConfig>(path);
                if (sampleConfig == null)
                    continue;

                // Already has credentials — nothing to do.
                if (!string.IsNullOrEmpty(sampleConfig.ApiKey))
                    continue;

                // Try the wizard's saved asset first, then fall back to EditorPrefs URL.
                var wizardConfig = AssetDatabase.LoadAssetAtPath<BastionConfig>(WizardAsset);
                if (wizardConfig != null && !string.IsNullOrEmpty(wizardConfig.ApiKey))
                {
                    sampleConfig.ServerUrl = wizardConfig.ServerUrl;
                    sampleConfig.ApiKey    = wizardConfig.ApiKey;
                    EditorUtility.SetDirty(sampleConfig);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Bastion] Sample config at '{path}' filled from setup wizard credentials.");
                }
                else
                {
                    // Wizard config not found or incomplete — warn the dev.
                    Debug.LogWarning(
                        $"[Bastion] Sample config imported at '{path}' but no wizard credentials found. " +
                        "Run Window > Bastion > Setup first, then re-import the sample.");
                }
            }
        }
    }
}
