using System.IO.Compression;
using AccountingSystem.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AccountingSystem.Services;

public sealed class ApplicationBackupService(IWebHostEnvironment environment, SqliteConnectionStringBuilder databaseOptions,
    IHttpContextAccessor httpContextAccessor)
{
    public const long MaxArchiveSize = 512L * 1024 * 1024;
    private const long MaxExtractedSize = 2L * 1024 * 1024 * 1024;
    private const string DatabaseEntry = "AccountingSystemDatabase.db";
    private static readonly string[] UploadFolders = ["Items", "Profiles", "Journal"];
    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];

    public Stream CreateProtectedBackup(string password)
    {
        using var archive = CreateBackup();
        return BackupEncryption.Encrypt(archive, password);
    }

    private Stream CreateBackup()
    {
        using var workspace = new TemporaryDirectory(Path.GetTempPath());
        var database = Path.Combine(workspace.Path, DatabaseEntry);
        CopyDatabase(databaseOptions.DataSource, database);

        var output = new FileStream(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".zip"),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose);
        try
        {
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                archive.CreateEntryFromFile(database, DatabaseEntry);
                foreach (var folder in UploadFolders)
                {
                    var path = Path.Combine(environment.WebRootPath, folder);
                    if (!Directory.Exists(path))
                    {
                        continue;
                    }
                    foreach (var file in Directory.EnumerateFiles(path))
                    {
                        var name = Path.GetFileName(file);
                        if (IsUploadName(name) && (File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0)
                        {
                            archive.CreateEntryFromFile(file, $"{folder}/{name}");
                        }
                    }
                }
            }
            output.Position = 0;
            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    public async Task RestoreAsync(IFormFile file, string password, CancellationToken cancellationToken)
    {
        using var workspace = new TemporaryDirectory(Path.GetDirectoryName(environment.WebRootPath));
        var incoming = Directory.CreateDirectory(Path.Combine(workspace.Path, "incoming")).FullName;
        foreach (var folder in UploadFolders)
        {
            Directory.CreateDirectory(Path.Combine(incoming, folder));
        }
        using (var upload = file.OpenReadStream())
        {
            if (password != null)
            {
                await using var decrypted = new FileStream(Path.Combine(workspace.Path, "contents.zip"),
                    FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose);
                await BackupEncryption.DecryptAsync(upload, decrypted, password, cancellationToken);
                decrypted.Position = 0;
                await ExtractAsync(decrypted, incoming, cancellationToken);
            }
            else
            {
                await ExtractAsync(upload, incoming, cancellationToken);
            }
        }
        var database = Path.Combine(incoming, DatabaseEntry);
        ValidateDatabase(database);
        cancellationToken.ThrowIfCancellationRequested();
        ReplaceData(workspace, incoming);
    }

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        using var workspace = new TemporaryDirectory(Path.GetDirectoryName(environment.WebRootPath));
        var incoming = Directory.CreateDirectory(Path.Combine(workspace.Path, "incoming")).FullName;
        foreach (var folder in UploadFolders)
        {
            var target = Directory.CreateDirectory(Path.Combine(incoming, folder)).FullName;
            var placeholder = Path.Combine(environment.WebRootPath, folder, ".gitkeep");
            if (File.Exists(placeholder))
            {
                File.Copy(placeholder, Path.Combine(target, ".gitkeep"));
            }
        }

        var defaultImage = Path.Combine(environment.WebRootPath, "Items", "default.png");
        if (File.Exists(defaultImage))
        {
            File.Copy(defaultImage, Path.Combine(incoming, "Items", "default.png"));
        }

        var options = new SqliteConnectionStringBuilder(databaseOptions.ConnectionString)
        {
            DataSource = Path.Combine(incoming, DatabaseEntry),
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        };
        var database = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(options.ConnectionString)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        await using (var context = new ApplicationDbContext(database, httpContextAccessor))
        {
            await context.Database.MigrateAsync(cancellationToken);
            if (await context.Users.AnyAsync(cancellationToken))
            {
                throw new InvalidDataException("A reset database must have no user accounts.");
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        ReplaceData(workspace, incoming);
    }

    private void ReplaceData(TemporaryDirectory workspace, string incoming)
    {
        var database = Path.Combine(incoming, DatabaseEntry);
        var previous = Directory.CreateDirectory(Path.Combine(workspace.Path, "previous")).FullName;
        var oldDatabase = Path.Combine(previous, DatabaseEntry);
        CopyDatabase(databaseOptions.DataSource, oldDatabase);
        var movedFolders = new List<string>();
        var installedFolders = new List<string>();
        var databaseStarted = false;
        try
        {
            foreach (var folder in UploadFolders)
            {
                var live = Path.Combine(environment.WebRootPath, folder);
                if (Directory.Exists(live))
                {
                    Directory.Move(live, Path.Combine(previous, folder));
                    movedFolders.Add(folder);
                }
                Directory.Move(Path.Combine(incoming, folder), live);
                installedFolders.Add(folder);
            }
            databaseStarted = true;
            CopyDatabase(database, databaseOptions.DataSource);
        }
        catch
        {
            try
            {
                foreach (var folder in installedFolders)
                {
                    Directory.Move(Path.Combine(environment.WebRootPath, folder), Path.Combine(incoming, folder));
                }
                foreach (var folder in movedFolders)
                {
                    Directory.Move(Path.Combine(previous, folder), Path.Combine(environment.WebRootPath, folder));
                }
                if (databaseStarted)
                {
                    CopyDatabase(oldDatabase, databaseOptions.DataSource);
                }
            }
            catch
            {
                workspace.Keep = true;
                throw new IOException($"Restore rollback failed. Recovery files are in {workspace.Path}.");
            }
            throw;
        }
    }

    private static async Task ExtractAsync(Stream source, string destination, CancellationToken cancellationToken)
    {
        using var archive = ReadArchive(source);
        var entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var parts = entry.FullName.Split('/');
            if (!entries.Add(entry.FullName) ||
                (entry.FullName != DatabaseEntry &&
                    (parts.Length != 2 || !UploadFolders.Contains(parts[0]) || !IsUploadName(parts[1]))) ||
                entry.Length < 0 || entry.Length > MaxExtractedSize - total)
            {
                throw new InvalidDataException();
            }
            total += entry.Length;

            using var input = entry.Open();
            await using var output = new FileStream(Path.Combine(destination, Path.Combine(parts)), FileMode.CreateNew);
            var remaining = entry.Length;
            var buffer = new byte[65536];
            while (remaining > 0)
            {
                var count = await input.ReadAsync(buffer.AsMemory(0, (int)Math.Min(remaining, buffer.Length)), cancellationToken);
                if (count == 0)
                {
                    throw new InvalidDataException();
                }
                await output.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
                remaining -= count;
            }
            if (input.ReadByte() != -1)
            {
                throw new InvalidDataException();
            }
        }

        if (!entries.Contains(DatabaseEntry))
        {
            throw new InvalidDataException();
        }
    }

    private static ZipArchive ReadArchive(Stream source)
    {
        try
        {
            return new ZipArchive(source, ZipArchiveMode.Read);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new InvalidDataException("Invalid ZIP directory.", ex);
        }
    }

    private void ValidateDatabase(string file)
    {
        using var backup = OpenDatabase(file, SqliteOpenMode.ReadOnly);
        using var current = OpenDatabase(databaseOptions.DataSource, SqliteOpenMode.ReadOnly);
        using var check = backup.CreateCommand();
        check.CommandText = "PRAGMA quick_check";
        if (!string.Equals(check.ExecuteScalar() as string, "ok", StringComparison.Ordinal) ||
            !ReadSchema(backup).SequenceEqual(ReadSchema(current)))
        {
            throw new InvalidDataException();
        }
    }

    private static List<string> ReadSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT type || ':' || name || ':' || COALESCE(sql, '') FROM sqlite_master
            WHERE name NOT LIKE 'sqlite_%' AND name <> '__EFMigrationsLock'
            UNION ALL
            SELECT 'migration:' || MigrationId FROM __EFMigrationsHistory
            ORDER BY 1;
            """;
        using var reader = command.ExecuteReader();
        var schema = new List<string>();
        while (reader.Read())
        {
            schema.Add(reader.GetString(0));
        }
        return schema;
    }

    private void CopyDatabase(string source, string destination)
    {
        using var from = OpenDatabase(source, SqliteOpenMode.ReadOnly);
        using var to = OpenDatabase(destination, SqliteOpenMode.ReadWriteCreate);
        from.BackupDatabase(to);
    }

    private SqliteConnection OpenDatabase(string file, SqliteOpenMode mode)
    {
        var options = new SqliteConnectionStringBuilder(databaseOptions.ConnectionString)
        {
            DataSource = file,
            Mode = mode,
            Pooling = false
        };
        var connection = new SqliteConnection(options.ConnectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static bool IsUploadName(string name)
    {
        return name == ".gitkeep" || (name.Length > 0 && !name.Contains('\\') && !name.EndsWith(' ') &&
            name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
            ImageExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory(string parent)
        {
            Path = Directory.CreateDirectory(System.IO.Path.Combine(parent, ".backup-" + Guid.NewGuid())).FullName;
        }

        public string Path { get; }
        public bool Keep { get; set; }

        public void Dispose()
        {
            if (!Keep)
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
