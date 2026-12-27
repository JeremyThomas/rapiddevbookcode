using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using AW.Helper;

namespace AW.Winforms.Helpers.Forms
{
  public sealed partial class FormDebuggerVisualizerInstaller : FrmPersistantLocation
  {
    private string _destinationFileNameAll;
    private string _destinationFileNameUser;
    private static readonly FileInfo SourceVisualizerFileInfo = new FileInfo(Application.ExecutablePath);
    private static readonly FileVersionInfo SourceVisualizerFileVersionInfo = FileVersionInfo.GetVersionInfo(Application.ExecutablePath);
    private static readonly string SourceFileName = Path.GetFileName(Application.ExecutablePath);
    private FileInfo _destinationVisualizerFileInfoAll;
    private FileInfo _destinationVisualizerFileInfoUser;
    private string _title;

    public FormDebuggerVisualizerInstaller()
    {
      InitializeComponent();
    }
    
    private FormDebuggerVisualizerInstaller(VisualStudioVersion visualStudioVersion, string productName, string title, string description, Action demoAction):this()
    {
      if (!productName.Contains("20"))
        productName += visualStudioVersion.EnumToString().Replace("VS", "");
      labelVersion.Text = string.Format("This is version {0} for {1}. Last modified: {2}",
        SourceVisualizerFileVersionInfo.ProductVersion,
        productName, SourceVisualizerFileInfo.LastWriteTime);

      linkLabelAll.Text = VisualStudioHelper.GetVisualStudioDebuggerVisualizersDir(visualStudioVersion);
      linkLabelAll.Links.Add(0, linkLabelAll.Text.Length, linkLabelAll.Text);
      linkLabelUser.Text = VisualStudioHelper.GetVisualStudioDebuggerVisualizersUserDir(visualStudioVersion);
      linkLabelUser.Links.Add(0, linkLabelUser.Text.Length, linkLabelUser.Text);
      _destinationFileNameAll = Path.Combine(linkLabelAll.Text, SourceFileName);
      try
      {
        _destinationFileNameUser = Path.Combine(linkLabelUser.Text, SourceFileName);
      }
      catch (ArgumentException)
      {
      }
      GetAllStatus();
      GetUserStatus();
      _title = title;
      Text = string.Format("{0} Installer", _title);
      linkLabelWebSite.Text = description;
      var indexOfHyperLink = linkLabelWebSite.Text.IndexOf("https", StringComparison.Ordinal);
      linkLabelWebSite.Links.Add(indexOfHyperLink, linkLabelWebSite.Text.Length,
        linkLabelWebSite.Text.Substring(indexOfHyperLink));
      buttonDemo.Enabled = demoAction != null;
      if (buttonDemo.Enabled)
        buttonDemo.Click += (o, i) =>
        {
          try
          {
            buttonDemo.Enabled = false;
            demoAction();
          }
          finally
          {
            buttonDemo.Enabled = true;
          }
        };
    }

    /// <exception cref="ArgumentOutOfRangeException">
    ///   <paramref /> is less than zero or greater than the length of this
    ///   instance.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref /> is null. </exception>
    /// <exception cref="NotSupportedException">
    ///   The current assembly is a dynamic assembly, represented by an
    ///   <see cref="T:System.Reflection.Emit.AssemblyBuilder" /> object.
    /// </exception>
    /// <exception cref="FileNotFoundException">The file specified cannot be found. </exception>
    /// <exception cref="IOException"><see cref="M:System.IO.FileSystemInfo.Refresh" /> cannot initialize the data. </exception>
    /// <exception cref="PlatformNotSupportedException">The current operating system is not Windows NT or later.</exception>
    public FormDebuggerVisualizerInstaller(Type dialogVisualizerServiceType, string title, string description, Action demoAction = null) : this(Assembly.GetAssembly(dialogVisualizerServiceType), title, description, demoAction)
    {
    }

    public FormDebuggerVisualizerInstaller(Assembly microsoftVisualStudioDebuggerVisualizersAssembly, string title, string description, Action demoAction)
      : this(VisualStudioHelper.GetVisualStudioVersion(microsoftVisualStudioDebuggerVisualizersAssembly),
        microsoftVisualStudioDebuggerVisualizersAssembly.GetProduct(), title, description, demoAction)
    {
    }

