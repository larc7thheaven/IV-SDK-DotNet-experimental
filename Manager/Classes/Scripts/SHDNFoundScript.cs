using System;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;

using IVSDKDotNet;
using IVSDKDotNet.Native;

using Manager.Managers;
using Manager.ScriptHookDotNet;

namespace Manager.Classes.Scripts
{
    /// <summary>
    /// A ScriptHookDotNet script (<see cref="GTA.Script"/>). Runs on its own <see cref="ScriptThread"/>, which constructs it once in-game;
    /// the script's constructor then hands the instance back through <see cref="LateInitialize"/>.
    /// </summary>
    public class SHDNFoundScript : FoundScript
    {

        #region Constructor
        public SHDNFoundScript(ScriptFileInfo fileInfo, Assembly assembly, Type entryPoint) : base(fileInfo, assembly, entryPoint)
        {
        }
        #endregion

        public override ScriptType ScriptType => ScriptType.ScriptHookDotNet;

        private GTA.Script TheScript => GetScriptAs<GTA.Script>();

        protected override Guid GetScriptID()
        {
            return TheScript.GUID;
        }

        /// <summary>Called by the wrapper from the <see cref="GTA.Script"/> constructor with the new instance.</summary>
        public void LateInitialize(GTA.Script script)
        {
            theScriptObject = script;
            CollectPublicFields();
        }

        #region Raisers
        public override void DeliverInputEvent(Action raise) => QueueOnThreadDispatcher(raise);

        public override void RaiseTick()
        {
            if (Natives.IS_PAUSE_MENU_ACTIVE())
                return;

            TickThread();
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        public override void RaiseThreadedTick()
        {
            if (!IsReady())
                return;

            GTA.Script script = TheScript;

            SHDNManager.SetCurrentScript(GTA.ScriptEvent.Tick, script);

            try
            {
                script.DoTick();
            }
            catch (ThreadAbortException)
            {
                // The script was aborted while it waited: not a fault of the script. Continues to the end of the thread.
            }
            catch (Exception ex)
            {
                Host.HandleScriptFault(this, "Tick", ex, false);
            }
            finally
            {
                SHDNManager.SetCurrentScript(GTA.ScriptEvent.Tick, null);
            }
        }
        public override void RaiseOnConsoleCommand(string command, string[] args)
        {
            if (IsReady())
                TheScript.ConsoleCommandReceived(command, args);
        }

        protected override void OnKeyDown(object sender, KeyEventArgs e)
        {
            GTA.Script script = TheScript;

            script.DoKeyDown(new GTA.KeyEventArgs(e.KeyData));
            script.ProcessBoundKeys(e.KeyData);
        }
        protected override void OnKeyUp(object sender, KeyEventArgs e)
        {
            TheScript.DoKeyUp(new GTA.KeyEventArgs(e.KeyData));
        }
        protected override object OnScriptCommandReceived(FoundScript sender, string command, object[] args)
        {
            GTA.Script senderScript = sender?.GetTheScriptObject() as GTA.Script;
            TheScript.ScriptCommandReceived(new GTA.ScriptCommandEventArgs(senderScript, command, args));

            // ScriptHookDotNet script commands have no return value
            return null;
        }
        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        protected override void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx)
        {
            if (Natives.IS_PAUSE_MENU_ACTIVE() || Natives.IS_SCREEN_FADING_OUT() || Natives.IS_SCREEN_FADED_OUT())
                return;

            GTA.Script script = TheScript;

            SHDNManager.SetCurrentScript(GTA.ScriptEvent.PerFrameDrawing, script);

            try
            {
                script.DoPerFrameDrawing(ctx);
                script.DoPerFrameScriptDrawing();
            }
            catch (Exception ex)
            {
                Host.HandleScriptFault(this, "PerFrameDrawing", ex, false);
            }
            finally
            {
                SHDNManager.SetCurrentScript(GTA.ScriptEvent.PerFrameDrawing, null);
            }
        }
        #endregion

        #region Lifecycle
        public override void CreateAndLaunchThread()
        {
            if (ThreadID != -1)
                return;

            ScriptThread thread = new ScriptThread(this);

            if (!ThreadManager.TryRegisterThread(thread, TheFileInfo.FileName))
                return;

            // Before the launch: the thread constructs the script, which can already wait in its constructor
            ThreadID = thread.ThreadId;
            thread.Launch();
        }

        public override bool CanScriptConstructInstantly()
        {
            return false;
        }

        [HandleProcessCorruptedStateExceptions, SecurityCritical] // catches AccessViolationException too: see ScriptManager.RaiseOn
        protected override bool Construct()
        {
            Logger.LogEx("Constructing ScriptHookDotNet script: {0} ({1})...", EntryPoint.FullName, TheFileInfo.FileName);

            try
            {
                // The GTA.Script constructor calls back into LateInitialize with the instance
                theAssembly.CreateInstance(EntryPoint.FullName);

                // Without the instance every event, the ID and the abort would fail later on; report it like a failed constructor
                // (which also removes the script, so the loading screen does not wait for it)
                if (theScriptObject == null)
                    throw new InvalidOperationException(string.Format("Creating {0} did not hand the script instance to the manager (LateInitialize was not called).", EntryPoint.FullName));
            }
            catch (ThreadAbortException)
            {
                // The script was aborted while its constructor waited: not a fault of the script. Continues to the end of the thread.
                return false;
            }
            catch (Exception ex)
            {
                HandleConstructionException("ScriptHookDotNet", ex);
                return false;
            }
            finally
            {
                // Reset current constructing shdn script
                SHDNManager.SetCurrentScript(GTA.ScriptEvent.ctor, null);
            }

            return true;
        }

        protected override void SaveSettingsFile()
        {
            TheScript.pSettings?.Save();
        }
        protected override void DisposeScript()
        {
            TheScript.Dispose();
        }
        #endregion

    }
}
