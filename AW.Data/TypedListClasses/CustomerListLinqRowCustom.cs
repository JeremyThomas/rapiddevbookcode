using System.Linq;
using AW.Data.EntityClasses;
using AW.Data.TypedViewClasses;

namespace AW.Data.TypedListClasses
{
  public partial class CustomerListLinqRow
  {
    private bool Equals(IIndividualCustomer other)
    {
      return CustomerId == other.CustomerId;
    }

    public override bool Equals(object obj)
    {
      if (ReferenceEquals(null, obj)) return false;
      if (ReferenceEquals(this, obj)) return true;
      return obj.GetType() == GetType() && Equals((CustomerListLinqRow)obj);
    }

    public override int GetHashCode()
    {
      return CustomerId;
    }

    /// <remarks>
    /// Sets properties and has no constructor with parameters, as LLBLGen names the columns after the parameters.
    /// A filter on FirstName then fails for a parameter firstName when the database is case-sensitive.
    /// </remarks>
    public static IQueryable<CustomerListLinqRow> GetCustomerListQuery(IQueryable<IndividualEntity> individuals)
    {
      return from individual in individuals
        from customerAddress in individual.CustomerAddresses
        select new CustomerListLinqRow
        {
          AddressLine1 = customerAddress.Address.AddressLine1,
          AddressLine2 = customerAddress.Address.AddressLine2,
          City = customerAddress.Address.City,
          AddressType = customerAddress.AddressType.Name,
          Title = individual.Contact.Title,
          FirstName = individual.Contact.FirstName,
          MiddleName = individual.Contact.MiddleName,
          LastName = individual.Contact.LastName,
          Suffix = individual.Contact.Suffix,
          EmailAddress = individual.Contact.EmailAddress,
          EmailPromotion = individual.Contact.EmailPromotion,
          CountryRegionName = customerAddress.Address.StateProvince.CountryRegion.Name,
          StateProvinceName = customerAddress.Address.StateProvince.Name,
          CustomerId = individual.CustomerID,
          Phone = individual.Contact.Phone,
          Demographics = individual.Demographics,
          PostalCode = customerAddress.Address.PostalCode
        };
    }
  }
}