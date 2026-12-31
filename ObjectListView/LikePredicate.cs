using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace JesseJohnston
{
  /// <summary>
  ///   Compares the text of a property with the pattern of a LIKE or NOT LIKE.
  /// </summary>
  /// <remarks>
  ///   Does the same as the expression of a <see cref="System.Data.DataColumn" />: % and * match any text, a character between
  ///   brackets is that character, case makes no difference, and null matches neither LIKE nor NOT LIKE.
  /// </remarks>
  internal class LikePredicate
  {
    private readonly PropertyDescriptor property;
    private readonly Regex pattern;
    private readonly bool negated;

    public LikePredicate(PropertyDescriptor property, string pattern, RelationalOperator op)
    {
      if (property == null)
        throw new ArgumentNullException("property");
      if (pattern == null)
        throw new ArgumentNullException("pattern");
      if (op != RelationalOperator.Like && op != RelationalOperator.NotLike)
        throw new ArgumentException("op");

      this.property = property;
      this.pattern = CreateRegex(pattern);
      negated = op == RelationalOperator.NotLike;
    }

    public bool Matches(object item)
    {
      if (item == null)
        throw new ArgumentNullException("item");
      if (!property.ComponentType.IsInstanceOfType(item))
        throw new ArgumentException("item");

      try
      {
        var text = GetText(property.GetValue(item));
        return text != null && pattern.IsMatch(text) != negated;
      }
      catch (TargetException)
      {
        // An intermediate property is null, so the leaf property value in the path is inaccessible.
        // Just exclude this list item from the matches.
        if (property is PropertyPathDescriptor)
          return false;
        throw;
      }
    }

    /// <summary>
    ///   Gets the text that Convert(value, 'System.String') gives in the expression of a DataColumn.
    /// </summary>
    private static string GetText(object value)
    {
      if (value == null)
        return null;
      return value is TimeSpan ? XmlConvert.ToString((TimeSpan) value) : Convert.ToString(value, CultureInfo.CurrentCulture);
    }

    private static Regex CreateRegex(string like)
    {
      var regex = new StringBuilder(@"\A");
      for (var i = 0; i < like.Length; i++)
      {
        var c = like[i];
        if (c == '%' || c == '*')
          regex.Append(".*");
        else if (c == '[' && i + 2 < like.Length && like[i + 2] == ']')
        {
          regex.Append(Regex.Escape(like[i + 1].ToString()));
          i += 2;
        }
        else
          regex.Append(Regex.Escape(c.ToString()));
      }

      return new Regex(regex.Append(@"\z").ToString(), RegexOptions.IgnoreCase | RegexOptions.Singleline);
    }
  }
}
