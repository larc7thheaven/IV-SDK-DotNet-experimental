using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using IVSDKDotNet.Internal;

namespace Manager.Threading
{
    internal static class ThreadManager
    {
        private static volatile bool wasInitialized;

        // Never null: other threads can still ask for something while Shutdown runs
        private static readonly ConcurrentDictionary<int, NetThread> threads = new ConcurrentDictionary<int, NetThread>();
        private static readonly ConcurrentDictionary<int, UIntPtr> temporaryThreadTlsContextStorage = new ConcurrentDictionary<int, UIntPtr>();
        private static readonly ConcurrentDictionary<GameThread, ThreadData> gameThreadDataStorage = new ConcurrentDictionary<GameThread, ThreadData>(1, (int)GameThread.COUNT);

        // Managed ID of the game's main thread, cached because it is checked for every native call (-1 = unknown)
        private static volatile int mainThreadId = -1;

        private static volatile bool wasUnknownMainThreadLogged;

        /// <summary>
        /// Called where a thread is created or registered: too early or too late (a boot-order mistake in Main) it fails here instead of
        /// showing up later as a null thread. Everything else stays quiet, because the UI and shutdown use it while nothing runs.
        /// </summary>
        private static void ThrowIfNotInitialized(string caller)
        {
            if (!wasInitialized)
                throw new InvalidOperationException("ThreadManager." + caller + " was called before ThreadManager.Init() or after ThreadManager.Shutdown().");
        }

        public static void Init()
        {
            if (wasInitialized)
                return;

            wasInitialized = true;
        }
        public static void Shutdown()
        {
            if (!wasInitialized)
                return;

            wasInitialized = false;
            mainThreadId = -1;

            // Forcefully abort all threads that were not asked to end yet. The others are background threads that wait:
            // they end together with the game.
            foreach (NetThread thread in threads.Values)
            {
                if (thread.IsRunning)
                    thread.ForceShutdown();
            }

            threads.Clear();
            temporaryThreadTlsContextStorage.Clear();
            gameThreadDataStorage.Clear();
        }

        // NEEDS TO BE CALLED FROM THE MAIN THREAD!
        public static void ProcessMainThread()
        {
            if (!wasInitialized)
                return;

            DateTime dtNow = DateTime.UtcNow;
            foreach (KeyValuePair<int, NetThread> entry in threads)
            {
                // Check if the thread is dead, so we can remove it
                if (!entry.Value.IsThreadAlive)
                {
                    if (threads.TryRemove(entry.Key, out NetThread t))
                    {
                        Helper.WriteToDebugOutput(Priority.Default, "Removed thread {0} ({1}) from threads dictionary because it is no longer alive.", entry.Key, entry.Value.ThreadName);

                        // It ended, so nothing uses its wait handles anymore; NetThread stays safe to call after Dispose
                        t.Dispose();
                    }

                    continue;
                }

                // A thread that was asked to shut down only notices once it continues. Not while it waits inside of a script:
                // the code of that script would run on.
                if (entry.Value.WasShutdownRequested && !entry.Value.IsCurrentlyWaiting)
                    entry.Value.TickNow(maximumStartupWait: 0);

                // Forcefully shut the thread down if it is still alive even tho a shut down was requested
                if (entry.Value.WasShutdownRequested && dtNow > entry.Value.ExpectShutdownAt)
                {
                    // Force abort the thread
                    Helper.WriteToDebugOutput(Priority.Medium, "Forcing thread {0} to shut down because it failed to shut down safely.", entry.Key);

                    // If it ended, the next call removes it like every other dead thread. Otherwise there is nothing left to try.
                    if (!entry.Value.ForceShutdown() && threads.TryRemove(entry.Key, out NetThread t))
                        Logger.LogWarningEx("Thread {0} ({1}) could not be stopped. It stays in memory until the game is closed.", entry.Key, t.ThreadName);
                }
            }
        }

        // - - - GAME THREAD STUFF - - -
        /// <summary>
        /// Stores the data of a game thread such as its ID and its TlsContext that we can retrieve later on by using the <see cref="GetGameThreadData(GameThread)"/> function.
        /// </summary>
        /// <param name="thread">The thread we want to store the ID of.</param>
        public static void StoreGameThreadData(GameThread thread)
        {
            if (!wasInitialized)
                return;

            if (gameThreadDataStorage.TryGetValue(thread, out ThreadData data))
            {
                data.UpdateTlsContext(TlsHelper.GetTlsContext());
            }
            else
            {
                data = new ThreadData(GetCurrentThreadID(), TlsHelper.GetTlsContext());
                gameThreadDataStorage[thread] = data;
            }

            if (thread == GameThread.MainThread)
                mainThreadId = data.ThreadID;
        }

