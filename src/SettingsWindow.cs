using System;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Bootstrap;

namespace Ahav4ik.Spt.QuestCheckmarksRedux
{
    public sealed partial class Plugin
    {
        internal static bool IsRedrawnStyle(string value)
        {
            return value == RedrawnStyle || value == "New checkmarks";
        }

        private void LanguageChanged(object sender, EventArgs args)
        {
            Interlocked.Exchange(ref languagePending, 1);
        }

        private void RefreshSettingsWindow()
        {
            // Rebuild outside OnGUI: changing categories while F12 draws can invalidate its layout.
            PluginInfo manager;
            if (!Chainloader.PluginInfos.TryGetValue("com.bepis.bepinex.configurationmanager", out manager)) return;
            try
            {
                object instance = manager.Instance;
                if (instance == null) return;
                MethodInfo rebuild = instance.GetType().GetMethod("BuildSettingList", Type.EmptyTypes);
                if (rebuild != null) rebuild.Invoke(instance, null);
            }
            catch (Exception error)
            {
                Logger.LogWarning("Could not refresh F12 after changing language. Reopen F12: " + error.Message);
            }
        }
    }
}
