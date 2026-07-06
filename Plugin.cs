using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using BepInEx.Unity.Mono;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using System;

namespace ContentWarningPhotonRedirect;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;

    public static ConfigEntry<string> ConfigRealtimeAppId;
    public static ConfigEntry<string> ConfigVoiceAppId;
    public static ConfigEntry<bool> ConfigDisableAuth;
    public static ConfigEntry<bool> ConfigRemovePlugins;

    private void Awake()
    {
        Logger = base.Logger;
        
        Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

        new Harmony(MyPluginInfo.PLUGIN_GUID).PatchAll();

        ConfigRealtimeAppId = Config.Bind(
            "Photon Settings",
            "RealtimeAppId",
            (string)null,
            "Your custom Photon PUN2 Realtime App ID."
        );

        ConfigVoiceAppId = Config.Bind(
            "Photon Settings",
            "VoiceAppId",
            (string)null,
            "Your custom Photon Voice App ID."
        );

        ConfigDisableAuth = Config.Bind(
            "Photon Settings",
            "DisableAuth",
            true,
            "Disables Authentication for Photon servers."
        );

        ConfigRemovePlugins = Config.Bind(
            "Room Settings",
            "RemoveServerPlugins",
            false,
            "Removes custom server plugins from rooms to allow joining public cloud servers."
        );
    }
}

[HarmonyPatch]
internal static class ContentWarningNetworkPatch
{
    [HarmonyPatch(typeof(PhotonNetwork), nameof(PhotonNetwork.ConnectUsingSettings), new Type[] { })]
    [HarmonyPrefix]
    public static void ModifyPhotonSettings()
    {
        if (PhotonNetwork.PhotonServerSettings != null && PhotonNetwork.PhotonServerSettings.AppSettings != null)
        {
            AppSettings settings = PhotonNetwork.PhotonServerSettings.AppSettings;
            if (!string.IsNullOrEmpty(Plugin.ConfigRealtimeAppId.Value))
            {
                settings.AppIdRealtime = Plugin.ConfigRealtimeAppId.Value;
            }
            if (!string.IsNullOrEmpty(Plugin.ConfigVoiceAppId.Value))
            {
                settings.AppIdVoice = Plugin.ConfigVoiceAppId.Value;
            }
        }

        if (PhotonNetwork.AuthValues != null && Plugin.ConfigDisableAuth.Value)
        {
            PhotonNetwork.AuthValues.AuthType = CustomAuthenticationType.None;
        }
    }

    [HarmonyPatch(typeof(PhotonNetwork), nameof(PhotonNetwork.JoinOrCreateRoom), new Type[] { typeof(string), typeof(RoomOptions), typeof(TypedLobby), typeof(string[]) })]
    [HarmonyPrefix]
    public static void RemoveRoomPluginsJoinOrCreate(RoomOptions roomOptions)
    {
        RemovePlugins(roomOptions);
    }

    [HarmonyPatch(typeof(PhotonNetwork), nameof(PhotonNetwork.CreateRoom), new Type[] { typeof(string), typeof(RoomOptions), typeof(TypedLobby), typeof(string[]) })]
    [HarmonyPrefix]
    public static void RemoveRoomPluginsCreate(RoomOptions roomOptions)
    {
        RemovePlugins(roomOptions);
    }

    private static void RemovePlugins(RoomOptions roomOptions)
    {
        if (roomOptions != null && Plugin.ConfigRemovePlugins.Value)
        {
            roomOptions.Plugins = null;
            Plugin.Logger.LogInfo("Removed room plugins.");
        }
    }
}