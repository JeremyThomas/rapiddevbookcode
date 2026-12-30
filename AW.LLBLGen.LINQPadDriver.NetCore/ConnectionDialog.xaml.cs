using System;
using System.IO;
using System.Windows;
using LINQPad.Extensibility.DataContext;
using Microsoft.Win32;

namespace AW.LLBLGen.DataContextDriver.Static
{
  /// <summary>
  ///   Adds or changes a connection. It only uses WPF, as LINQPad on macOS can't show anything else.
  /// </summary>
  public partial class ConnectionDialog : Window
  {
    private const string AssemblyFilter = "Assemblies (*.dll)|*.dll|All files (*.*)|*.*";

    internal ConnectionViewModel ViewModel { get; }

    public ConnectionDialog(IConnectionInfo cxInfo, bool isNewConnection)
    {
      ViewModel = new ConnectionViewModel(cxInfo, isNewConnection);
      DataContext = ViewModel;
      InitializeComponent();
      MaxHeight = SystemParameters.WorkArea.Height;
    }

    private void BrowseModel(object sender, RoutedEventArgs e)
    {
      Browse("Choose the assembly with the entities", AssemblyFilter, ViewModel.ModelPath, path => ViewModel.ModelPath = path);
    }

    private void BrowseAdapter(object sender, RoutedEventArgs e)
    {
      // Often in the same folder as the model
      var current = string.IsNullOrEmpty(ViewModel.AdapterPath) ? ViewModel.ModelPath : ViewModel.AdapterPath;
      Browse(ViewModel.UsesFactory ? "Choose the assembly with the factory method" : "Choose the assembly with the adapter", AssemblyFilter, current, path => ViewModel.AdapterPath = path);
    }

    private void BrowseConfig(object sender, RoutedEventArgs e)
    {
      Browse("Choose the application's config file", "Config files (*.config;*.json)|*.config;*.json|All files (*.*)|*.*", ViewModel.ConfigPath, path => ViewModel.ConfigPath = path);
    }

    private void Browse(string title, string filter, string currentPath, Action<string> choose)
    {
      var dialog = new OpenFileDialog {Title = title, Filter = filter};
      if (File.Exists(currentPath))
        dialog.InitialDirectory = Path.GetDirectoryName(Path.GetFullPath(currentPath));
      if (dialog.ShowDialog(this) == true)
        choose(dialog.FileName);
    }

    private void Accept(object sender, RoutedEventArgs e)
    {
      if (ViewModel.Validate())
        DialogResult = true;
    }
  }
}
