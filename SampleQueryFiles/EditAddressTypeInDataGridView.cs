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
    var addressTypes = from at in MetaSingletons.MetaData.AddressType
                       select at;

    return FrmDataEditor.ShowInGrid(addressTypes, new DataEditorLLBLSelfServicingPersister());
  }

}