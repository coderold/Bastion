using UnityEditor;

namespace Bastion.Editor
{
    /// <summary>
    /// Opens the Bastion setup wizard automatically when the package is first
    /// installed, and again whenever the package is updated to a new version.
    ///
    /// Uses InitializeOnLoad so Unity calls the static constructor after every
    /// domain reload (script compilation, play-mode transitions). The EditorPrefs
    /// guard ensures the wizard only opens once per install/upgrade, not on
    /// every reload.
    /// </summary>
    [InitializeOnLoad]
    internal static class BastionAutoOpen
    {
        private const string PrefShownVersion = "Bastion.WizardShownVersion";
        private const string CurrentVersion   = "0.1.0"; // keep in sync with package.json

        static BastionAutoOpen()
        {
            // EditorApplication.delayCall defers the open until the Editor is
            // fully initialised (avoids layout warnings during domain reload).
            EditorApplication.delayCall += TryOpenWizard;
        }

        private static void TryOpenWizard()
        {
            var shownVersion = EditorPrefs.GetString(PrefShownVersion, "");

            if (shownVersion == CurrentVersion)
                return;

            // New install or upgrade — record the version and open the wizard.
            EditorPrefs.SetString(PrefShownVersion, CurrentVersion);

            // Reset wizard to step 1 on upgrade so the developer sees the
            // updated deploy options rather than landing mid-flow.
            EditorPrefs.SetInt("Bastion.Setup.Step", 0);

            BastionSetupWindow.Open();
        }
    }
}
