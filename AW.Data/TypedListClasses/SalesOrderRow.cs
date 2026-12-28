///////////////////////////////////////////////////////////////
// This is generated code. 
//////////////////////////////////////////////////////////////
// Code is generated using LLBLGen Pro version: 5.1
// Code is generated on: 
// Code is generated using templates: SD.TemplateBindings.SharedTemplates
// Templates vendor: Solutions Design.
//////////////////////////////////////////////////////////////
using System;
using System.ComponentModel;

namespace AW.Data.TypedListClasses
{
	/// <summary>Class which represents a row in the typed list 'Sales.SalesOrder'.</summary>
	/// <remarks>This class is a result class for a query, which is produced with the method <see cref="AW.Data.Linq.LinqMetaData.GetSalesOrderTypedList"/>.
	/// Contains the following entity definition(s):
	/// Entity: Person.Address.  Aliassed as: billingAddress <br/>
	/// Entity: Sales.SalesOrderHeader. <br/>
	/// Entity: Person.Address.  Aliassed as: shipping <br/>
	/// Custom Properties: <br/>
	/// </remarks>
	[Serializable]
	public partial class SalesOrderRow : PocoBase
	{
		#region Extensibility Method Definitions
		partial void OnCreated();
		#endregion
		
		/// <summary>Initializes a new instance of the <see cref="SalesOrderRow"/> class.</summary>
		public SalesOrderRow()
		{
			OnCreated();
		}

		#region Class Property Declarations
		/// <summary>Gets or sets the BillingAddressLine1 field. Mapped onto 'billingAddress.AddressLine1'</summary>
		public System.String BillingAddressLine1 { get; set; }
		/// <summary>Gets or sets the BillToAddressID field. Mapped onto 'Sales.SalesOrderHeader.BillToAddressID'</summary>
		public System.Int32 BillToAddressID { get; set; }
		/// <summary>Gets or sets the Comment field. Mapped onto 'Sales.SalesOrderHeader.Comment'</summary>
		public System.String Comment { get; set; }
		/// <summary>Gets or sets the SalesOrderID field. Mapped onto 'Sales.SalesOrderHeader.SalesOrderID'</summary>
		public System.Int32 SalesOrderID { get; set; }
		/// <summary>Gets or sets the SalesOrderNumber field. Mapped onto 'Sales.SalesOrderHeader.SalesOrderNumber'</summary>
		public System.String SalesOrderNumber { get; set; }
		/// <summary>Gets or sets the ShippingAddressLine1 field. Mapped onto 'shipping.AddressLine1'</summary>
		public System.String ShippingAddressLine1 { get; set; }
		/// <summary>Gets or sets the ShipToAddressID field. Mapped onto 'Sales.SalesOrderHeader.ShipToAddressID'</summary>
		public System.Int32 ShipToAddressID { get; set; }
		#endregion
	}
}

