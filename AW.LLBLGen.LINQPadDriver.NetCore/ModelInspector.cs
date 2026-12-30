using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Windows;

namespace AW.LLBLGen.DataContextDriver
{
  /// <summary>
  ///   Finds the types of a model that a connection needs, without locking its files.
  /// </summary>
  /// <remarks>
  ///   Compares LLBLGen's types by name, as the model has its own copy of the runtime, which can be newer than the driver's.
  /// </remarks>
  internal sealed class ModelInspector : IDisposable
  {
    public const string RuntimeName = "SD.LLBLGen.Pro.ORMSupportClasses";

    private const string LinqMetaDataTypeName = "SD.LLBLGen.Pro.LinqSupportClasses.ILinqMetaData";
    private const string ElementCreatorTypeName = RuntimeName + ".IElementCreatorCore";
    private const string SelfServicingEntityTypeName = RuntimeName + ".EntityBase";
    private const string AdapterTypeName = RuntimeName + ".IDataAccessAdapter";
    private const string FunctionMappingStoreTypeName = RuntimeName + ".FunctionMappingStore";
    private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>
    ///   The first runtime with a PrefetchExtensions class of its own.
    /// </summary>
    private static readonly Version OwnPrefetchExtensionsVersion = new Version(5, 7);

    private readonly ModelLoadContext _loadContext;
    private readonly Assembly _assembly;
    private readonly string _folder;

    public ModelInspector(string assemblyPath)
    {
      _folder = Path.GetDirectoryName(Path.GetFullPath(assemblyPath));
      _loadContext = new ModelLoadContext(_folder);
      _assembly = _loadContext.LoadWithoutLock(Path.GetFullPath(assemblyPath));
    }

    public void Dispose()
    {
      _loadContext.Unload();
    }

    /// <summary>
    ///   Gets the implementations of ILinqMetaData, or those of IElementCreatorCore if there are none.
    /// </summary>
    /// <exception cref="ModelException">There are none, with the likely reason.</exception>
    public string[] GetQueryableTypes()
    {
      if (IsForNetFramework())
        throw new ModelException($"{_folder} has the .NET Framework build of LLBLGen, which LINQPad can't use on .NET. " +
                                 "Choose the model in the output folder of a .NET application or test project instead.");
      var types = GetTypes(out var loadErrors);
      var queryableTypes = NamesOf(types.Where(t => Implements(t, LinqMetaDataTypeName)));
      if (queryableTypes.Length == 0)
        queryableTypes = NamesOf(types.Where(t => Implements(t, ElementCreatorTypeName)));
      if (queryableTypes.Length == 0)
        throw new ModelException(DescribeWhyEmpty("No public class in this assembly implements ILinqMetaData or IElementCreatorCore.", loadErrors));
      return queryableTypes;
    }

    public bool IsAdapterModel()
    {
      return !GetTypes(out _).Any(t => HasBaseType(t, SelfServicingEntityTypeName));
    }

    public string[] GetAdapterTypes()
    {
      var adapterTypes = NamesOf(GetTypes(out var loadErrors).Where(t => Implements(t, AdapterTypeName)));
      if (adapterTypes.Length == 0)
        throw new ModelException(DescribeWhyEmpty("No public class in this assembly implements IDataAccessAdapter.", loadErrors));
      return adapterTypes;
    }

    /// <summary>
    ///   Gets the types with a static method that makes an adapter from a connection string.
    /// </summary>
    public string[] GetFactoryTypes()
    {
      var factoryTypes = AllTypes(out var loadErrors).Where(t => GetFactoryMethods(t).Any()).Select(t => t.FullName).OrderBy(name => name).ToArray();
      if (factoryTypes.Length == 0)
        throw new ModelException(DescribeWhyEmpty("No class in this assembly has a static method with a string parameter that returns an adapter.", loadErrors));
      return factoryTypes;
    }

    public string[] GetFactoryMethods(string factoryTypeName)
    {
      return GetFactoryMethods(_assembly.GetType(factoryTypeName, true)).ToArray();
    }

    /// <summary>
    ///   Gets the static member of the adapter with its custom function mappings, or null.
    /// </summary>
    public string GetFunctionMappingStoreMember(string adapterTypeName)
    {
      var adapterType = _assembly.GetType(adapterTypeName, true);
      const BindingFlags declared = AnyStatic | BindingFlags.DeclaredOnly;
      return adapterType.GetProperties(declared).Where(p => p.PropertyType.FullName == FunctionMappingStoreTypeName).Cast<MemberInfo>()
        .Concat(adapterType.GetMethods(declared).Where(m => !m.IsSpecialName && m.GetParameters().Length == 0 && m.ReturnType.FullName == FunctionMappingStoreTypeName))
        // A property's own field has a name that C# can't use
        .Concat(adapterType.GetFields(declared).Where(f => !f.Name.StartsWith('<') && f.FieldType.FullName == FunctionMappingStoreTypeName))
        .Select(m => m.Name).FirstOrDefault();
    }

