using DarkKnightsInvasion.Settings;
using TaleWorlds.Library;

namespace DarkKnightsInvasion
{
    internal static class DarkKnightsLog
    {
        public static void Info(string message, bool force = false)
        {
            Debug.Print("[DarkKnightsInvasion] " + message);
            if (force || DarkKnightsSettings.Current.DebugMessages)
            {
                InformationManager.DisplayMessage(new InformationMessage("Dark Knights: " + message, Colors.Red));
            }
        }
    }
}
