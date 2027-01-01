namespace Manager.Scripts
{
    public enum LoadScriptResult
    {
        Loaded,
        AlreadyLoaded,
        NotFound,
        /// <summary>A setting, or the user, decides that this script is not loaded (now). The log tells why.</summary>
        Skipped,
        Failed
    }
}
