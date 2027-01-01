using System;
using System.IO;
using System.Reflection;
using Manager.Classes;
using Xunit;

namespace Manager.Tests
{
    public class AssemblyLoadErrorsTests
    {
        [Fact]
        public void Log_NamesTheFileAndTheError()
        {
            string file = Guid.NewGuid() + ".dll";

            AssemblyLoadErrors.Log("script", file, new InvalidOperationException("reason of " + file));

            Assert.True(Logger.Contains("trying to load script '" + file + "'"));
            Assert.True(Logger.Contains("reason of " + file));
        }

        [Fact]
        public void Log_MissingTypes_NamesEachMissingDependency()
        {
            string first = Guid.NewGuid().ToString(), second = Guid.NewGuid().ToString();
            Exception[] missing = { new FileNotFoundException(first), new FileNotFoundException(second) };

            AssemblyLoadErrors.Log("plugin", "Some.dll", new ReflectionTypeLoadException(new Type[2], missing));

            Assert.True(Logger.Contains("LoaderException #1: System.IO.FileNotFoundException: " + first));
            Assert.True(Logger.Contains("LoaderException #2: System.IO.FileNotFoundException: " + second));
        }
    }
}
