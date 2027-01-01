namespace Manager.Classes.Remote
{
    public enum RemoteMessageID : ushort
    {
        // Manager
        Manager_ReloadScriptsRequest = 1,
        Manager_ReloadScriptsResponse,

        Manager_LoadScriptRequest,
        Manager_LoadScriptResponse,

        Manager_AbortScriptRequest,
        Manager_AbortScriptResponse,

        Manager_GetActiveScriptsInfoRequest,
        Manager_GetActiveScriptsInfoResponse,

        Manager_GetActiveScriptsCountRequest,
        Manager_GetActiveScriptsCountResponse,

        Manager_IsScriptRunningRequest,
        Manager_IsScriptRunningResponse,

        Manager_SendScriptCommandRequest,
        Manager_SendScriptCommandResponse,

        Manager_GetPreferencesRequest,
        Manager_GetPreferencesResponse,

        // Game
        Game_GetSessionInfoRequest,
        Game_GetSessionInfoResponse,

        Game_CallNativeRequest,
        Game_CallNativeResponse,
    }
}
