using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

using IVSDKDotNet.Internal;
using Manager.Managers;
using Xunit;

namespace Manager.Tests
{
    [Collection("Managers")]
    public class MinHookManagerTests : IDisposable
    {
        private readonly Assembly mod = DefineAssembly("SomeMod.ivsdk");

        public MinHookManagerTests()
        {
            MinHookManager.Shutdown();
            ManagerAccess.Clear();
        }
        public void Dispose()
        {
            MinHookManager.Shutdown();
            ManagerAccess.Clear();
        }

        private static Assembly DefineAssembly(string name)
        {
            return AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run);
        }

        [Fact]
        public void Detach_ReleasesOnlyTheHooksOfThatMod()
        {
            // The wrapper names the owner without the suffix
            Assert.Equal("SomeMod", MinHookManager.GetOwnerName(mod));
            Assert.True(MinHookManager.RegisterHook("SomeMod", 0x10));
            Assert.True(MinHookManager.RegisterHook("SomeMod", 0x20));
            Assert.True(MinHookManager.RegisterHook("OtherMod", 0x30));

            MinHookManager.DetachAssembly(mod);

            Assert.Equal(new uint[] { 0x10, 0x20 }, ManagerAccess.ReleasedHooks.OrderBy(x => x));
            Assert.Equal(mod, Assert.Single(ManagerAccess.AssembliesWithoutHandlers));
            Assert.Equal(1, MinHookManager.GetRegisteredHooksCount());
        }

        [Fact]
        public void Detach_Twice_ReleasesAHookOnce()
        {
            MinHookManager.RegisterHook("SomeMod", 0x10);

            MinHookManager.DetachAssembly(mod);
            MinHookManager.DetachAssembly(mod);

            Assert.Single(ManagerAccess.ReleasedHooks);
        }

        [Fact]
        public void HookWithoutAnOwner_IsRefused()
        {
            Assert.False(MinHookManager.RegisterHook("", 0x10));
            Assert.Equal(0, MinHookManager.GetRegisteredHooksCount());
            MinHookManager.DetachAssembly(null);
            Assert.Empty(ManagerAccess.AssembliesWithoutHandlers);
        }
    }
}
