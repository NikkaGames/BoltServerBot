using StandRiseServer.MongoDB.Data;
using System;
using System.Collections.Generic;

namespace StandRiseServer.MongoDB
{
    public static class BoltDatabaseManager
    {
        private static readonly Dictionary<BoltDatabaseType, Type> DatabaseTypeToProviderType = new Dictionary<BoltDatabaseType, Type>(new BoltDatabaseTypeEqualityComparer());
        private static readonly Dictionary<BoltDatabaseInfo, BoltDatabaseProviderBase> DatabaseInfoToProvider = new Dictionary<BoltDatabaseInfo, BoltDatabaseProviderBase>(new BoltDatabaseInfoEqualityComparer());

        public static void Init()
        {
            InitProviders();
        }

        public static BoltDatabaseProviderBase Connect(BoltDatabaseInfo databaseInfo)
        {
            if (!DatabaseInfoToProvider.TryGetValue(databaseInfo, out var provider))
            {
                if (!DatabaseTypeToProviderType.TryGetValue(databaseInfo.DatabaseType, out var providerType))
                    throw new Exception($"BoltDatabaseProvider for type {databaseInfo.DatabaseType} is not implemented");

                provider = Activator.CreateInstance(providerType) as BoltDatabaseProviderBase;
                DatabaseInfoToProvider.Add(databaseInfo, provider);
            }

            if (provider != null)
            provider.Connect(databaseInfo);

            return provider;
        }

        public static void Disconnect(BoltDatabaseInfo databaseInfo)
        {
            if (!DatabaseInfoToProvider.TryGetValue(databaseInfo, out var provider))
                return;

            provider.Disconnect();
            DatabaseInfoToProvider.Remove(databaseInfo);
        }

        private static void InitProviders()
        {
            DatabaseTypeToProviderType.Clear();

            var types = ReflectionHelper.GetTypesDerivedFrom<BoltDatabaseProviderBase>();
            foreach (var providerType in types)
            {
                var provider = Activator.CreateInstance(providerType) as BoltDatabaseProviderBase;
                DatabaseTypeToProviderType.Add(provider.DatabaseType, providerType);
            }
        }
    }

}
