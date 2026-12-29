//css_ref SD.LLBLGen.Pro.ORMSupportClasses.dll;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AW.Data;
using AW.Data.Linq;
using AW.Data.Queries;
using AW.Data.ViewModels;

public class Script
{
  public static IEnumerable Query()
  {
    return CustomerQueries.GetCustomerViewTypedView(new OrderSearchCriteria(), 5);
  }

}