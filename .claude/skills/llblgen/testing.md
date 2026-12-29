# Testing

The commands, databases and test DLLs are in `AGENTS.md`. AdventureWorks is case-sensitive.

## AW.Tests

Expected on 5.0: 204 passed, 14 failed, 3 skipped. On 5.1 to 5.3: 201 passed, until `DynamicDataModelTest` is merged up. Compare the names, not only the numbers.

Known failures:

- `BiDirectionalManyToMany`
- `CheckAWEntitiesCanBeFetchedTest`
- `EmployeeAddressesEmployeeContactIndividualsTest`
- `GeneralEntityCollectionDataScopeDeleteTargetPerEntityTest`
- `GeneralEntityCollectionDataScopeDeleteTest`
- `GeneralEntityCollectionDataScopeDeleteViaSaveTest`
- `GeneralEntityCollectionDataScopeDeleteViaSaveWithTransactionTest`
- `GetCustomerListLinqedTypedListTest`
- `GetPropertiesToSerializeXmlElementTest`
- `NestedQueryOnTotheSameEntityTwiceTest`
- `NestedQueryUsingFirst`
- `ResultPropertyCollectionTest` (needs LDAP)
- `TestCrossJoinWithInterfaceQuery`
- `TestLetProjectionOrdering`

`Ancillary\Invoke-Tests.ps1` reads this list, from the lines that start with a name in backticks.

Tests for bugs in LLBLGen are in the category `LLBLGen bug`. Their `LLBLGen` property has the version the bug was found in, where it is known.

Skipped: `LoadConfigurationTest`, `SerializeSettingsToCSharpTest`, `VisualStudioDataConnectionDialogTest`.

When you fix one, remove it from this list on the same branch.

## AW.DebugVisualizers.Tests

Expect 44 passed and 2 failed. Known failures, both need LDAP:

- `ResultPropertyCollectionTest`
- `SearchResultCollectionTest`

## LINQPad driver

`LPRunTest` runs the `.linq` files in `LPRun` through LINQPad 5's `LPRun.exe`, so it tests the driver in the real host. Expect 22 passed and 1 skipped.

- Each file compares its results with expected values. Some differ by LLBLGen version: see the constants in `LPRunTest.cs`. They conflict when you merge 5.1 into 5.2; keep the 5.2 values.
- Don't put the model DLLs in the same folder as another `LINQPad.exe`. `LPRun` then exits with 0 without running the query.
