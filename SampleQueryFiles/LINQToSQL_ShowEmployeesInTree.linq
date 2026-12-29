<Query Kind="Expression">
  <Connection>
    <ID>75fd4086-1459-47ce-b6a5-3e7cfc442712</ID>
    <Persist>true</Persist>
    <Driver>LinqToSql</Driver>
    <Server>(localdb)\MSSQLLocalDB</Server>
    <CustomAssemblyPath>C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqToSQL\bin\Debug\AW.LinqToSQL.dll</CustomAssemblyPath>
    <CustomTypeName>AW.LinqToSQL.AWDataClassesDataContext</CustomTypeName>
    <Database>AdventureWorks</Database>
    <DisplayName>AW LINQToSQL</DisplayName>
  </Connection>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Helper.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.LinqPadExtensions.dll</Reference>
  <Reference Relative="..\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll">C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.LinqPadExtensions\bin\Debug\AW.Winforms.Helpers.dll</Reference>
</Query>

Employees.DisplayHierarchyInTree("EmployeeID", "ManagerID", "Title")