    private void FormDebuggerVisualizerInstaller_Shown(object sender, EventArgs e)
    {
      Task.Run(() => MetaDataHelper.LoadReferencedAssemblies("CSScriptLibrary", "Microsoft.Data.ConnectionUI", "System.Data.SqlLocalDb"));
      var titlebarHeight = Height - ClientSize.Height;
      Width = buttonRegistered.Width + linkLabelWebSite.Width + 20;
      Height = tableLayoutPanel.Height + linkLabelWebSite.Height + titlebarHeight;
      var minimumFormHeight = tableLayoutPanel.Height + titlebarHeight;
      tableLayoutPanel.MinimumSize = new Size(labelLocation.Bounds.Right, tableLayoutPanel.Height);
      MinimumSize = new Size(tableLayoutPanel.MinimumSize.Width, minimumFormHeight);
      MaximumSize = new Size(int.MaxValue, Height);
    }

    private void GetAllStatus()
    {
      _destinationVisualizerFileInfoAll = GetStatus(_destinationFileNameAll, labelStatusAll);
    }

    private void GetUserStatus()
    {
      _destinationVisualizerFileInfoUser = GetStatus(_destinationFileNameUser, labelStatusUser);
    }

    private static FileInfo GetStatus(string destinationFileName, Control statusLabel)
    {
      if (destinationFileName == null)
        return null;
      var visualizerFileInfoUser = new FileInfo(destinationFileName);
      if (visualizerFileInfoUser.Exists)
      {
        var fileVersionInfo = FileVersionInfo.GetVersionInfo(destinationFileName);
        statusLabel.Text = string.Format("Installed. Version:{0} Last modified: {1}", fileVersionInfo.ProductVersion, visualizerFileInfoUser.LastWriteTime);
      }
      return visualizerFileInfoUser;
    }

    private static FileInfo CopyVisualizer(FileInfo destinationVisualizerFileInfo, Control statusLabel)
    {
      VisualStudioHelper.CopyDebuggerVisualizer(GetFilesToInstall(), destinationVisualizerFileInfo.DirectoryName);
      return GetStatus(destinationVisualizerFileInfo.FullName, statusLabel);
    }

    /// <summary>
    ///   Gets this application and those of its dependencies that are in its directory.
    /// </summary>
    private static IEnumerable<string> GetFilesToInstall()
    {
      var baseDirectory = Path.GetDirectoryName(Application.ExecutablePath);
      var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location != "").Select(a => a.Location)
        .Where(l => string.Equals(Path.GetDirectoryName(l), baseDirectory, StringComparison.OrdinalIgnoreCase));
      // Isn't loaded by FormDebuggerVisualizerInstaller_Shown, but the query runner needs it
      var scriptLibrary = Path.Combine(baseDirectory, "CSScriptLibrary.dll");
      return loaded.Concat(new[] {scriptLibrary}.Where(File.Exists)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private void buttonInstallAllUsers_Click(object sender, EventArgs e)
    {
      try
      {
        _destinationVisualizerFileInfoAll = CopyVisualizer(_destinationVisualizerFileInfoAll, labelStatusAll);
      }
      catch (UnauthorizedAccessException ex)
      {
        labelStatusAll.Text = ex.Message;
      }
      catch (IOException ex)
      {
        labelStatusAll.Text = ex.Message;
      }
    }

    private void buttonInstallCurrentUser_Click(object sender, EventArgs e)
    {
      try
      {
        _destinationVisualizerFileInfoUser = CopyVisualizer(_destinationVisualizerFileInfoUser, labelStatusUser);
      }
      catch (IOException ex)
      {
        labelStatusUser.Text = ex.Message;
      }
    }

    private void linkLabelAll_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
      Process.Start(e.Link.LinkData.ToString());
    }

    private void buttonAbout_Click(object sender, EventArgs e)
    {
      AboutBox.ShowAboutBoxWithVersion(this, SourceVisualizerFileVersionInfo.ProductVersion, linkLabelWebSite.Links.OfType<LinkLabel.Link>().Select(l => l.LinkData));
    }


    private void buttonRegistered_Click(object sender, EventArgs e)
    {
      var debuggerVisualizerAttributes = Assembly.GetEntryAssembly().GetCustomAttributes(typeof(DebuggerVisualizerAttribute), false);
      var form = new FrmPersistantLocation
      {
        Icon = Icon,
        Text = string.Format("These are the {0} classes that the {1} is registered to display", debuggerVisualizerAttributes.Length, _title),
        Width = Width
      };
      var textBox = new TextBox
      {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        Text = debuggerVisualizerAttributes.OfType<DebuggerVisualizerAttribute>().Select(dv => dv.TargetTypeName).OrderBy(n => n).JoinAsString(Environment.NewLine)
      };
      form.Controls.Add(textBox);
      form.ShowDialog();
    }
  }
}