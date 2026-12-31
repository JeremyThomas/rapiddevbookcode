using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Xml;

namespace JesseJohnston
{
  /// <summary>
  ///   A value in a filter, to compare the values of a property with.
  /// </summary>
  /// <remarks>
  ///   The text of a date or time in a filter often has no fraction of a second, even if the value it was made from has one.
  ///   Without a fraction in the text, only the whole seconds are compared.
  /// </remarks>
  internal class FilterValue<T>
  {
    // 05:06:07.263, or PT5H6M7.263S. A dot alone isn't enough, as it can also separate days, months and hours.
    private static readonly Regex fraction = new Regex(@":\d{1,2}[.,]\d|\d[.,]\d+S$", RegexOptions.CultureInvariant);

    private readonly T value;
    private readonly bool wholeSeconds;

    public FilterValue(T value)
    {
      this.value = value;
    }

    public FilterValue(TypeConverter converter, string text)
    {
      var type = Nullable.GetUnderlyingType(typeof (T)) ?? typeof (T);

      if (type == typeof (TimeSpan) && text.TrimStart('-').StartsWith("P", StringComparison.Ordinal))
        value = (T) (object) ParseDuration(text);
      else
        value = (T) converter.ConvertFrom(text);

      wholeSeconds = (type == typeof (DateTime) || type == typeof (TimeSpan)) && !fraction.IsMatch(text);
    }

    /// <summary>
    ///   Compares this value with the value of a property.
    /// </summary>
    public int CompareTo(T other)
    {
      return Comparer<T>.Default.Compare(value, wholeSeconds ? RemoveFraction(other) : other);
    }

    /// <summary>
    ///   Parses a time such as PT5H6M7S, as a DataTable and ADGV write it. ADGV writes P for zero and P1DT for a day.
    /// </summary>
    private static TimeSpan ParseDuration(string text)
    {
      text = text.TrimEnd('T');
      return text == "P" ? TimeSpan.Zero : XmlConvert.ToTimeSpan(text);
    }

    private static T RemoveFraction(T other)
    {
      object result = other;
      if (result is DateTime)
      {
        var date = (DateTime) result;
        result = date.AddTicks(-(date.Ticks % TimeSpan.TicksPerSecond));
      }
      else if (result is TimeSpan)
      {
        var time = (TimeSpan) result;
        result = new TimeSpan(time.Ticks - time.Ticks % TimeSpan.TicksPerSecond);
      }

      return (T) result;
    }
  }
}
