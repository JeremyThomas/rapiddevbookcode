<Query Kind="Statements">
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.LLBLGen.Pro.ApplicationCore.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.LLBLGen.Pro.Core.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.LLBLGen.Pro.DBDriverCore.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.LLBLGen.Pro.GeneratorCore.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.Tools.Algorithmia.dll</Reference>
  <Reference>&lt;ProgramFilesX86&gt;\Solutions Design\LLBLGen Pro v5.0\SD.Tools.BCLExtensions.dll</Reference>
  <Reference>&lt;RuntimeDirectory&gt;\System.Configuration.dll</Reference>
  <Namespace>SD.LLBLGen.Pro.ApplicationCore.Configuration</Namespace>
  <Namespace>SD.LLBLGen.Pro.ApplicationCore.ProjectClasses</Namespace>
  <Namespace>System.Configuration</Namespace>
</Query>

// Loads a project with the designer's own classes, so the designer's version must be able to open it.
// Build AW.Data first: the project uses its type converters. The query keeps AW.Data.dll open until you
// close it or press Ctrl+Shift+F5.
var designerFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Solutions Design\LLBLGen Pro v5.0");

// The set-up that the designer does when it starts
Action<string, string> log = (message, source) => Debug.WriteLine(message, source);
var preferences = new UserConfiguration();
var state = CoreStateSingleton.GetInstance();
state.Initialize(designerFolder, log, log, log);
state.PreferencesRetrievalFunc = () => preferences;
state.ConfigurationSettings = new ApplicationConfiguration(
	ConfigurationManager.OpenExeConfiguration(Path.Combine(designerFolder, "CliGenerator.exe")), designerFolder);
state.LoadObjectsAndConfigData(); // Database drivers, type converters and frameworks

var project = Project.Load(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Util.CurrentQueryPath), @"..\Ancillary\AW.llblgenproj")));
project.Inspect();