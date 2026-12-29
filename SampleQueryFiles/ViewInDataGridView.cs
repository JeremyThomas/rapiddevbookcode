//css_ref SD.LLBLGen.Pro.ORMSupportClasses.dll
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AW.Data;
using AW.Data.Linq;
using AW.Winforms.Helpers.DataEditor;

public class Script
{
  public static IEnumerable Query()
  {
		var x = from soh in MetaSingletons.MetaData.SalesOrderHeader
						where ((AW.Data.EntityClasses.IndividualEntity) soh.Customer).Contact.FirstName.Contains("Albert") && soh.Customer.CustomerAddresses.Any(ca => ca.Address.City == "Perth")
						select soh;

		return FrmDataEditor.ShowInGrid(x);

	}

}