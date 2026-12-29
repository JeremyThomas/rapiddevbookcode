//css_ref SD.LLBLGen.Pro.ORMSupportClasses.dll;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SD.LLBLGen.Pro.ORMSupportClasses;
using AW.Data;
using AW.Data.Linq;
using AW.Helper.LLBL;
using AW.Winforms.Helpers.LLBL;

public class Script
{
  public static IEnumerable Query()
  {
    AW.Winforms.Helpers.EntityViewer.FrmEntityViewer.LaunchAsChildForm(MetaSingletons.MetaData, new DataEditorLLBLSelfServicingPersister());
    return null;
  }

}