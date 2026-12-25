using System.Data;

namespace Rum.DAL.Common
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}