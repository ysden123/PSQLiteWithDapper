using Microsoft.Data.Sqlite;
using Serilog;

namespace PSQLiteWithDapper.Service
{
    internal sealed class ConnectionService
    {
        private readonly ILogger log;
        private static readonly Lock _lock = new();
        private static ConnectionService? _instance;

        public SqliteConnection Connection { get; private set; } = null!;

        private ConnectionService(string connectionString, ILogger logger)
        {
            log = logger.ForContext<ConnectionService>();
            try
            {
                Connection = new SqliteConnection(connectionString);
                Connection.OpenAsync().GetAwaiter().GetResult();
                log.Information($"Initialized with parameter: {connectionString}");
            }
            catch (Exception ex)
            {
                log.Error(ex, "Failed to initialize ConnectionService");
                throw;
            }
        }

        public static void Initialize(string connectionString, ILogger logger)
        {
            lock (_lock)
            {
                _instance ??= new ConnectionService(connectionString, logger);
            }
        }

        public static ConnectionService Instance
        {
            get
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        throw new InvalidOperationException("ConnectionService is not initialized. Call Initialize() first.");
                    }
                    return _instance;
                }
            }
        }

        public void CloseConnection()
        {
            lock (_lock)
            {
                if (Connection != null)
                {
                    SqliteConnection.ClearAllPools();
                    Connection.Close();
                    Connection.Dispose();
                    log.Information("Connection closed.");
                }
            }
        }
    }
}
