// Copyright (c) Microsoft.  All Rights Reserved.  Licensed under the Apache License, Version 2.0.  See License.txt in the project root for license information.

using System;
using System.IO;
using System.Linq;
using Microsoft.NodejsTools.TestAdapter;
using Microsoft.NodejsTools.TestAdapter.TestFrameworks;
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using Microsoft.VisualStudio.TestPlatform.ObjectModel.Adapter;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;

namespace TestAdapter.Tests
{
    [TestClass]
    public class TestDiscovererWorkerTests
    {
        [DataTestMethod]
        [DataRow("FormatServiceTests.js", "FormatService - format()", "date", "FormatService - format()")]
        [DataRow("XAxisTests.js", null, "XAxisService.axis() - Index Values", "global")]
        [DataRow("app.test.js", " ", "test", "global")]
        public void DiscoveryPreservesTestExplorerHierarchy(string file, string suite, string name, string expectedSuite)
        {
            var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            try
            {
                var relativeFile = Path.Combine("tests", file);
                var testFile = Path.Combine(root, relativeFile);
                var source = Path.Combine(root, "project.esproj");

                // Supply the framework's discovery output without installing a JavaScript test framework.
                var results = new[] { new { filepath = testFile, suite, name } };
                File.WriteAllText(Path.Combine(root, "find_tests.js"),
                    $"require('fs').writeFileSync(process.argv[4], JSON.stringify({JsonConvert.SerializeObject(results)}));");

                var node = Environment.GetEnvironmentVariable("PATH").Split(Path.PathSeparator)
                    .Select(dir => Path.Combine(dir, "node.exe")).First(File.Exists);
                var worker = new TestDiscovererWorker(source, node);
                var framework = new TestFramework(Path.Combine(root, "Jest"));
                var sink = new DiscoverySink();
                worker.DiscoverTests(new[] { testFile }, framework, new MessageLoggerMock(), sink, "Jest");

                var test = sink.TestCase;
                Assert.IsNotNull(test);
                Assert.AreEqual($"{relativeFile}::{expectedSuite}::{name}", test.FullyQualifiedName);
                Assert.AreEqual(name, test.DisplayName);
                var hierarchy = test.Properties.SingleOrDefault(p => p.Id == "TestCase.Hierarchy");
                Assert.IsNotNull(hierarchy, "Discovery must supply an explicit TestCase.Hierarchy to Test Explorer.");
                CollectionAssert.AreEqual(new[] { string.Empty, relativeFile, expectedSuite, name },
                    test.GetPropertyValue<string[]>(hierarchy, null));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private sealed class DiscoverySink : ITestCaseDiscoverySink
        {
            public TestCase TestCase { get; private set; }

            public void SendTestCase(TestCase discoveredTest)
            {
                Assert.IsNull(this.TestCase);
                this.TestCase = discoveredTest;
            }
        }
    }
}
