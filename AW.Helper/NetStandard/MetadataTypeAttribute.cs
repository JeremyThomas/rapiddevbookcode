#if !NETFRAMEWORK
// ReSharper disable once CheckNamespace
namespace System.ComponentModel.DataAnnotations
{
  /// <summary>
  ///   For the .NET Standard build of the models, which compile this file too. .NET has this attribute but .NET Standard 2.0
  ///   doesn't. It is internal so that it isn't ambiguous in a project for .NET. Only MetaDataHelper finds it, not .NET itself.
  /// </summary>
  [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
  internal sealed class MetadataTypeAttribute : Attribute
  {
    public MetadataTypeAttribute(Type metadataClassType)
    {
      MetadataClassType = metadataClassType;
    }

    public Type MetadataClassType { get; }
  }
}
#endif
