//css_ref SD.LLBLGen.Pro.ORMSupportClasses.dll;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AW.Data;
using AW.Data.Linq;
using AW.Data.CollectionClasses;
using AW.Data.EntityClasses;
using AW.Data.Queries;

public class Script
{
  public static IEnumerable Query()
  {
    return LookUpQueries.GetEmployees();
  }

}