    /// <summary>
    ///   If the model's runtime has a PrefetchExtensions class with the same name as the one in AW.Helper.LLBL.
    ///   Calls to With are ambiguous if a query can see both.
    /// </summary>
    public static bool HasOwnPrefetchExtensions(string modelPath)
    {
      var runtimePath = string.IsNullOrEmpty(modelPath) ? null : Path.Combine(Path.GetDirectoryName(modelPath), RuntimeName + ".dll");
      return File.Exists(runtimePath) && AssemblyName.GetAssemblyName(runtimePath).Version >= OwnPrefetchExtensionsVersion;
    }

    private bool IsForNetFramework()
    {
      var runtimePath = Path.Combine(_folder, RuntimeName + ".dll");
      return File.Exists(runtimePath) && _loadContext.LoadFromAssemblyName(new AssemblyName(RuntimeName)).GetReferencedAssemblies().Any(name => name.Name == "mscorlib");
    }

    private static IEnumerable<string> GetFactoryMethods(Type type)
    {
      return from method in type.GetMethods(AnyStatic)
        let parameters = method.GetParameters()
        where parameters.Length == 1 && parameters[0].ParameterType == typeof (string)
                                     && (method.ReturnType.FullName == AdapterTypeName || Implements(method.ReturnType, AdapterTypeName))
        select method.Name;
    }

    private static string[] NamesOf(IEnumerable<Type> types)
    {
      return types.Select(t => t.FullName).OrderBy(name => name).ToArray();
    }

    private IReadOnlyCollection<Type> GetTypes(out Exception[] loadErrors)
    {
      return AllTypes(out loadErrors).Where(t => t.IsVisible && t.IsClass && !t.IsAbstract).ToList();
    }

    /// <summary>
    ///   Gets the types that can be loaded, as the ones that can't may not matter.
    /// </summary>
    private IEnumerable<Type> AllTypes(out Exception[] loadErrors)
    {
      loadErrors = Array.Empty<Exception>();
      try
      {
        return _assembly.GetTypes();
      }
      catch (ReflectionTypeLoadException e)
      {
        loadErrors = e.LoaderExceptions;
        return e.Types.Where(t => t != null);
      }
    }

    private string DescribeWhyEmpty(string message, Exception[] loadErrors)
    {
      if (loadErrors.Length == 0)
        return message;
      if (!File.Exists(Path.Combine(_folder, RuntimeName + ".dll")))
        return $"The LLBLGen runtime, {RuntimeName}.dll, is not in {_folder}. The output folder of a class library often doesn't have " +
               "the packages it uses. Choose the assembly in the output folder of an application or test project that uses it instead.";
      return string.Join(Environment.NewLine, loadErrors.Select(e => e.Message).Distinct());
    }

    private static bool Implements(Type type, string interfaceName)
    {
      return type.GetInterfaces().Any(i => i.FullName == interfaceName);
    }

    private static bool HasBaseType(Type type, string baseTypeName)
    {
      for (var baseType = type.BaseType; baseType != null; baseType = baseType.BaseType)
        if (baseType.FullName == baseTypeName)
          return true;
      return false;
    }

    /// <summary>
    ///   Loads the DLLs of a folder from memory, whatever version the model asks for.
    /// </summary>
    private class ModelLoadContext : AssemblyLoadContext
    {
      private static readonly string[] FrameworkFolders =
        new[] {typeof (object), typeof (Window)}.Select(t => Path.GetDirectoryName(t.Assembly.Location)).ToArray();

      private readonly string _folder;

      public ModelLoadContext(string folder) : base("Inspect " + folder, true)
      {
        _folder = folder;
      }

      public Assembly LoadWithoutLock(string path)
      {
        using (var stream = new MemoryStream(File.ReadAllBytes(path)))
          return LoadFromStream(stream);
      }

      protected override Assembly Load(AssemblyName assemblyName)
      {
        var fileName = assemblyName.Name + ".dll";
        if (FrameworkFolders.Any(folder => File.Exists(Path.Combine(folder, fileName))))
          return null;
        var path = Path.Combine(_folder, fileName);
        // Not null if it is missing, as the driver's copy would then hide that
        return File.Exists(path) ? LoadWithoutLock(path) : throw new FileNotFoundException($"{fileName} is not in {_folder}.", fileName);
      }
    }
  }

  /// <summary>
  ///   What is wrong with an assembly that the user chose.
  /// </summary>
  internal class ModelException : Exception
  {
    public ModelException(string message) : base(message)
    {
    }
  }
}
