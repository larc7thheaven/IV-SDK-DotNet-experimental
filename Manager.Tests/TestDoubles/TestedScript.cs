using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

using IVSDKDotNet;
using Manager.Classes.Scripts;

namespace Manager.Tests
{
    /// <summary>A script that records what happens to it.</summary>
    internal sealed class TestedScript : FoundScript
    {
        public ScriptType Type = ScriptType.IVSDKDotNet;
        public bool ConstructionWorks = true;
        public bool RefusesAbort;
        public string FailingStep;
        public Action InConstructor;
        public Action AfterConstruction;
        public int KeysReceived;
        public readonly List<string> Steps = new List<string>();

        private readonly Guid id = Guid.NewGuid();

        public TestedScript(string fileName = "Test.ivsdk.dll", Type entryPoint = null)
            : base(new ScriptFileInfo(Path.Combine(Path.GetTempPath(), fileName)) { FileName = fileName }, typeof(TestedScript).Assembly, entryPoint ?? typeof(FoundScriptTests))
        {
        }

        public override ScriptType ScriptType => Type;
        public override bool CanBeAborted(AbortReason reason, bool forceAbort) => forceAbort || !RefusesAbort;
        public override void RaiseTick() => Step("Tick");
        public override void RaiseUninitialize() => Step("Uninitialize");

        protected override Guid GetScriptID() => id;
        protected override bool Construct()
        {
            InConstructor?.Invoke();
            theScriptObject = ConstructionWorks ? new object() : null;
            return ConstructionWorks;
        }
        protected override void OnConstructed() => AfterConstruction?.Invoke();
        protected override void SaveSettingsFile() => Step("Save");
        protected override void DisposeScript() => Step("Dispose");
        protected override void OnKeyDown(object sender, KeyEventArgs e) => KeysReceived++;
        protected override void OnKeyUp(object sender, KeyEventArgs e) => KeysReceived++;
        protected override object OnScriptCommandReceived(FoundScript sender, string command, object[] args) => command;
        protected override void OnImGuiRendering(IntPtr devicePtr, ImGuiIV_DrawingContext ctx) { }

        private void Step(string name)
        {
            lock (Steps)
                Steps.Add(name);

            if (name == FailingStep)
                throw new InvalidOperationException(name + " fails in this test.");
        }
    }
}
