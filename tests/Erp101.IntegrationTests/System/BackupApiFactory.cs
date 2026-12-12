using Erp101.IntegrationTests.Infrastructure;

namespace Erp101.IntegrationTests.Backups;

/// <summary>
/// Spec 20: a host of its own (its own PostgreSQL, Redis and object store), because a restore replaces the whole database and files and puts
/// the system into maintenance: it must not share them with the other tests. Its database is built by the migrations, as in production, so
/// the backups carry a migration history.
/// </summary>
public sealed class BackupApiFactory : ApiFactory
{
    protected override bool UsesMigrations => true;

    /// <summary>Short, so that the expiry of a link (B13) can be waited for.</summary>
    protected override int DownloadLinkSeconds => 3;
}

[CollectionDefinition(Name)]
public sealed class BackupsCollection : ICollectionFixture<BackupApiFactory>
{
    public const string Name = "backups";
}
