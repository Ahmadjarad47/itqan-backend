using Erp101.Domain.Backups;

namespace Erp101.Domain.UnitTests.Backups;

/// <summary>Spec 20: the names of the files (§2), the states of a manifest (B3, B7) and the disk estimate (B4).</summary>
public sealed class BackupManifestTests
{
    private static readonly DateTimeOffset Moment = new(2026, 12, 12, 9, 5, 7, TimeSpan.Zero);

    private static BackupManifest Running() => new()
    {
        Id = Guid.CreateVersion7(),
        Name = BackupNaming.NameAt(Moment),
        Kind = BackupKind.Manual,
        Status = BackupStatus.Running,
        CreatedAt = Moment,
        CreatedBy = new BackupActor(Guid.CreateVersion7(), "مدير النظام"),
        LastMigration = "20261210141955_ProductionCopies",
    };

    [Fact]
    public void A_name_is_erp101_then_the_utc_date_and_time_and_names_the_two_files()
    {
        var name = BackupNaming.NameAt(Moment);

        Assert.Equal("erp101-20261212-090507", name);
        Assert.Equal("erp101-20261212-090507.tar", BackupNaming.ArchiveFile(name));
        Assert.Equal("erp101-20261212-090507.json", BackupNaming.ManifestFile(name));
        Assert.Equal("erp101-20261212-090507.tar.part", BackupNaming.PartFile(name));
    }

    [Fact]
    public void The_time_is_taken_in_utc_whatever_the_offset()
    {
        Assert.Equal("erp101-20261212-090507", BackupNaming.NameAt(new DateTimeOffset(2026, 12, 12, 11, 5, 7, TimeSpan.FromHours(2))));
    }

    [Theory]
    [InlineData("erp101-20261212-090507", true)]
    [InlineData("erp101-2026121-090507", false)]
    [InlineData("erp101-20261212-090507.tar", false)]
    [InlineData("../erp101-20261212-090507", false)]
    [InlineData("backup-20261212-090507", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_a_name_in_the_format_is_valid(string? name, bool valid)
    {
        Assert.Equal(valid, BackupNaming.IsValidName(name));
    }

    [Fact]
    public void A_name_already_taken_moves_to_the_next_second()
    {
        var taken = new HashSet<string> { "erp101-20261212-090507", "erp101-20261212-090508" };

        Assert.Equal("erp101-20261212-090509", BackupNaming.UniqueNameAt(Moment, taken.Contains));
    }

    [Fact]
    public void Succeeding_makes_it_ready_with_final_sizes_and_the_total_is_database_plus_files()
    {
        var done = Running().Succeeded(Moment.AddSeconds(30), databaseBytes: 1000, fileCount: 3, fileBytes: 5000);

        Assert.Equal(BackupStatus.Ready, done.Status);
        Assert.True(done.IsReady);
        Assert.Equal(Moment.AddSeconds(30), done.FinishedAt);
        Assert.Equal(3, done.FileCount);
        Assert.Equal(6000, done.TotalBytes);
        Assert.Null(done.Error);
    }

    [Fact]
    public void Failing_keeps_the_reason_and_is_not_ready_B3()
    {
        var failed = Running().Failed(Moment.AddSeconds(5), "pg_dump failed");

        Assert.Equal(BackupStatus.Failed, failed.Status);
        Assert.False(failed.IsReady);
        Assert.Equal("pg_dump failed", failed.Error);
    }

    [Fact]
    public void A_backup_is_known_when_its_last_migration_is_one_of_the_codes_or_it_has_none_B7()
    {
        string[] known = ["20261117061537_Initial", "20261210141955_ProductionCopies"];

        Assert.True(Running().IsKnownTo(known));
        Assert.True((Running() with { LastMigration = null }).IsKnownTo(known));
        Assert.True((Running() with { LastMigration = "20261117061537_Initial" }).IsKnownTo(known));
        Assert.False((Running() with { LastMigration = "20270101000000_Newer" }).IsKnownTo(known));
    }

    [Theory]
    [InlineData(1000, 9000, 11000)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 0, 2)]
    [InlineData(-5, 100, 110)]
    public void The_space_needed_is_database_plus_files_plus_ten_percent_B4(long database, long files, long expected)
    {
        Assert.Equal(expected, BackupDiskEstimate.RequiredBytes(database, files));
    }

    [Fact]
    public void A_backup_fits_when_the_free_space_covers_the_estimate_B4()
    {
        Assert.True(BackupDiskEstimate.Fits(1000, 9000, 11000));
        Assert.False(BackupDiskEstimate.Fits(1000, 9000, 10999));
    }
}
