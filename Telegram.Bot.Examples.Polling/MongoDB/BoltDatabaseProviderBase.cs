using MongoDB.Driver;
using StandRiseServer.MongoDB.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StandRiseServer.MongoDB
{
    public abstract class BoltDatabaseProviderBase
    {
        public abstract BoltDatabaseType DatabaseType { get; }

        public Action ConnectedCallback;

        protected BoltDatabaseInfo _databaseInfo;

        protected MongoClient _client;

        protected List<string> _databaseNames;

        protected readonly Dictionary<string, List<string>> _databaseNameToCollectionNames = new Dictionary<string, List<string>>();

        public void Connect(BoltDatabaseInfo databaseInfo)
        {
            _databaseInfo = databaseInfo;
            Logger.Debug($"Connecting to database {databaseInfo.DatabaseName} ");

            _client = new MongoClient(databaseInfo.GetUri());
            
            ConnectAsync();
        }

        public void Disconnect()
        {
            Logger.Debug($"Disconnect from database: {_databaseInfo.DatabaseName} | {_databaseInfo.GetUri()}");
        }

        private async void ConnectAsync()
        {
            _databaseNames = await GetDatabaseNamesAsync();

            await FilterDatabaseNames(_databaseNames);

            _databaseNameToCollectionNames.Clear();

            foreach (var databaseName in _databaseNames)
            {
                var collectionNames = await Async(() => GetCollectionNames(databaseName), "Getting collections", null);
                await FilterCollectionNames(databaseName, collectionNames);
                _databaseNameToCollectionNames.Add(databaseName, collectionNames);
            }

            ConnectedCallback?.Invoke();
        }

        #region Getters

        public List<string> GetFilteredDatabaseNames() => _databaseNames;

        public List<string> GetFilteredCollectionNames(string databaseName) => _databaseNameToCollectionNames[databaseName];

        #endregion

        protected virtual async Task FilterDatabaseNames(List<string> databaseNames)
        { }

        protected virtual async Task FilterCollectionNames(string databaseName, List<string> collectionNames)
        { }

        public List<string> GetDatabaseNames()
        {
            var databases = _client.ListDatabaseNames();
            return databases.ToList();
        }

        public Task<List<string>> GetDatabaseNamesAsync()
        {
            return Async(GetDatabaseNames);
        }

        public List<string> GetCollectionNames(string databaseName)
        {
            var database = _client.GetDatabase(databaseName);
            var collections = database.ListCollectionNames();
            return collections.ToList();
        }

        public Task<List<string>> GetCollectionNamesAsync(string databaseName)
        {
            return Async(() => GetCollectionNames(databaseName));
        }

        public static async Task Async(Action action)
        {
            var task = Task.Factory.StartNew(action);
            await task;
        }

        public static async Task Async(Action action, string processName, string processDescription = null, int parentProcessId = -1)
        {

            await Async(action);
        }

        public static async Task<T> Async<T>(Func<T> func)
        {
            T value = default;
            var task = Task.Factory.StartNew(() =>
            {
                value = func.Invoke();
            });
            await task;

            return value;
        }

        public static async Task<T> Async<T>(Func<T> func, string processName, string processDescription = null, int parentProcessId = -1)
        {
            var value = await Async(func);

            return value;
        }
    }

}
