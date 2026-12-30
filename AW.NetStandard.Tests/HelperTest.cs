using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Forms;
using System.Xml.Linq;
using AW.Data.CollectionClasses;
using AW.Data.EntityClasses;
using AW.Helper;
using AW.Helper.LLBL;
using AW.Helper.TypeConverters;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.HelperClasses;
using NorthwindEntities = Northwind.DAL.EntityClasses;

namespace AW.NetStandard.Tests
{
  /// <summary>
  ///   Tests of the parts of the helpers that are different in the .NET Standard build.
  /// </summary>
  [TestClass, TestCategory("No database")]
  public class HelperTest
  {
    [TestMethod]
    [DataRow(typeof (MetaDataHelper))]
    [DataRow(typeof (EntityHelper))]
    [DataRow(typeof (AddressEntity))]
    [DataRow(typeof (NorthwindEntities.CustomerEntity))]
    [DataRow(typeof (Northwind.DAL.SqlServer.DataAccessAdapter))]
    public void TheNetStandardBuildIsUsed(Type type)
    {
      var targetFramework = (TargetFrameworkAttribute) Attribute.GetCustomAttribute(type.Assembly, typeof (TargetFrameworkAttribute));
      Assert.AreEqual(".NETStandard,Version=v2.0", targetFramework.FrameworkName);
    }

    private static IEnumerable<object[]> Lists
    {
      get
      {
        var table = new DataTable {Columns = {{"Id", typeof (int)}, {"Name", typeof (string)}}};
        table.Rows.Add(1, "One");
        return new object[]
        {
          "text", 5, new AddressEntity(),
          new[] {1, 2}, new object[] {1, "two"}, new object[0], new List<string>(), new List<string> {"a"}, new ArrayList(), new ArrayList {1.5},
          new Collection<DateTime>(), new BindingList<AddressEntity>(), new Dictionary<int, string> {{1, "a"}}, new Hashtable(), new HashSet<int> {1},
          new System.Dynamic.ExpandoObject(), new ArraySegment<int>(new[] {1}),
          new StringCollection(), new NameValueCollection(), new Queue<int>(new[] {1}),
          Enumerable.Range(0, 3), Enumerable.Range(0, 3).Where(i => i > 0), Iterator(), new[] {1, 2}.AsQueryable(),
          table, table.DefaultView, new DataSet {Tables = {table.Copy()}}, new BindingSource {DataSource = new List<Version>()},
          new XElement("a", new XElement("b")), new AddressCollection(), new EntityCollection<NorthwindEntities.CustomerEntity>(),
          new EntityCollection<NorthwindEntities.CustomerEntity>().DefaultView, new TwoIndexers(),
          typeof (int), typeof (int[]), typeof (List<Version>), typeof (IList<Version>), typeof (IEnumerable<Version>), typeof (DataTable), typeof (DataView),
          typeof (AddressEntity), typeof (AddressCollection), typeof (EntityCollection<NorthwindEntities.CustomerEntity>),
          typeof (NorthwindEntities.CategoryEntity), typeof (TwoIndexers), typeof (XElement)
        }.Select(list => new[] {list});
      }
    }

    [TestMethod, DynamicData(nameof(Lists))]
    public void GetListItemTypeIsTheSameAsInWindowsForms(object list)
    {
      Assert.AreEqual(ListBindingHelper.GetListItemType(list), MetaDataHelper.GetListItemType(list));
    }

    [TestMethod]
    public void GetListItemTypeOfNullIsTheSameAsInWindowsForms()
    {
      Assert.AreEqual(ListBindingHelper.GetListItemType(null), MetaDataHelper.GetListItemType(null));
    }

