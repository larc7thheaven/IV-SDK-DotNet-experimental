using Manager.Classes.Threading;

namespace Manager.Classes.Scripts
{
    /// <summary>The own thread of a script: constructs it and then raises its tick each time the main thread allows one.</summary>
    public class ScriptThread : NetThread
    {
        public readonly SHDNFoundScript OwnerScript;

        public ScriptThread(SHDNFoundScript owner)
        {
            OwnerScript = owner;
        }

        public override void OnStartup()
        {
            OwnerScript.ConstructScript();
        }

        public override void OnTick()
        {
            OwnerScript.RaiseThreadedTick();
        }
    }
}
