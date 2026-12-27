using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace JesseJohnston
{
  /// <summary>
  ///   Moves DataTables between the debuggee and the debugger as XML with an inline schema. Used by the debugger visualizers.
  /// </summary>
  /// <remarks>
  ///   Since VS 2022 17.11 visualizers cannot use the BinaryFormatter (FormatterPolicy.Legacy).
  ///   Only simple column types are sent; any other type is sent as a string. That way the debugger side never has to load
  ///   types from the program being debugged, and DataTable.ReadXml's restriction on the allowed column types is not hit.
  /// </remarks>
  /// <see cref="https://learn.microsoft.com/visualstudio/debugger/create-custom-visualizers-of-data" />
  public static class DataTableTransport
  {
    private static readonly HashSet<Type> TransportableTypes = new HashSet<Type>
    {
      typeof (bool), typeof (byte), typeof (sbyte), typeof (short), typeof (ushort), typeof (int), typeof (uint), typeof (long), typeof (ulong),
      typeof (float), typeof (double), typeof (decimal), typeof (DateTime), typeof (DateTimeOffset), typeof (TimeSpan), typeof (Guid),
      typeof (string), typeof (byte[])
    };

    /// <param name="source">The table to send.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="toText">Converts values that can't be sent as they are. Defaults to Convert.ToString.</param>
    public static void Write(DataTable source, Stream stream, Func<object, string> toText = null)
    {
      using (var table = ToTransportable(source, toText))
      using (var writer = CreateWriter(stream))
        table.WriteXml(writer, XmlWriteMode.WriteSchema);
    }

    /// <param name="source">Must come from <see cref="ToTransportable(IEnumerable{DataTable},Func{object,string})" />.</param>
    /// <param name="stream">The stream to write to.</param>
    internal static void Write(DataSet source, Stream stream)
    {
      using (var writer = CreateWriter(stream))
        source.WriteXml(writer, XmlWriteMode.WriteSchema);
    }

    private static XmlWriter CreateWriter(Stream stream)
    {
      // CheckCharacters is off so that control characters, which are legal in .NET strings, are written as character entities.
      return XmlWriter.Create(stream, new XmlWriterSettings {CheckCharacters = false, NewLineHandling = NewLineHandling.Entitize, CloseOutput = false});
    }

    private static XmlReader CreateReader(Stream stream)
    {
      stream.Position = 0;
      return XmlReader.Create(stream, new XmlReaderSettings {CheckCharacters = false});
    }

    /// <returns>The table, or null if the stream is empty, i.e. there was nothing to visualize.</returns>
    public static DataTable Read(Stream stream)
    {
      if (stream == null || stream.Length == 0)
        return null;
      var table = new DataTable();
      using (var reader = CreateReader(stream))
        table.ReadXml(reader);
      table.AcceptChanges();
      return table;
    }

    /// <returns>The tables, or null if the stream is empty, i.e. there was nothing to visualize.</returns>
    internal static DataSet ReadDataSet(Stream stream)
    {
      if (stream == null || stream.Length == 0)
        return null;
      var dataSet = new DataSet();
      using (var reader = CreateReader(stream))
        dataSet.ReadXml(reader, XmlReadMode.ReadSchema);
      dataSet.AcceptChanges();
      return dataSet;
    }

    internal static DataSet ToTransportable(IEnumerable<DataTable> tables, Func<object, string> toText = null)
    {
      var dataSet = new DataSet();
      foreach (var table in tables)
        dataSet.Tables.Add(ToTransportable(table, toText));
      return dataSet;
    }

    /// <summary>
    ///   Copies to a standalone table, without the relations, constraints and expressions of the source.
    /// </summary>
    private static DataTable ToTransportable(DataTable source, Func<object, string> toText)
    {
      toText = toText ?? Convert.ToString;
      // WriteXml requires a table name
      var result = new DataTable(string.IsNullOrEmpty(source.TableName) ? "Table" : source.TableName);
      foreach (DataColumn column in source.Columns)
      {
        var transportColumn = result.Columns.Add(column.ColumnName, TransportableTypes.Contains(column.DataType) ? column.DataType : typeof (string));
        if (transportColumn.DataType == typeof (DateTime))
          transportColumn.DateTimeMode = DataSetDateTime.Unspecified; // Otherwise times are adjusted for the time zone
      }

      result.BeginLoadData();
      foreach (var row in source.Rows.Cast<DataRow>().Where(r => r.RowState != DataRowState.Deleted))
        result.Rows.Add(result.Columns.Cast<DataColumn>().Select(c => ToTransportable(row[c.Ordinal], source.Columns[c.Ordinal].DataType, c.DataType, toText)).ToArray());
      result.EndLoadData();
      return result;
    }

    private static object ToTransportable(object value, Type sourceType, Type transportType, Func<object, string> toText)
    {
      if (value == null || value == DBNull.Value)
        return DBNull.Value;
      if (transportType != typeof (string))
        return value;
      if (sourceType.IsEnum)
        value = Enum.ToObject(sourceType, value); // DataTable stores enums as their underlying number
      return ReplaceUnpairedSurrogates(value as string ?? toText(value));
    }

    /// <summary>
    ///   Unpaired surrogates are legal in .NET strings but cannot be encoded, not even as XML character entities.
    /// </summary>
    private static string ReplaceUnpairedSurrogates(string value)
    {
      return value.Any(char.IsSurrogate) ? Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(value)) : value;
    }
  }
}
