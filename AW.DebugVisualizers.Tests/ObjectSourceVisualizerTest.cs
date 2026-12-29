using System;
using System.Collections.Generic;
using System.IO;
using AW.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ObjectAsSourceCodeVisualizer;

namespace AW.DebugVisualizers.Tests
{
  [TestClass, TestCategory("No database")]
  public class ObjectSourceVisualizerTest
  {
    private static readonly List<Version> Versions = new List<Version> {new Version(1, 0), new Version(2, 0)};

    [TestMethod]
    public void SendsTheSourceAsText()
    {
      using (var stream = new MemoryStream())
      {
        new ObjectSourceVisualizerObjectSource().GetData(Versions, stream);
        stream.Position = 0;
        var source = new StreamReader(stream).ReadToEnd();
        Assert.AreEqual(Versions.SerializeToCSharp(), source);
        StringAssert.Contains(source, "Version");
      }
    }

    [TestCategory("Winforms"), TestMethod, Timeout(30000)]
    public void ShowInVisualizerDevelopmentHostTest()
    {
      VisualizerHost.AssertShows(Versions, typeof (ObjectSourceVisualizer), typeof (ObjectSourceVisualizerObjectSource), "Query Runner");
    }
  }
}
