#pragma warning disable 1591	// Missing XML comment


using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Linq;
using NUnit.Framework;

namespace JesseJohnston.Tests
{
  /// <summary>
  ///   Tests the filters that the AdvancedDataGridView writes, of the copy in Lib and of the NuGet package.
  /// </summary>
  [TestFixture(false)]
  [TestFixture(true)]
  [SetCulture("en-NZ")]
  public class FilterTextTests
  {
    public class Row
    {
      public int Id { get; set; }
      public string Text { get; set; }
      public DateTime Date { get; set; }
      public DateTime? NullableDate { get; set; }
      public TimeSpan Time { get; set; }
      public TimeSpan? NullableTime { get; set; }
      public decimal Number { get; set; }
    }

    private static readonly DateTime date = new DateTime(2026, 3, 4, 5, 6, 7);
    private static readonly TimeSpan time = new TimeSpan(1, 2, 3);

    private static readonly Row[] rows =
    {
      new Row {Id = 1, Text = "Rock 'n roll", Date = date, NullableDate = date, Time = time, NullableTime = time, Number = 1.5m},
      new Row {Id = 2, Text = "rock", Date = date.AddMilliseconds(263), NullableDate = date.AddMilliseconds(263), Time = time.Add(TimeSpan.FromMilliseconds(500)), NullableTime = time, Number = 15},
      new Row {Id = 3, Text = "50% [off] *\"\\", Date = date.AddSeconds(1), NullableDate = date.AddSeconds(1), Time = TimeSpan.Zero, NullableTime = TimeSpan.Zero, Number = 3},
      new Row {Id = 4, Text = null, Date = date.Date, NullableDate = null, Time = TimeSpan.FromDays(1), NullableTime = null, Number = 4},
      new Row {Id = 5, Text = "", Date = date.AddDays(1), NullableDate = date.AddDays(1), Time = new TimeSpan(1, 2, 0, 0), NullableTime = time.Negate(), Number = 5},
      new Row {Id = 6, Text = "a.b (like) 50\r\noff", Date = date.AddYears(-1), NullableDate = date.AddYears(-1), Time = new TimeSpan(2, 0, 0), NullableTime = time, Number = 6},
      new Row {Id = 7, Text = "null", Date = date.AddYears(1), NullableDate = date.AddYears(1), Time = new TimeSpan(3, 0, 0), NullableTime = time, Number = 7}
    };

    private readonly bool generic;

    public FilterTextTests(bool generic)
    {
      this.generic = generic;
    }

    private string Filter(string filter)
    {
      var list = rows.ToList();
      IBindingListView view = generic ? new ObjectListView<Row>(list) : new ObjectListView(list);
      view.Filter = filter;
      return string.Join(" ", ((IEnumerable) view).Cast<object>().Select(r => ((Row) r).Id));
    }

    private static string FilterDataView(string filter)
    {
      var table = new DataTable {Locale = CultureInfo.CurrentCulture};
      var properties = typeof (Row).GetProperties();
      foreach (var property in properties)
        table.Columns.Add(property.Name, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType);
      foreach (var row in rows)
        table.Rows.Add(properties.Select(p => p.GetValue(row) ?? DBNull.Value).ToArray());
      return string.Join(" ", new DataView(table) {RowFilter = filter}.Cast<DataRowView>().Select(r => r["Id"]));
    }

    private static readonly string dateText = Convert.ToString(date, CultureInfo.GetCultureInfo("en-NZ"));

    /// <summary>
    ///   A filter with LIKE has to give the same rows as in a DataView, for which the grid writes it.
    /// </summary>
    [TestCase("[Text] LIKE 'ROCK'", "2")]
    [TestCase("[Text] LIKE 'rock%'", "1 2")]
    [TestCase("[Text] like '%roll'", "1")]
    [TestCase("[Text] LIKE '%off%'", "3 6")]
    [TestCase("[Text] LIKE '%''n%'", "1")]
    [TestCase("[Text] LIKE '%roll''%'", "")]
    [TestCase("[Text] LIKE '50[%] [[]off[]] [*][\"][\\]'", "3")]
    [TestCase("[Text] LIKE '%[%]%'", "3")]
    [TestCase("[Text] LIKE '%.b (%'", "6")]
    [TestCase("[Text] LIKE 'a_b%'", "")]
    [TestCase("[Text] LIKE 'null'", "7")]
    [TestCase("[Text] LIKE ''", "5")]
    [TestCase("[Text] LIKE '%'", "1 2 3 5 6 7")]
    [TestCase("[Text] NOT LIKE 'rock%'", "3 5 6 7")]
    [TestCase("([Text] NOT LIKE 'rock%' OR [Text] IS NULL)", "3 4 5 6 7")]
    [TestCase("([Text] IS NULL OR [Text] NOT LIKE '%o%')", "4 5 7")]
    [TestCase("([Text] LIKE '%off%') AND ([Number] > 3)", "6")]
    [TestCase("([Text] LIKE 'rock%') AND ([Text] NOT LIKE '%roll')", "2")]
    [TestCase("(Convert([Number], 'System.String') LIKE '%5')", "1 2 5")]
    [TestCase("(Convert([Date], 'System.String') LIKE '%{0}%')", "1 2")]
    [TestCase("(Convert([Date], 'System.String') NOT LIKE '%{0}%')", "3 4 5 6 7")]
    [TestCase("(Convert([NullableDate], 'System.String') LIKE '%{0}%')", "1 2")]
    [TestCase("(Convert([NullableDate], 'System.String') NOT LIKE '%{0}%')", "3 5 6 7")]
    [TestCase("((Convert([Time], 'System.String') LIKE '%PT1H2M3S%'))", "1")]
    [TestCase("((Convert([Time], 'System.String') NOT LIKE '%PT1H2M3S%'))", "2 3 4 5 6 7")]
    public void Like(string filter, string expected)
    {
      filter = string.Format(filter, dateText);
      Assert.AreEqual(expected, FilterDataView(filter), "DataView");
      Assert.AreEqual(expected, Filter(filter));
    }

