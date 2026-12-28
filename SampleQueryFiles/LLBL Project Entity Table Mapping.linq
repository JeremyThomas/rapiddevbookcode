<Query Kind="Statements">
</Query>

// The project file is XML, so this needs no designer and works for every LLBLGen version
var project = XElement.Load(Path.Combine(Path.GetDirectoryName(Util.CurrentQueryPath), @"..\Ancillary\AW.llblgenproj"));

var tables = (from schema in project.Descendants("Schema")
			  from table in schema.Elements("Tables").Elements("Table")
			  select new
			  {
				  Key = (string) schema.Parent.Parent.Attribute("Name") + ":" + (string) schema.Attribute("Name") + ":" + (string) table.Attribute("Name"),
				  Description = table.Elements("CustomProperties").Elements("CustomProperty")
					  .Where(p => (string) p.Attribute("Name") == "MS_Description").Select(p => (string) p.Attribute("Value")).FirstOrDefault()
			  }).ToLookup(t => t.Key, t => t.Description);

(from mapping in project.Descendants("EntityMapping")
 let entity = ((string) mapping.Attribute("EntityName")).Split(':') // Group:Entity
 let table = (string) mapping.Attribute("TargetName") // Catalog:Schema:Table
 select new
 {
	 Group = entity[0],
	 Table = table,
	 Entity = entity[1],
	 Description = tables[table].FirstOrDefault()
 }).Dump();
