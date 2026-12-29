using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: AssemblyTitle("AW.Web.Tests")]
[assembly: AssemblyDescription("Browser tests of the web applications")]
[assembly: ComVisible(false)]

// The sites share the databases, and starting them all at once is slow
[assembly: DoNotParallelize]
