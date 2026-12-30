// Contains on an array must give the same as on a List, as C# 14 chooses another method for it.
var ids = new[] {1, 2, 3};
var nullableIds = new int?[] {1, 2, 3};
var cities = new[] {"London", "Berlin"};
var dates = Order.Select(o => o.OrderDate).Take(3).ToArray();
new[]
{
	new {Type = "Int32", Same = Same(Order.Count(o => ids.Contains(o.EmployeeId.Value)), Order.Count(o => ids.ToList().Contains(o.EmployeeId.Value)))},
	new {Type = "Nullable", Same = Same(Order.Count(o => nullableIds.Contains(o.EmployeeId)), Order.Count(o => nullableIds.ToList().Contains(o.EmployeeId)))},
	new {Type = "String", Same = Same(Customer.Count(c => cities.Contains(c.City)), Customer.Count(c => cities.ToList().Contains(c.City)))},
	new {Type = "Not", Same = Same(Customer.Count(c => !cities.Contains(c.City)), Customer.Count(c => !cities.ToList().Contains(c.City)))},
	new {Type = "Date", Same = Same(Order.Count(o => dates.Contains(o.OrderDate)), Order.Count(o => dates.ToList().Contains(o.OrderDate)))},
	new {Type = "In memory", Same = ids.Contains(2) && !ids.Contains(4)}
}.Dump();

bool Same(int withArray, int withList) => withArray > 0 && withArray == withList;
