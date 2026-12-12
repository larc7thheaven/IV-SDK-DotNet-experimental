using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;

using IVSDKDotNet.Native;

using Manager.Extensions;

namespace Manager.Managers
{
    /// <summary>
    /// The Manager side of <c>FunctionV2.Call</c> (the wrapper forwards to it through <c>Main.CallNativeUsingManagedNativeCaller</c>).
    /// The wrapper's older <c>Function.Call</c> stays separate: it is what old scripts and the remote API use, and it can return an untyped
    /// result, which <see cref="Extensions.IntPtrExtensions.ToGeneric{T}"/> cannot.
    /// Calls game natives by hash or name. Every failure throws: <see cref="IVSDKDotNet.Exceptions.NativeNotFoundException"/>
    /// for unknown names, and the original exception for failed calls, so script callers see it through the usual script error handling.
    /// </summary>
    public static class ManagedNativeCaller
    {

        #region Variables
        private static Dictionary<string, uint> nativeNameToHash = new Dictionary<string, uint>();
        #endregion

        #region Methods
        public static void Init()
        {
            string fileName = Path.Combine(CLR.CLRBridge.IVSDKDotNetDataPath, "natives.txt");

            // Like the other managers, a failed init is logged and the manager keeps running: calls by hash still work,
            // calls by name throw NativeNotFoundException.
            if (!File.Exists(fileName))
            {
                Logger.LogErrorEx("Could not find {0}, so natives cannot be called by name. Make sure you installed IV-SDK .NET properly.", fileName);
                return;
            }

            nativeNameToHash = NativeListParser.Parse(File.ReadAllLines(fileName),
                (lineNumber, line) => Logger.LogWarningEx("natives.txt line {0} is not a valid NAME=0xHASH entry: {1}", lineNumber, line));
        }

        public static void Call(uint hash, params NativeArg[] args)
        {
            Call<uint>(hash, args);
        }
        public static void Call(eNativeHash hash, params NativeArg[] args)
        {
            Call<uint>((uint)hash, args);
        }
        public static void Call(string name, params NativeArg[] args)
        {
            Call<uint>(name, args);
        }
        #endregion

        #region Functions
        public static unsafe T Call<T>(uint hash, params NativeArg[] args)
        {
            T result = default;

            int outArgCount = 0;
            Dictionary<int, IntPtr> outArguments = new Dictionary<int, IntPtr>(args != null ? args.Length : 0); // args is checked for null below

            List<IntPtr> allocatedMemoryList = new List<IntPtr>();

            try
            {
                // Allocate new native context object
                using (IVNativeContext context = IVNativeContext.AllocateNew())
                {
                    // Push args to native context for native call
                    if (args != null)
                    {
                        for (int i = 0; i < args.Length; i++)
                        {
                            NativeArg arg = args[i];

                            // If argument is an object then that means it should be an out parameter
                            // A skipped argument would shift every later one, so anything that cannot be pushed fails the call
                            if (arg.IsOutArgument)
                            {
                                if (!context.PushOut(Marshal.SizeOf(arg.Type), out IntPtr outArg))
                                {
                                    // PushOut allocates before it pushes, so the memory exists even when the push failed
                                    if (outArg != IntPtr.Zero)
                                        Marshal.FreeHGlobal(outArg);

                                    throw new InvalidOperationException(string.Format("Could not push out argument {0} ({1}) for native 0x{2:X}.", i, arg.Type, hash));
                                }

                                outArguments.Add(i, outArg);
                                outArgCount++;
                                continue;
                            }

                            // Figure out type of argument
                            if (arg.Type == typeof(bool))
                            {
                                context.Push(Convert.ToBoolean(arg.Value));
                            }
                            else if (arg.Type == typeof(byte))
                            {
                                context.Push(Convert.ToByte(arg.Value));
                            }
                            else if (arg.Type == typeof(sbyte))
                            {
                                context.Push(Convert.ToSByte(arg.Value));
                            }
                            else if (arg.Type == typeof(char))
                            {
                                context.Push(Convert.ToChar(arg.Value));
                            }
                            else if (arg.Type == typeof(float))
                            {
                                context.Push(Convert.ToSingle(arg.Value));
                            }
                            else if (arg.Type == typeof(int))
                            {

                                context.Push(Convert.ToInt32(arg.Value));
                            }
                            else if (arg.Type == typeof(uint))
                            {
                                context.Push(Convert.ToUInt32(arg.Value));
                            }
                            else if (arg.Type == typeof(short))
                            {
                                context.Push(Convert.ToInt16(arg.Value));
                            }
                            else if (arg.Type == typeof(ushort))
                            {
                                context.Push(Convert.ToUInt16(arg.Value));
                            }
                            else if (arg.Type == typeof(Vector2))
                            {
                                context.Push((Vector2)arg.Value);
                            }
                            else if (arg.Type == typeof(Vector3))
                            {
                                context.Push((Vector3)arg.Value);
                            }
                            else if (arg.Type == typeof(Quaternion))
                            {
                                context.Push((Quaternion)arg.Value);
                            }
                            else if (arg.Type == typeof(string))
                            {
                                string str = Convert.ToString(arg.Value);

                                byte[] bytes = System.Text.Encoding.ASCII.GetBytes(str + "\0"); // Convert to ASCII, add null terminator
                                IntPtr hGlobal = Marshal.AllocHGlobal(bytes.Length);
                                allocatedMemoryList.Add(hGlobal);

                                fixed (byte* ptr = bytes)
                                {
                                    Buffer.MemoryCopy(ptr, (void*)hGlobal, bytes.Length, bytes.Length);
                                }

                                context.Push(hGlobal);
                            }
                            else
                            {
                                // For example Vector4, which NativeArg converts from but the native context cannot push
                                throw new NotSupportedException(string.Format("Argument {0} of native 0x{1:X} has unsupported type {2}.", i, hash, arg.Type));
                            }
                        }
                    }

                    // Invoke the native with the given context
                    if (ThreadManager.IsCurrentThreadTheMainThread())
                        IVNativeInvoke.Invoke(hash, context);
                    else
                        ThreadManager.SetCurrentThreadTlsContextToMainThreadContextAndExecute(() => IVNativeInvoke.Invoke(hash, context));

                    // Get the result of the native invokation
                    context.GetResult(out IntPtr resultPtr);
                    result = resultPtr.ToGeneric<T>();

                    // After the native was invoked, we can set the out arguments
                    if (outArgCount != 0)
                    {
                        foreach (KeyValuePair<int, IntPtr> item in outArguments)
                        {
                            args[item.Key].SetValue(Marshal.PtrToStructure(item.Value, args[item.Key].Type));
                        }
                    }
                }
            }
            finally
            {
                foreach (KeyValuePair<int, IntPtr> item in outArguments)
                    Marshal.FreeHGlobal(item.Value);

                for (int i = 0; i < allocatedMemoryList.Count; i++)
                    Marshal.FreeHGlobal(allocatedMemoryList[i]);
            }

            return result;
        }
        public static T Call<T>(eNativeHash hash, params NativeArg[] args)
        {
            return Call<T>((uint)hash, args);
        }
        public static T Call<T>(string name, params NativeArg[] args)
        {
            if (name == null || !nativeNameToHash.TryGetValue(name, out uint hash))
                throw new IVSDKDotNet.Exceptions.NativeNotFoundException(name);

            return Call<T>(hash, args);
        }

        public static bool TryGetNativeHashFromString(string name, out uint hash)
        {
            if (name == null)
            {
                hash = 0;
                return false;
            }

            return nativeNameToHash.TryGetValue(name, out hash);
        }
        #endregion

    }
}
