using System;
using System.Linq;
using AW.Helper.LLBL;
using Northwind.DAL.EntityClasses;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace Northwind.DAL.Linq
{
#if NETFRAMEWORK
  partial class LinqMetaData : INorthwindLinqMetaData, IContextAwareElement
#else
  partial class LinqMetaData : IContextAwareElement
#endif
  {
    static LinqMetaData()
    {
      CommonEntityBase.Initialize();
    }

    public static void Initialize()
    {
    }
  }

  public class NorthwindQueryableProvider : IAdapterQueryableProvider
  {

    public IQueryable<TEntity> GetQueryableForEntity<TEntity>(Func<DataAccessAdapterBase> dataAccessAdapterFactory) where TEntity : class
    {
      var linqMetaData = new LinqMetaData(dataAccessAdapterFactory());
      return linqMetaData.GetQueryableForEntity<TEntity>();
    }
  }
}