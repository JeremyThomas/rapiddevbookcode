<Query Kind="Statements">
  <Connection>
    <ID>5b0f7f0e-3f0b-4b53-9b0c-0d8c2f1f5a02</ID>
    <Persist>false</Persist>
    <Driver Assembly="{DriverAssembly}" PublicKeyToken="{DriverPublicKeyToken}">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>{ModelFolder}\Northwind.DAL.dll</CustomAssemblyPath>
    <CustomTypeName>Northwind.DAL.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>{NorthwindConnectionString}</CustomCxString>
    <AppConfigPath>{QueryFolder}\Northwind.config</AppConfigPath>
    <DriverData>
      <AdapterType>Northwind.DAL.SqlServer.DataAccessAdapter</AdapterType>
      <AdapterAssembly>{ModelFolder}\Northwind.DAL.SqlServer.dll</AdapterAssembly>
      <ConnectionType>2</ConnectionType>
      <UseFields>True</UseFields>
    </DriverData>
  </Connection>
</Query>

Customer.Where(c => c.Country == "UK").OrderBy(c => c.CompanyName).Take(2).Select(c => new { c.CompanyName, c.City }).ToList().Dump();
