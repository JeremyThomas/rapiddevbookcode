<Query Kind="Expression">
  <Connection>
    <ID>504f0219-5ccf-41fe-8e23-8ca9351286ba</ID>
    <Persist>true</Persist>
    <Server>(localdb)\MSSQLLocalDB</Server>
    <Database>Northwind</Database>
    <ShowServer>true</ShowServer>
  </Connection>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll</Reference>
</Query>

Employees.DisplayHierarchyInTree("EmployeeID", "ReportsTo", "FirstName")
