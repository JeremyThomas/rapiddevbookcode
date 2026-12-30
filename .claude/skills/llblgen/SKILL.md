---
name: llblgen
description: Work with LLBLGen Pro in this repository. Use when regenerating entity code, editing a .llblgenproj file, moving a branch to another LLBLGen version, writing or debugging LLBLGen LINQ or QuerySpec queries, finding out which LLBLGen version fixed or changed something, handling type converter or mapping validation errors, changing the LINQPad drivers or finding LINQPad's documentation, or looking into failing tests in AW.Tests or the LINQPad driver tests.
---

# LLBLGen Pro

## Read what the task needs

| Task | File |
|---|---|
| Regenerate code, or fix a generator error | [regenerating.md](regenerating.md) |
| Move a branch to a new LLBLGen version | [upgrading.md](upgrading.md) |
| Write a query, or explain a wrong result | [queries.md](queries.md) |
| Run tests, or judge a failure | [testing.md](testing.md) |
| Change the LINQPad driver, or a helper it calls | [linqpad-driver.md](linqpad-driver.md) |

## The two models

| | AdventureWorks | Northwind |
|---|---|---|
| Project file | `Ancillary/AW.llblgenproj` | `Northwind/DAL/Northwind.llblgenproj` |
| Generated into | `AW.Data` | `Northwind/DAL`, and `Northwind/Dm` from 5.2 |
| Template group | SelfServicing | Adapter |
| Getting data | Entities load and save themselves: `customer.Save()`, `customer.SalesOrderHeaders` loads on first use | Everything goes through a `DataAccessAdapter`. Nothing loads by itself, so use a prefetch path |
| LINQ | `MetaSingletons.MetaData.Customer` | `new LinqMetaData(adapter).Customer` |

Check which model a file belongs to before you copy code between them.

## Generated and hand-written code

The generator overwrites its own files. Hand-written code survives in two places:

- A separate file, usually a `partial class`. Prefer this.
- Between `__LLBLGENPRO_USER_CODE_REGION_START` and `__LLBLGENPRO_USER_CODE_REGION_END` in a generated file.

To change anything else in a generated file, change the `.llblgenproj` and regenerate.

## Looking things up

- Fixes by version: https://www.llblgen.com/Pages/ChangelogBrowser.aspx. Check this first when a query gives a wrong result on one version only, or when you need the version of a fix. For one version, add `?ApplicationID=28&PackageID=0&ComponentID=0&S=4&ST=&Page=1`: 28 is 5.12, and the other numbers are in the page's list.
- Documentation for one version: https://www.llblgen.com/Documentation/5.3/ and so on.
- Forum: https://www.llblgen.com/tinyforum. A thread is at `/Thread/<id>`.