    [TestMethod, DynamicData(nameof(Lists))]
    public void GetPropertiesToDisplayIsTheSameAsInWindowsForms(object list)
    {
      var type = list as Type ?? list.GetType();
      var imageConverter = TypeDescriptor.GetConverter(typeof (System.Drawing.Image));
      var expected = ListBindingHelper.GetListItemProperties(type).Cast<PropertyDescriptor>()
        .Where(property => !typeof (IList).IsAssignableFrom(property.PropertyType) || imageConverter.CanConvertFrom(property.PropertyType))
        .Select(property => property.Name).ToList();
      CollectionAssert.AreEqual(expected, MetaDataHelper.GetPropertiesToDisplay(type).Select(property => property.Name).ToList());
    }

    [TestMethod]
    public void PicturesAreDisplayedButOtherListsAreNot()
    {
      var properties = MetaDataHelper.GetPropertiesToDisplay(typeof (NorthwindEntities.CategoryEntity)).Select(property => property.Name).ToList();
      CollectionAssert.Contains(properties, nameof(NorthwindEntities.CategoryEntity.Picture));
      CollectionAssert.DoesNotContain(properties, nameof(NorthwindEntities.CategoryEntity.Products));
    }

    [TestMethod]
    public void MetadataTypesAreFolded()
    {
      _ = new SalesOrderHeaderEntity();
      Assert.AreEqual(SalesOrderHeaderEntity.PurchaseOrderNumberDescription, GetProperty(typeof (SalesOrderHeaderEntity), "PurchaseOrderNumber").Description);
      _ = new NorthwindEntities.OrderDetailEntity();
      var quantity = GetProperty(typeof (NorthwindEntities.OrderDetailEntity), "Quantity");
      Assert.AreEqual(Northwind.DAL.EntityClasses.StringConstants.QuantityDescription, quantity.Description);
      Assert.AreEqual(1, quantity.Attributes.OfType<DisplayNameAttribute>().Count());
    }

    private static PropertyDescriptor GetProperty(Type type, string name)
    {
      return MetaDataHelper.GetPropertyDescriptors(type).Single(property => property.Name == name);
    }

    [TestMethod]
    [DataRow(typeof (DayOfWeek))]
    [DataRow(typeof (DayOfWeek?))]
    public void HumanizedEnumConverterAcceptsNullableEnums(Type type)
    {
      var converter = new HumanizedEnumConverter(type);
      Assert.AreEqual("Monday", converter.ConvertToString(DayOfWeek.Monday));
      Assert.AreEqual(DayOfWeek.Monday, converter.ConvertFromString("Monday"));
    }

    [TestMethod]
    public void DbProviderFactoryIsRegisteredAndFound()
    {
      const string name = "AW.NetStandard.Tests";
      Assert.IsNull(DataHelper.GetFactoryIfExists(name));
      Assert.AreSame(SqlClientFactory.Instance, DataHelper.RegisterDbProviderFactory("Test", name, "Test", typeof (SqlClientFactory).AssemblyQualifiedName));
      Assert.AreSame(SqlClientFactory.Instance, DataHelper.GetFactoryIfExists(name));
      Assert.IsFalse(ProfilerHelper.DbProviderFactoryIsWrappedByOrmProfiler(name));
    }

    [TestMethod]
    public void OleDbConnectionStringIsConverted()
    {
      var builder = DataHelper.CreateConnectionStringBuilder("Provider=SQLOLEDB;Data Source=server;Initial Catalog=Northwind;Integrated Security=SSPI");
      Assert.AreEqual("server", ((SqlConnectionStringBuilder) builder).DataSource);
    }

    [TestMethod]
    public void UserSettingsCanBeSet()
    {
      CSharpSerializer.SetPropertiesToExcludeIfEmpty("Fields");
      Assert.AreEqual("Fields", AW.Helper.Properties.Settings.Default.PropertiesToExclude);
      Assert.IsNotNull(GeneralHelper.GetExeConfiguration());
    }

    private static IEnumerable<int> Iterator()
    {
      yield return 1;
    }

    private sealed class TwoIndexers : ArrayList
    {
      public new string this[int index] => "";
      public int this[string name] => 0;
    }
  }
}
