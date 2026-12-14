using System;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// One log line as each test starts, only when the Editor was started with <c>-owTestTrace</c> (the CI gate passes
    /// it): a run that stops answering then names the test it stopped in, since the results file is written only at the
    /// end. Off everywhere else, so a run without the switch logs nothing more. Registered with the Test Runner API's
    /// callbacks, which a command-line run calls too.
    /// </summary>
    [InitializeOnLoad]
    internal static class OWTestTrace
    {
        static OWTestTrace()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-owTestTrace") < 0) return;
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Trace());
        }

        private sealed class Trace : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
            }

            public void RunFinished(ITestResultAdaptor result)
            {
            }

            public void TestStarted(ITestAdaptor test)
            {
                if (!test.IsSuite)
                    Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, null, "[ow-test] start {0}", test.FullName);
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
