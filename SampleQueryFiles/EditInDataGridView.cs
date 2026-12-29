//css_ref SD.LLBLGen.Pro.ORMSupportClasses.dll;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SD.LLBLGen.Pro.ORMSupportClasses;
using AW.Data;
using AW.Data.Linq;
using AW.Helper.LLBL;
using AW.Winforms.Helpers.DataEditor;

public class Script
{
  public static IEnumerable Query()
  {
    var contacts = from contact in MetaSingletons.MetaData.Contact
                   where contact.FirstName.Contains("Albert")
                   select contact;

    return FrmDataEditor.ShowInGrid(contacts, new DataEditorLLBLSelfServicingPersister(), 20);
  }

}