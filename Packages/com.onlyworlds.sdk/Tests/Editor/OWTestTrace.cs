using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine;

[assembly: OnlyWorlds.Sdk.Tests.Editor.OWTestTrace]

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// One log line as each test starts, only when the Editor was started with <c>-owTestTrace</c> (the CI gate passes
    /// it): a run that stops answering then names the test it stopped in, since the results file is written only at the
    /// end. Off everywhere else, so a run without the switch logs nothing more.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class OWTestTraceAttribute : Attribute, ITestAction
    {
        private static readonly bool On = Array.IndexOf(Environment.GetCommandLineArgs(), "-owTestTrace") >= 0;

        public ActionTargets Targets => ActionTargets.Test;

        public void BeforeTest(ITest test)
        {
            if (On) Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[ow-test] start {0}", test.FullName);
        }

        public void AfterTest(ITest test)
        {
        }
    }
}
