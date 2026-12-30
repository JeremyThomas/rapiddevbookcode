// The methods that show a control. LPRun has no window, so they write the data.
{Query}.DisplayInGrid();
this.Explore();
new[] {new {Id = 2, ParentId = 1, Name = "Child"}}.DisplayHierarchyInTree("Id", "ParentId", "Name");
new {Id = 3, ParentId = 1, Name = "Inspected"}.Inspect();
