using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Test.Helpers
{
  /// <summary>
  ///   Runs code that shows a modal form and closes the form again, so that the test doesn't wait for a person.
  /// </summary>
  /// <remarks>
  ///   Linked into AW.LLBLGen.DataContextDriver.Tests, which is signed and so can't reference this unsigned assembly.
  /// </remarks>
  public static class ModalFormRunner
  {
    private const string MessageBoxClassName = "#32770";
    private const int MessageBoxTextID = 0xFFFF;
    private const uint WmClose = 0x10;

    /// <summary>
    ///   Shows a modal form, checks it and closes it.
    /// </summary>
    /// <param name="showModalForm">Code that shows the form and returns when it is closed.</param>
    /// <param name="whileShown">Checks to make, or changes to make, while the form is showing.</param>
    public static void ShowAndClose(Action showModalForm, Action<Form> whileShown = null)
    {
      Exception exceptionWhileShown = null;
      var formWasShown = false;
      var unexpectedMessages = new List<string>();
      // The modal loop of the form processes the timer messages, so this runs on the same thread while the form is showing.
      using (var timer = new Timer {Interval = 100})
      {
        timer.Tick += (sender, args) =>
        {
          timer.Stop();
          try
          {
            unexpectedMessages.AddRange(CloseMessageBoxes());
            var form = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Modal && f.Visible);
            if (form != null)
              try
              {
                if (!formWasShown && whileShown != null)
                  whileShown(form);
              }
              finally
              {
                formWasShown = true;
                form.Close();
              }
          }
          catch (Exception e)
          {
            // Windows Forms would show an exception thrown here in yet another dialog.
            exceptionWhileShown = exceptionWhileShown ?? e;
          }
          finally
          {
            timer.Start();
          }
        };
        timer.Start();
        showModalForm();
      }
      if (exceptionWhileShown != null)
        throw new AssertFailedException("Failed while the form was showing: " + exceptionWhileShown.Message, exceptionWhileShown);
      Assert.AreEqual(0, unexpectedMessages.Count, "Unexpected message boxes: " + string.Join("; ", unexpectedMessages));
      Assert.IsTrue(formWasShown, "No modal form was shown");
    }

    /// <summary>
    ///   Closes the message boxes of the current thread. They aren't forms, so Application.OpenForms doesn't have them.
    /// </summary>
    private static IEnumerable<string> CloseMessageBoxes()
    {
      var messages = new List<string>();
      EnumThreadWindows(GetCurrentThreadId(), (handle, parameter) =>
      {
        if (IsWindowVisible(handle) && GetText(handle, GetClassName) == MessageBoxClassName)
        {
          messages.Add(GetText(handle, GetWindowText) + ": " + GetText(GetDlgItem(handle, MessageBoxTextID), GetWindowText));
          PostMessage(handle, WmClose, IntPtr.Zero, IntPtr.Zero);
        }
        return true;
      }, IntPtr.Zero);
      return messages;
    }

    private static string GetText(IntPtr handle, Func<IntPtr, StringBuilder, int, int> getter)
    {
      var text = new StringBuilder(1024);
      getter(handle, text, text.Capacity);
      return text.ToString();
    }

    private delegate bool EnumWindowsCallback(IntPtr handle, IntPtr parameter);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool EnumThreadWindows(uint threadID, EnumWindowsCallback callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr handle, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDlgItem(IntPtr dialog, int itemID);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool PostMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
  }
}
