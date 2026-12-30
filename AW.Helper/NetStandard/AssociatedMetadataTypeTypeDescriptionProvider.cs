#if !NETFRAMEWORK
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace AW.Helper
{
  /// <summary>
  ///   Passes everything to the provider of the same name in System.ComponentModel.DataAnnotations, which every .NET has but
  ///   .NET Standard 2.0 doesn't.
  /// </summary>
  internal sealed class AssociatedMetadataTypeTypeDescriptionProvider : TypeDescriptionProvider
  {
    private const string Namespace = "System.ComponentModel.DataAnnotations.";

    private static readonly Type ProviderType = typeof (DisplayAttribute).Assembly.GetType(Namespace + nameof(AssociatedMetadataTypeTypeDescriptionProvider), true);

    public AssociatedMetadataTypeTypeDescriptionProvider(Type type) : base(CreateProvider(type))
    {
    }

    private static TypeDescriptionProvider CreateProvider(Type type)
    {
      var metadataClassType = GetMetadataClassType(type);
      return (TypeDescriptionProvider) (metadataClassType == null
        ? Activator.CreateInstance(ProviderType, type)
        : Activator.CreateInstance(ProviderType, type, metadataClassType));
    }

    /// <summary>
    ///   Gets the buddy class. The attribute is found by its name, as a .NET Standard assembly has its own copy of it.
    /// </summary>
    internal static Type GetMetadataClassType(Type type)
    {
      var attribute = type.GetCustomAttributes(true).FirstOrDefault(a => a.GetType().FullName == Namespace + "MetadataTypeAttribute");
      return attribute?.GetType().GetProperty("MetadataClassType")?.GetValue(attribute) as Type;
    }
  }
}
#endif
