using System.ComponentModel;

namespace AW.LLBLGen.DataContextDriver.Static
{
  public enum LLBLConnectionType
  {
    Unknown,
    SelfServicing,
    Adapter,
    [Description("Adapter Factory")] AdapterFactory
  }
}