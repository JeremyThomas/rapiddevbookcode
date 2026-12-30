using System.Collections;
using System.Data;
using AW.Helper;
using AW.Helper.LLBL;
using LINQPad.Extensibility.DataContext;
using SD.LLBLGen.Pro.LinqSupportClasses;

namespace AW.LLBLGen.DataContextDriver.Static
{
  /// <summary>
  ///   Shows results in a grid. In a file of its own, as the LINQPad 8 and 9 driver compiles it too.
  /// </summary>
  public partial class LLBLGenStaticDriver
  {
    /// <summary>
    ///   Displays the object in grid.
    /// </summary>
    /// <param name="objectToDisplay"> The object to display. </param>
    /// <param name="options"> The options. </param>
    /// <remarks>
    ///   From http://llblgenlinqpad.codeplex.com
    /// </remarks>
    public override void DisplayObjectInGrid(object objectToDisplay, GridOptions options)
    {
      if (objectToDisplay != null)
        switch (_howToDisplayInGrid)
        {
          case DisplayInGrid.ExcludeEntityBaseProperties:
            var elementType = LinqUtils.DetermineSetElementType(objectToDisplay.GetType());
            options.MembersToExclude = MembersToExcludeCache.GetMembersToExclude(elementType, _membersToExclude);
            break;
          case DisplayInGrid.UseEditableGrid:
          case DisplayInGrid.UseEditableGridPaged:
            var toDisplay = objectToDisplay as IEnumerable;
            if (toDisplay == null)
            {
              var dataTable = objectToDisplay as DataTable;
              if (dataTable != null) toDisplay = dataTable.DefaultView;
            }
            if (toDisplay != null)
            {
              options.MembersToExclude = MembersToExcludeCache.GetMembersToExclude(MetaDataHelper.GetObjectTypeOrEnumerableItemType(objectToDisplay), _membersToExclude);
              CustomVisualizers.DisplayInGrid(toDisplay, _howToDisplayInGrid == DisplayInGrid.UseEditableGrid ? (ushort) 0 : LINQPad.CustomVisualizers.DefaultPageSize, options);
              return;
            }
            break;
        }
      base.DisplayObjectInGrid(objectToDisplay, options);
    }

    private DisplayInGrid _howToDisplayInGrid;
  }
}