    [TestCase("([Text] LIKE '%off%' AND (([Number] > 3)))", "6")]
    [TestCase("(([Number] >= 3 AND [Number] <= 4))", "3 4")]
    [TestCase("((([Text] IN ('rock', 'null'))))", "2 7")]
    public void Parentheses(string filter, string expected)
    {
      Like(filter, expected);
    }

    // Without a fraction in the text, a date with one is the same date.
    [TestCase("([Date] = '{0}')", "1 2")]
    [TestCase("([Date] <> '{0}')", "3 4 5 6 7")]
    [TestCase("(Convert([Date],System.String) IN ('{0}'))", "1 2")]
    [TestCase("([NullableDate] = '{0}')", "1 2")]
    [TestCase("(Convert([NullableDate],System.String) IN ('{0}'))", "1 2")]
    [TestCase("([NullableDate] IN ('{0}'))", "1 2")]
    [TestCase("([Date] > '{0}')", "3 5 7")]
    [TestCase("([Date] >= '{0}')", "1 2 3 5 7")]
    [TestCase("([Date] < '{0}')", "4 6")]
    [TestCase("([Date] <= '{0}')", "1 2 4 6")]
    [TestCase("([Date] >= '{0}' AND [Date] <= '{0}')", "1 2")]
    // With a fraction, even zero, it is exact.
    [TestCase("([Date] IN ('2026-03-04T05:06:07.0000000'))", "1")]
    [TestCase("([Date] IN ('2026-03-04T05:06:07.2630000'))", "2")]
    [TestCase("([NullableDate] = '2026-03-04T05:06:07.263')", "2")]
    public void Date(string filter, string expected)
    {
      Assert.AreEqual(expected, Filter(string.Format(filter, dateText)));
    }

    [Test, SetCulture("fi-FI")]
    public void DateWithDotsInTimeIsNoFraction()
    {
      Assert.AreEqual("1 2", Filter("(Convert([Date],System.String) IN ('" + Convert.ToString(date, CultureInfo.CurrentCulture) + "'))"));
    }

    [TestCase("(Convert([Time],System.String) IN ('PT1H2M3S'))", "1 2")]
    [TestCase("(Convert([Time],System.String) IN ('PT1H2M3S', 'PT2H'))", "1 2 6")]
    [TestCase("(Convert([Time],System.String) IN ('PT1H2M3.5S'))", "2")]
    [TestCase("(Convert([Time],System.String) IN ('P'))", "3")]
    [TestCase("(Convert([Time],System.String) IN ('P1DT'))", "4")]
    [TestCase("(Convert([Time],System.String) IN ('P1DT2H'))", "5")]
    [TestCase("(Convert([NullableTime],System.String) IN ('-PT1H2M3S'))", "5")]
    [TestCase("([Time] IN ('01:02:03'))", "1 2")]
    [TestCase("([Time] IN ('01:02:03.5000000'))", "2")]
    [TestCase("([Time] IN ('1.02:00:00'))", "5")]
    [TestCase("([Time] > '01:02:03')", "4 5 6 7")]
    public void Time(string filter, string expected)
    {
      Assert.AreEqual(expected, Filter(filter));
    }

    [TestCase("[Text] NOT")]
    [TestCase("[Text] NOT 'rock'")]
    [TestCase("[Text] NOT = 'rock'")]
    [TestCase("[Text] 'rock'")]
    [TestCase("[Text] LIKE")]
    [TestCase("LIKE 'rock'")]
    public void Invalid(string filter)
    {
      NUnit.Framework.Assert.Throws<ArgumentException>(() => Filter(filter));
    }

    // In quotes, or after an operator, a word is a value.
    [TestCase("Text = 'like'", RelationalOperator.Equal, "like")]
    [TestCase("Text = like", RelationalOperator.Equal, "like")]
    [TestCase("Text = not", RelationalOperator.Equal, "not")]
    [TestCase("Text = 'in'", RelationalOperator.Equal, "in")]
    [TestCase("Text = '('", RelationalOperator.Equal, "(")]
    [TestCase("Text = ''", RelationalOperator.Equal, "")]
    [TestCase("(Text = 'O''Reilly')", RelationalOperator.Equal, "O'Reilly")]
    [TestCase("Text = 'O''Reilly'", RelationalOperator.Equal, "O'Reilly")]
    [TestCase("Text = 'System.String'", RelationalOperator.Equal, "System.String")]
    [TestCase("Text IN ('and', 'like', 'in', '=')", RelationalOperator.In, "and,like,in,=")]
    [TestCase("Text LIKE 'like'", RelationalOperator.Like, "like")]
    [TestCase("Text not like 'x'", RelationalOperator.NotLike, "x")]
    public void Parse(string filter, object op, string value)
    {
      var node = FilterNode.Parse(filter);
      Assert.AreEqual("Text", node.Term.PropertyName);
      Assert.AreEqual(op, node.Term.Operator);
      Assert.AreEqual(value, node.Term.Value);
    }
  }
}
