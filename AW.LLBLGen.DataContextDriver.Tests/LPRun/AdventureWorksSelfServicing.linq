<Query Kind="Statements">
  <Connection>
    <ID>5b0f7f0e-3f0b-4b53-9b0c-0d8c2f1f5a01</ID>
    <Persist>false</Persist>
    <Driver Assembly="{DriverAssembly}" PublicKeyToken="{DriverPublicKeyToken}">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>{ModelFolder}\AW.Data.dll</CustomAssemblyPath>
    <CustomTypeName>AW.Data.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>data source=(localdb)\MSSQLLocalDB;initial catalog=AdventureWorks;integrated security=SSPI</CustomCxString>
    <DriverData>
      <AdapterType></AdapterType>
      <AdapterAssembly></AdapterAssembly>
      <ConnectionType>1</ConnectionType>
      <UseFields>True</UseFields>
    </DriverData>
  </Connection>
</Query>

StateProvince.Where(s => s.Name == "California").Select(s => new { State = s.Name, Country = s.CountryRegion.Name }).ToList().Dump();
