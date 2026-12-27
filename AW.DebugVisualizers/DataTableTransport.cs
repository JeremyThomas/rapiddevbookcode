using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using AW.Helper;

namespace AW.DebugVisualizers
{
  /// <summary>
  ///   Moves a DataTable between the debuggee and the debugger as XML with an inline schema.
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

    public static void Write(DataTable source, Stream stream)
    {
      // CheckCharacters is off so that control characters, which are legal in .NET strings, are written as character entities.
      var settings = new XmlWriterSettings {CheckCharacters = false, NewLineHandling = NewLineHandling.Entitize, CloseOutput = false};
      using (var table = ToTransportable(source))
      using (var writer = XmlWriter.Create(stream, settings))
        table.WriteXml(writer, XmlWriteMode.WriteSchema);
    }

    /// <returns>The table, or null if the stream is empty, i.e. there was nothing to visualize.</returns>
    public static DataTable Read(Stream stream)
    {
      if (stream == null || stream.Length == 0)
        return null;
      stream.Position = 0;
      var table = new DataTable();
      using (var reader = XmlReader.Create(stream, new XmlReaderSettings {CheckCharacters = false}))
        table.ReadXml(reader);
      table.AcceptChanges();
      return table;
    }

    /// <summary>
    ///   Copies to a standalone table, without the relations, constraints and expressions of the source.
    /// </summary>
    private static DataTable ToTransportable(DataTable source)
    {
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
        result.Rows.Add(result.Columns.Cast<DataColumn>().Select(c => ToTransportable(row[c.Ordinal], source.Columns[c.Ordinal].DataType, c.DataType)).ToArray());
      result.EndLoadData();
      return result;
    }

    private static object ToTransportable(object value, Type sourceType, Type transportType)
    {
      if (value == null || value == DBNull.Value)
        return DBNull.Value;
      if (transportType != typeof (string))
        return value;
      if (sourceType.IsEnum)
        value = Enum.ToObject(sourceType, value); // DataTable stores enums as their underlying number
      return ReplaceUnpairedSurrogates(value as string ?? MetaDataHelper.ConvertToIdentifiableString(value));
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
