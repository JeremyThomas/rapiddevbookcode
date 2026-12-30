using System;
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using AW.Helper;
using AW.Helper.LLBL;
using Fasterflect;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.Winforms.Helpers.LLBL
{
  /// <summary>
  ///   The text and tool tips of entities and fields. In a file without Windows Forms, as the LINQPad 8 and 9 driver compiles it too.
  /// </summary>
  public static partial class LLBLWinformHelper
  {
    public static string CreateSubTypeSuffix(string entitytName)
    {
      return string.Format(" (Sub-type of '{0}')", entitytName);
    }

    public static string CreateTableToolTipText(IEntityCore entity, IFieldPersistenceInfo fieldPersistenceInfo)
    {
      var type = entity.GetType();
      var baseType = "";
      if (entity.LLBLGenProIsInHierarchyOfType != InheritanceHierarchyType.None)
        if (type.BaseType != null && !type.BaseType.IsAbstract)
          baseType = string.Format("Base Type: {0} in {1} hierarchy", type.BaseType.Name, entity.LLBLGenProIsInHierarchyOfType);
        else
          baseType = string.Format("Is the base class in a {0} hierarchy", entity.LLBLGenProIsInHierarchyOfType);
      var toolTipText = GeneralHelper.Join(Environment.NewLine, FormatTypeName(type, true), baseType,
        MetaDataHelper.GetDisplayNameAttributes(type).Select(da => da.DisplayName).Union(MetaDataHelper.GetDescriptionAttributes(type).Select(da => da.Description)).JoinAsString(),
        entity.CustomPropertiesOfType.Values.JoinAsString());
      if (fieldPersistenceInfo != null)
      {
        var dbInfo = string.Format("Table: {0}.{1}.{2}", fieldPersistenceInfo.SourceCatalogName, fieldPersistenceInfo.SourceSchemaName, fieldPersistenceInfo.SourceObjectName);
        toolTipText += Environment.NewLine + dbInfo;
      }
      return toolTipText.Trim();
    }

    private static string CreateDisplayNameDescriptionCustomPropertiesToolTipText(IEntityCore entity, MemberDescriptor propertyDescriptor)
    {
      if (propertyDescriptor != null)
      {
        var description = EntityHelper.GetFieldsCustomProperties(entity, propertyDescriptor.Name).JoinAsString();
        var toolTipText = CreateDisplayNameDescriptionToolTipText(propertyDescriptor, description);
        return toolTipText.Trim();
      }
      return "";
    }

    /// <summary>
    ///   There is no public way to set it. The field is "description" in .NET Framework and "_description" in .NET.
    /// </summary>
    private static readonly MemberSetter DelegateForMemberDescriptorDescription = typeof(MemberDescriptor).DelegateForSetFieldValue(
      typeof(MemberDescriptor).GetField("_description", BindingFlags.NonPublic | BindingFlags.Instance) == null ? "description" : "_description");

	  public static string CreateDisplayNameDescriptionToolTipText(MemberDescriptor propertyDescriptor, string description = null)
	  {
		  var displayName = string.Empty;
		  try
		  {
			  displayName = propertyDescriptor.DisplayName;
		  }
		  catch (Exception e)
		  {
			  e.TraceOut();
		  }

		  displayName = displayName == propertyDescriptor.Name ? "" : displayName;
		  var hasDescription = !string.IsNullOrWhiteSpace(description);
		  if (string.IsNullOrWhiteSpace(displayName) || hasDescription)
		  {
			  if (propertyDescriptor.Attributes[typeof(DisplayAttribute)] is DisplayAttribute displayAttribute)
			  {
				  displayName = displayAttribute.Name;
				  if (string.IsNullOrWhiteSpace(displayAttribute.Description) && !string.IsNullOrWhiteSpace(description))
					  displayAttribute.Description = description;
			  }
		  }

		  if (hasDescription)
			  DelegateForMemberDescriptorDescription.Invoke(propertyDescriptor, GeneralHelper.Join(Environment.NewLine, propertyDescriptor.Description, description));
		  var toolTipText = GeneralHelper.Join(Environment.NewLine, displayName, propertyDescriptor.Description);
		  return toolTipText;
	  }

    public static string CreateNavigatorToolTipText(IEntityCore entity, PropertyDescriptor navigatorProperty, string targetToolTipText)
    {
      var toolTipText = CreateDisplayNameDescriptionCustomPropertiesToolTipText(entity, navigatorProperty);

      if (typeof(IEnumerable).IsAssignableFrom(navigatorProperty.PropertyType))
      {
        var targetTipText = targetToolTipText;
        if (navigatorProperty.PropertyType.IsGenericType)
        {
          var elementType = MetaDataHelper.GetElementType(navigatorProperty.PropertyType);
          targetTipText = targetTipText.Replace(FormatTypeName(elementType, true), "").Trim();
        }
        return GeneralHelper.Join(Environment.NewLine, toolTipText, FormatTypeName(navigatorProperty.PropertyType, true), targetTipText);
      }
      IRelationCollection relationsForFieldOfType = entity.GetRelationsForFieldOfType(navigatorProperty.Name);
      foreach (IEntityRelation relation in relationsForFieldOfType)
      {
        var allFkEntityFieldCoreObjects = relation.GetAllFKEntityFieldCoreObjects();
        var plurilizer = allFkEntityFieldCoreObjects.Count == 1 ? "" : "s";
        toolTipText = GeneralHelper.Join(Environment.NewLine, toolTipText,
          string.Format("Foreign Key field{0}: {1}", plurilizer, allFkEntityFieldCoreObjects.Select(f => f.Name).JoinAsString()));
      }
      return targetToolTipText.Contains(toolTipText) ? targetToolTipText : GeneralHelper.Join(Environment.NewLine, toolTipText, targetToolTipText);
    }

    private static bool IsNonNormalPrecision(TypeCode typeCode, byte precision)
    {
      return !(precision == 10 && typeCode == TypeCode.Int32)
             && !(precision == 5 && typeCode == TypeCode.Int16)
             && !(precision == 24 && typeCode == TypeCode.Single)
             && !(precision == 3 && typeCode == TypeCode.Byte);
    }

    public static string CreateFieldText(IFieldInfo field)
    {
      var extra = GeneralHelper.Join(GeneralHelper.StringJoinSeparator, field.IsPrimaryKey
        ? "PK"
        : "", field.IsForeignKey
          ? "FK"
          : "", field.IsReadOnly ? "RO" : "");
      var typeName = FormatTypeName(field.DataType);
      var coreDataType = MetaDataHelper.GetCoreType(field.DataType);
      var typeCode = Type.GetTypeCode(coreDataType);
      if (!coreDataType.IsEnum && typeCode != TypeCode.Boolean)
        if (field.MaxLength > 0 && field.MaxLength < 1073741823)
          typeName += "{" + field.MaxLength + "}";
        else
        {
          var scalePrecision = string.Empty;
          if (field.Scale > 0)
            scalePrecision = GeneralHelper.Join(GeneralHelper.StringJoinSeparator, scalePrecision, field.Scale.ToString());
          var precision = field.Precision;
          if (precision > 0 && IsNonNormalPrecision(typeCode, precision))
            scalePrecision = GeneralHelper.Join(GeneralHelper.StringJoinSeparator, scalePrecision, precision.ToString());
          if (!string.IsNullOrEmpty(scalePrecision))
            typeName += "{" + scalePrecision + "}";
        }
      return GeneralHelper.Join(" - ", field.Name + " (" + typeName + ")", extra);
    }

    public static string CreateFieldToolTipText(IEntityCore entity, IFieldPersistenceInfo fieldPersistenceInfo, PropertyDescriptor propertyDescriptor, string fkNavigator)
    {
      var toolTipText = GeneralHelper.Join(Environment.NewLine, CreateDisplayNameDescriptionCustomPropertiesToolTipText(entity, propertyDescriptor), fkNavigator);
      if (propertyDescriptor == null)
        GeneralHelper.TraceOut(entity.LLBLGenProEntityName + " propertyDescriptor == null");
      else
      {
        var coreType = MetaDataHelper.GetCoreType(propertyDescriptor.PropertyType);
        if (coreType.IsEnum)
          toolTipText = GeneralHelper.Join(Environment.NewLine, toolTipText,
            string.Format("Enum values: {0}", Enum.GetNames(coreType).JoinAsString()));
      }
      if (fieldPersistenceInfo != null)
      {
        var sourceColumnIsNullable = fieldPersistenceInfo.SourceColumnIsNullable ? "" : " not ";
        var sizeAndPrecision = "";
        if (fieldPersistenceInfo.SourceColumnMaxLength < ushort.MaxValue && fieldPersistenceInfo.SourceColumnMaxLength > 0 || fieldPersistenceInfo.SourceColumnPrecision > 0)
          sizeAndPrecision = string.Format("({0})", fieldPersistenceInfo.SourceColumnMaxLength + fieldPersistenceInfo.SourceColumnPrecision);
        var dbInfo = string.Format("Column: {0} ({1}{2}, {3} null)", fieldPersistenceInfo.SourceColumnName, fieldPersistenceInfo.SourceColumnDbType,
          sizeAndPrecision, sourceColumnIsNullable);
        toolTipText += Environment.NewLine + GeneralHelper.Join(GeneralHelper.StringJoinSeparator, dbInfo, fieldPersistenceInfo.IdentityValueSequenceName);
      }
      return toolTipText.Trim();
    }

    /// <summary>
    ///   Delegete to override to customize formatting the type name. e.g by
    ///   LINQPad.Extensibility.DataContext.DataContextDriver.FormatTypeName
    /// </summary>
    public static event Func<Type, bool, string> GetFormatTypeName;

    private static string FormatTypeName(Type propertyType, bool includeNamespace = false)
    {
      return GetFormatTypeName == null ? (includeNamespace ? propertyType.ToString() : propertyType.FriendlyName()) : GetFormatTypeName(propertyType, includeNamespace);
    }
  }
}