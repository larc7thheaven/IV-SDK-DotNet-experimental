using System;

using Xunit;

namespace Manager.Tests
{
    public class NativeFailureTests
    {
        /// <summary>
        /// The wrapper throws an AccessViolationException itself when a native crashed (NativeInvoke.h). It relies on .NET Framework
        /// only hiding the ones that come from the processor from ordinary catch blocks.
        /// </summary>
        [Fact]
        public void ScriptsCanCatchAnAccessViolationThatWasThrown()
        {
            bool caught = false;

            try
            {
                throw new AccessViolationException("The native function crashed.");
            }
            catch (Exception)
            {
                caught = true;
            }

            Assert.True(caught);
        }
    }
}
