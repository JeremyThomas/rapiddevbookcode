# Queries

`AW.Data/Queries/CustomerQueries.cs` has the same query in several styles: LINQ, QuerySpec and the older predicate API. Copy the style of the code around you.

```csharp
// SelfServicing, LINQ
var stores = MetaSingletons.MetaData.Store.Where(s => s.Name.StartsWith("A")).ToList();

// SelfServicing, QuerySpec
var qf = new QueryFactory();
var rows = new TypedListDAO().FetchQuery(qf.CustomerViewQuerySpec.Where(filter).Page(1, 50));

// Adapter, LINQ with a prefetch path
using (var adapter = new DataAccessAdapter())
{
  var customers = new LinqMetaData(adapter).Customer.WithPath(p => p.Prefetch(c => c.Orders)).ToList();
}
```

`MetaSingletons.MetaData` is one shared object without a transaction. `AddContext` gives it a context, which isn't safe to use on several threads.

## Known problems

Look here before you decide that a query is wrong. "Seen on" is where we ran it, so other versions may have it too.

| Query | Result | Seen on | What to do |
|---|---|---|---|
| A join that gets wrapped in an outer query | Fields come from the wrong entity, without an error | 5.0.10, 5.1.7. Fixed in 5.2.5 and 5.3.2, and for subtypes in 5.2.6 and 5.3.3 (forum thread 24546) | Select the fields you need in the join itself, and check the values |
| `Intersect` or `Except` on one column | `Subquery returned more than 1 value` | 5.0 to 5.3 | Select two columns |
| `Intersect` or `Except` on two columns | Duplicates stay in the result | 5.0 to 5.3 | `Distinct()` in memory |
| An enum field such as `ProductLine` in a nested scalar query | `FormatException`, as the type converter isn't used | 5.0 to 5.3 | Select the field in the outer query |
| `OrderBy(p => p.Item1)` after projecting to a `ValueTuple` | `Invalid column name 'Item1'` | 5.0 to 5.3 | Order before the projection |
| A filter or order on a property that the projection sets with a constructor, `select new Row(c.FirstName)` | `Invalid column name 'FirstName'`, as the column gets the name of the parameter, `firstName` | 5.0, only in a case-sensitive database | Set properties: `new Row { FirstName = c.FirstName }` |
| The same with an entity as the parameter, `select new Row(c)` | `Invalid column name` | 5.0 | As above |
| A nested `First` with a related entity in its predicate, `First(c => c.ContactID == a.Employee.ContactID)` | `could not be bound` | 5.0 | Join the related entity in the outer query |
| Two nested `First` queries that go through the same related entity | `could not be bound` | 5.0 | Join in the outer query |
| A collection after two or more related entities, `select a.Employee.Contact.Individuals` | `this field wasn't found in the projection of the entity` | 5.0 | Start one entity later, `select e.Contact.Individuals` |
| A join with an `IQueryable<T>` where `T : IProduct` | `Unexpected ON clause operand` | 5.0 | `where T : class, IProduct` |
| A join with an `IQueryable<IProduct>` | `could not be bound` | 5.0 | Make the method generic, as above |
| `IncludeFields` | An excluded `byte[]` field is an empty array, not null | 5.0 to 5.3 | Don't test it for null |

The checks for these are in `AW.LLBLGen.DataContextDriver.Tests/LPRun/*.linq`, `AW.Test/BugsTest.cs` and `AW.Test/NorthwindTest.cs`. The constants in `LPRunTest.cs` hold the wrong results that 5.0 and 5.1 are expected to give.

When you find another one, add a check there and a row here.