        // - - - TLS CONTEXT STUFF - - -
        /// <summary>
        /// Runs <paramref name="a"/>, which calls a native, with the TLS context of the main thread: natives only work with that one.
        /// The calling thread gets its own context back afterwards.
        /// </summary>
        /// <returns>
        /// False when <paramref name="a"/> did not run, because the main thread is not known before the first ProcessPad. That is logged once.
        /// </returns>
        public static bool TryRunWithMainThreadContext(Action a)
        {
            if (IsCurrentThreadTheMainThread())
            {
                a();
                return true;
            }

            ThreadData mainThreadData = GetGameThreadData(GameThread.MainThread);
            if (mainThreadData == null)
            {
                if (!wasUnknownMainThreadLogged)
                {
                    wasUnknownMainThreadLogged = true;
                    Logger.LogWarning("[ThreadManager] A native was not called, because the main thread of the game is not known before the first frame (only logged once).");
                }

                Helper.BreakInDebugger();
                return false;
            }

            RunWithTlsContext(mainThreadData.TlsContext, a);
            return true;
        }
        /// <summary>
        /// Runs <paramref name="a"/> with the TLS context of the render thread, or with the one of the calling thread while the render
        /// thread is not known yet.
        /// </summary>
        public static void RunWithRenderThreadContext(Action a)
        {
            ThreadData renderThreadData = GetGameThreadData(GameThread.RenderThread);

            if (renderThreadData == null)
            {
                Helper.BreakInDebugger();
                a();
                return;
            }

            RunWithTlsContext(renderThreadData.TlsContext, a);
        }
        private static void RunWithTlsContext(UIntPtr context, Action a)
        {
            UIntPtr ownContext = TlsHelper.GetTlsContext();

            TlsHelper.SetTlsContext(context);

            try
            {
                a();
            }
            finally
            {
                TlsHelper.SetTlsContext(ownContext);
            }
        }

        /// <summary>
        /// Gets the tls context of the calling thread and stores it in a list.
        /// </summary>
        public static void StoreCurrentThreadTlsContext()
        {
            if (!wasInitialized)
                return;

            temporaryThreadTlsContextStorage.TryAdd(GetCurrentThreadID(), TlsHelper.GetTlsContext());
        }
        /// <summary>
        /// Sets the tls context of the calling thread to the one of <paramref name="targetThread"/>.
        /// </summary>
        public static void ChangeTlsContextOfCurrentThreadToContextOfTargetThread(GameThread targetThread)
        {
            if (!wasInitialized)
                return;

            ThreadData data = GetGameThreadData(targetThread);

            if (data == null)
            {
                Helper.BreakInDebugger();
                return;
            }

            // Set tls context to the one of the given thread
            TlsHelper.SetTlsContext(data.TlsContext);
        }
        /// <summary>
        /// Retrieves the previously stored tls context of the calling thread and restores it.
        /// </summary>
        public static void RestoreTlsContextForCurrentThread()
        {
            if (!wasInitialized)
                return;

            int currentThreadId = GetCurrentThreadID();

            if (temporaryThreadTlsContextStorage.TryRemove(currentThreadId, out UIntPtr ctx))
                TlsHelper.SetTlsContext(ctx);
        }

        public static NetThread[] GetActiveThreads()
        {
            if (!wasInitialized)
                return Array.Empty<NetThread>();

            return threads.Values.ToArray();
        }

        public static KeyValuePair<GameThread, ThreadData>[] GetDataOfGameThreads()
        {
            if (!wasInitialized)
                return Array.Empty<KeyValuePair<GameThread, ThreadData>>();

            return gameThreadDataStorage.ToArray();
        }

        /// <summary>Null if nothing was stored for this thread yet.</summary>
        public static ThreadData GetGameThreadData(GameThread thread)
        {
            if (!wasInitialized)
                return null;
            if (gameThreadDataStorage.TryGetValue(thread, out ThreadData data))
                return data;

            return null;
        }

        public static int GetCurrentThreadID()
        {
            return Thread.CurrentThread.ManagedThreadId;
        }

        public static bool IsCurrentThreadTheMainThread()
        {
            int id = mainThreadId;
            return id != -1 && GetCurrentThreadID() == id;
        }
        public static bool IsMainThreadKnown()
        {
            return mainThreadId != -1;
        }

        /// <summary>
        /// Takes over a thread that was not launched yet. <see cref="ProcessMainThread"/> removes and disposes it once it ended.
        /// </summary>
        /// <param name="name">Only used for debugging purposes.</param>
        /// <returns>False if the thread could not be added. It is disposed then.</returns>
        /// <exception cref="InvalidOperationException">The manager is not initialized.</exception>
        public static bool TryRegisterThread(NetThread thread, string name)
        {
            ThrowIfNotInitialized(nameof(TryRegisterThread));

            if (!threads.TryAdd(thread.ThreadID, thread))
            {
                Helper.WriteToDebugOutput(Priority.High, "Failed to register thread {0} ({1}). There is already a thread with this ID.", thread.ThreadID, name);
                thread.Dispose();
                return false;
            }

            thread.SetThreadName(name);

            Helper.WriteToDebugOutput(Priority.Default, "Registered thread {0} ({1}).", thread.ThreadID, name);
            return true;
        }

        public static bool TryGetThread(int threadId, out NetThread thread)
        {
            if (!wasInitialized || threadId < 0)
            {
                thread = null;
                return false;
            }

            return threads.TryGetValue(threadId, out thread);
        }

        /// <returns>False if there is no thread with this ID.</returns>
        public static bool WaitInThread(int threadId, int milliseconds)
        {
            if (!TryGetThread(threadId, out NetThread thread))
                return false;

            thread.Wait(milliseconds);
            return true;
        }

        /// <summary>Asks the thread to end. <see cref="ProcessMainThread"/> forces it to when it does not in time.</summary>
        /// <returns>False if there is no thread with this ID.</returns>
        public static bool RequestShutdownOfThread(int threadId)
        {
            if (!TryGetThread(threadId, out NetThread thread))
                return false;

            thread.RequestShutdown();
            return true;
        }
    }
}
