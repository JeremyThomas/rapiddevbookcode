using System;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.Tests
{
  /// <summary>
  ///   For queries that should work but fail because of a bug in LLBLGen
  /// </summary>
  internal static class LLBLGenBug
  {
    /// <summary>
    ///   Passes as long as LLBLGen has the bug, so that the test fails with the first version that fixes it.
    /// </summary>
    /// <param name="message">A part of the message that belongs to the bug, so that another error doesn't pass</param>
    /// <param name="query">Runs the query</param>
    public static void AssertStillFails<TException>(string message, Action query) where TException : Exception
    {
      TException exception = null;
      try
      {
        query();
      }
      catch (TException e)
      {
        exception = e;
      }
      var version = FileVersionInfo.GetVersionInfo(typeof(IEntityCore).Assembly.Location).FileVersion;
      Assert.IsNotNull(exception, $"This query works with LLBLGen {version}, so the bug is fixed. Check its result here instead, and update queries.md.");
      Assert.Contains(message, exception.Message);
    }
  }
}
