using System.Data.Common;

namespace MiniHttpServer.ORM.Execution;

/// <summary>Создаёт подключения к базе данных. Закрывает и освобождает подключение вызывающий код.</summary>
public interface IDbConnectionFactory
{
    DbConnection CreateConnection();
}
