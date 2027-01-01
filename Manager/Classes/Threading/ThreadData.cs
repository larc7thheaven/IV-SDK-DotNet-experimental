using System;

namespace Manager.Classes.Threading
{
    internal class ThreadData
    {

        #region Variables
        public readonly int ThreadID;
        public UIntPtr TlsContext { get; private set; }
        #endregion

        #region Constructor
        public ThreadData(int threadId, UIntPtr tlsContext)
        {
            ThreadID = threadId;
            TlsContext = tlsContext;
        }
        #endregion

        public void UpdateTlsContext(UIntPtr newContext)
        {
            TlsContext = newContext;
        }

    }
}
