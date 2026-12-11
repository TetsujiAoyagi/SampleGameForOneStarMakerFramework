#nullable enable

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

// Applied to every test in every suite: an unexpected error log fails the test, as in Unity Test Framework.
[assembly: UnityEngine.TestTools.UnityLogRules]

namespace UnityEngine
{
    /// <summary>Base type some signatures mention. No engine object exists out here.</summary>
    public class Object { }

    public enum LogType { Error = 0, Assert = 1, Warning = 2, Log = 3, Exception = 4 }

    /// <summary>
    /// Stand-in for <c>UnityEngine.Debug</c>. Messages go to the test output, and error-level messages are
    /// recorded so that <see cref="TestTools.UnityLogRulesAttribute"/> can fail the test the way Unity does.
    /// </summary>
    public static class Debug
    {
        public static void Log(object message) => TestTools.UnityLogRecorder.Record(LogType.Log, message);
        public static void LogWarning(object message) => TestTools.UnityLogRecorder.Record(LogType.Warning, message);
        public static void LogError(object message) => TestTools.UnityLogRecorder.Record(LogType.Error, message);
        public static void LogAssertion(object message) => TestTools.UnityLogRecorder.Record(LogType.Assert, message);
        public static void LogException(Exception exception)
            => TestTools.UnityLogRecorder.Record(LogType.Exception, exception == null ? "Null" : exception.GetType().Name + ": " + exception.Message);
        public static void LogFormat(string format, params object[] args) => Log(string.Format(format, args));
        public static void LogWarningFormat(string format, params object[] args) => LogWarning(string.Format(format, args));
        public static void LogErrorFormat(string format, params object[] args) => LogError(string.Format(format, args));
    }
}

namespace UnityEngine.TestTools
{
    /// <summary>
    /// Stand-in for the part of <c>UnityEngine.TestTools.LogAssert</c> that does not need the engine.
    /// </summary>
    public static class LogAssert
    {
        public static bool ignoreFailingMessages
        {
            get => UnityLogRecorder.IgnoreFailingMessages;
            set => UnityLogRecorder.IgnoreFailingMessages = value;
        }

        public static void Expect(LogType type, string message) => UnityLogRecorder.Expect(type, message, null);
        public static void Expect(LogType type, Regex message) => UnityLogRecorder.Expect(type, null, message);
        public static void NoUnexpectedReceived() => UnityLogRecorder.AssertClean();
    }

    internal static class UnityLogRecorder
    {
        private sealed class Expectation
        {
            public LogType Type;
            public string? Text;
            public Regex? Pattern;
            public override string ToString() => "[" + Type + "] " + (Text ?? (Pattern == null ? "" : "Regex: " + Pattern));
        }

        private static readonly object Gate = new();
        private static readonly List<Expectation> Expected = new();
        private static readonly List<string> Unexpected = new();
        internal static bool IgnoreFailingMessages;

        internal static void Reset()
        {
            lock (Gate) { Expected.Clear(); Unexpected.Clear(); IgnoreFailingMessages = false; }
        }

        internal static void Expect(LogType type, string? text, Regex? pattern)
        {
            lock (Gate) Expected.Add(new Expectation { Type = type, Text = text, Pattern = pattern });
        }

        internal static void Record(LogType type, object? message)
        {
            var text = message?.ToString() ?? "Null";
            try { TestContext.Progress.WriteLine("[Unity " + type + "] " + text); } catch (InvalidOperationException) { }
            lock (Gate)
            {
                for (var i = 0; i < Expected.Count; i++)
                {
                    var e = Expected[i];
                    if (e.Type != type) continue;
                    if (e.Text != null ? e.Text != text : e.Pattern == null || !e.Pattern.IsMatch(text)) continue;
                    Expected.RemoveAt(i);
                    return;
                }
                var failing = type == LogType.Error || type == LogType.Assert || type == LogType.Exception;
                if (failing && !IgnoreFailingMessages) Unexpected.Add("[" + type + "] " + text);
            }
        }

        internal static void AssertClean()
        {
            string? problem = null;
            lock (Gate)
            {
                if (Unexpected.Count > 0) problem = "Unhandled log message: '" + Unexpected[0] + "'. Use UnityEngine.TestTools.LogAssert.Expect";
                else if (Expected.Count > 0) problem = "Expected log did not appear: " + Expected[0];
                Expected.Clear();
                Unexpected.Clear();
            }
            if (problem != null) Assert.Fail(problem);
        }
    }

    /// <summary>
    /// Runs around every test: clears the log state before it, and after it fails the test when an
    /// error-level message was logged without <see cref="LogAssert.Expect(LogType, string)"/>, or when an
    /// expected message never appeared.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class UnityLogRulesAttribute : Attribute, ITestAction
    {
        public ActionTargets Targets => ActionTargets.Test;
        public void BeforeTest(ITest test) => UnityLogRecorder.Reset();
        public void AfterTest(ITest test) => UnityLogRecorder.AssertClean();
    }
}
