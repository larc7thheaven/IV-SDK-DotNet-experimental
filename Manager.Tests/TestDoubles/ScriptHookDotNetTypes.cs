using System;
using System.Collections.Generic;
using System.Windows.Forms;

// The parts of ScriptHookDotNet the Manager uses
namespace GTA
{
    public enum ScriptEvent
    {
        ctor,
        Tick,
        PerFrameDrawing
    }

    public class KeyEventArgs : EventArgs
    {
        public KeyEventArgs(Keys keyWithModifiers) { }
    }

    public class ScriptCommandEventArgs : EventArgs
    {
        public ScriptCommandEventArgs(Script sender, string command, object[] args) { }
    }

    public class Script : IDisposable
    {
        public Guid GUID { get; } = Guid.NewGuid();
        public IVSDKDotNet.SettingsFile pSettings;

        /// <summary>The names of the raised events.</summary>
        public readonly List<string> Events = new List<string>();
        public Action Ticking;
        public Action Drawing;

        private void Record(string name, Action action = null)
        {
            lock (Events)
                Events.Add(name);

            action?.Invoke();
        }

        public void DoTick() => Record("Tick", Ticking);
        public void DoKeyDown(KeyEventArgs e) => Record("KeyDown");
        public void DoKeyUp(KeyEventArgs e) => Record("KeyUp");
        public void ProcessBoundKeys(Keys keys) => Record("BoundKeys");
        public void DoPerFrameDrawing(IVSDKDotNet.ImGuiIV_DrawingContext ctx) => Record("PerFrameDrawing", Drawing);
        public void DoPerFrameScriptDrawing() => Record("PerFrameScriptDrawing");
        public void ConsoleCommandReceived(string command, string[] args) => Record("ConsoleCommand");
        public void ScriptCommandReceived(ScriptCommandEventArgs e) => Record("ScriptCommand");
        public void Dispose() => Record("Dispose");
    }

    public class Font
    {
        public Action OnReload;
        public void Reload() => OnReload?.Invoke();
    }

    public class Player
    {
        public int ID { get; }
        public bool isLocalPlayer { get; set; }

        public Player(int id) { ID = id; }
        public void EnsurePlayerPedHandleIsUpToDate() { }
    }

    public enum HandleType
    {
        Blip,
        Camera,
        DecisionMaker,
        Group,
        Object,
        Ped,
        Pickup,
        ScriptedFire,
        Vehicle
    }

    public class Blip : @base.Object, @base.iDeletable
    {
        public Blip(int handle) : base(handle, HandleType.Blip) { }
    }
    public class Camera : @base.Object, @base.iDeletable
    {
        public Camera(int handle) : base(handle, HandleType.Camera) { }
    }
    public class DecisionMaker : @base.Object
    {
        public DecisionMaker(int handle) : base(handle, HandleType.DecisionMaker) { }
    }
    public class Group : @base.Object, @base.iDeletable
    {
        public Group(int handle) : base(handle, HandleType.Group) { }
    }
    public class Pickup : @base.Object, @base.iDeletable
    {
        public Pickup(int handle) : base(handle, HandleType.Pickup) { }
    }
    public class ScriptedFire : @base.Object, @base.iDeletable
    {
        public ScriptedFire(int handle) : base(handle, HandleType.ScriptedFire) { }
    }
    public class Object : @base.Object, @base.iRequestable
    {
        public Object(int handle) : base(handle, HandleType.Object) { }
    }
    public class Ped : @base.Object, @base.iRequestable
    {
        public Ped(int handle) : base(handle, HandleType.Ped) { }
    }
    public class Vehicle : @base.Object, @base.iRequestable
    {
        public Vehicle(int handle) : base(handle, HandleType.Vehicle) { }
    }
}

namespace GTA.@base
{
    public interface iRequestable
    {
        void NoLongerNeeded();
    }
    public interface iDeletable
    {
        void Delete();
    }

    public class Object
    {
        public int UID { get; }
        public HandleType Type { get; }
        public bool IsInWorld = true;
        public bool WasGivenBack;
        public bool WasDeleted;

        protected Object(int handle, HandleType type)
        {
            UID = handle;
            Type = type;
        }

        public bool Exists() => IsInWorld;
        public void NoLongerNeeded() => WasGivenBack = true;
        public void Delete() => WasDeleted = true;
    }
}
