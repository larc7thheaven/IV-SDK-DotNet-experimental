namespace Manager.Classes.Remote
{
    public class NativeCallResult
    {
        public object Result;
        public object[] Arguments;

        internal NativeCallResult(object result, object[] args)
        {
            Result = result;
            Arguments = args;
        }
    }
}
