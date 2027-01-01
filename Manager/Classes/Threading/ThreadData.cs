using System;

namespace Manager.Classes.Threading
{
    internal class ThreadData
    {
        public readonly int ThreadID;
        public UIntPtr TlsContext { get; private set; }

        public ThreadData(int threadId, UIntPtr tlsContext)
        {
            ThreadID = threadId;
            TlsContext = tlsContext;
        }

        public void UpdateTlsContext(UIntPtr newContext)
        {
            TlsContext = newContext;
        }
    }
}
