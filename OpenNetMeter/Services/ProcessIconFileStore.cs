using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace OpenNetMeter.Services;

/// <summary>
/// Icons kept from the last time a program was seen running, so its rows in History still have their icon when it
/// is not running (or is no longer installed).
/// </summary>
internal interface IProcessIconStore
{
    /// <summary>The icon kept for the program, or null. Counts as a use of it (see <see cref="Prune"/>).</summary>
    object? Load(string processName);

    void Save(string processName, object icon);

    /// <summary>Removes every kept icon: they say which programs were used, like the history they belong to.</summary>
    void Clear();

    /// <summary>Removes the icons nothing has used since <paramref name="cutoffUtc"/>.</summary>
    void Prune(DateTime cutoffUtc);
}

/// <summary>
/// One small PNG per program in a folder next to the usage database. A file is named after a hash of the
/// program's name, so any name is a valid file name. Its last-write time is the last time the icon was used
/// (saved or loaded), which is what <see cref="Prune"/> goes by: a program that has not run and has not been shown
/// for longer than the history is kept has no history left.
///
/// Nothing here throws: a failure costs one icon, never a row.
/// </summary>
internal sealed class ProcessIconFileStore : IProcessIconStore
{
    private const string Extension = ".png";

    private readonly string directory;
    private readonly Func<object, byte[]?> encode;
    private readonly Func<byte[], object?> decode;
    private readonly Action<string, Exception> logError;
    private readonly Func<DateTime> utcNow;

    /// <param name="encode">An icon as the bytes of an image file, or null when it cannot be kept.</param>
    /// <param name="decode">The icon back from those bytes, or null when they are not an image.</param>
    public ProcessIconFileStore(
        string directory,
        Func<object, byte[]?> encode,
        Func<byte[], object?> decode,
        Action<string, Exception> logError,
        Func<DateTime>? utcNow = null)
    {
        this.directory = directory;
        this.encode = encode;
        this.decode = decode;
        this.logError = logError;
        this.utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public object? Load(string processName)
    {
        string path = PathOf(processName);
        try
        {
            if (!File.Exists(path))
                return null;

            var icon = decode(File.ReadAllBytes(path));
            if (icon == null)
            {
                // Not an image any more (a write cut short): it would fail the same way every time.
                File.Delete(path);
                return null;
            }

            File.SetLastWriteTimeUtc(path, utcNow());
            return icon;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logError($"Failed to read the kept icon of '{processName}'", ex);
            return null;
        }
    }

    public void Save(string processName, object icon)
    {
        string path = PathOf(processName);
        try
        {
            var bytes = encode(icon);
            if (bytes == null || bytes.Length == 0)
                return;

            Directory.CreateDirectory(directory);
            if (File.Exists(path) && bytes.AsSpan().SequenceEqual(File.ReadAllBytes(path)))
            {
                File.SetLastWriteTimeUtc(path, utcNow());
                return;
            }

            // Written beside the file and moved over it, so a crash never leaves half an image under the name.
            string temp = path + ".tmp";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, path, overwrite: true);
            File.SetLastWriteTimeUtc(path, utcNow());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logError($"Failed to keep the icon of '{processName}'", ex);
        }
    }

    public void Clear() => DeleteWhere(_ => true, "Failed to delete the kept icons");

    public void Prune(DateTime cutoffUtc) =>
        DeleteWhere(file => File.GetLastWriteTimeUtc(file) < cutoffUtc, "Failed to delete old kept icons");

    private void DeleteWhere(Func<string, bool> matches, string failure)
    {
        try
        {
            if (!Directory.Exists(directory))
                return;

            foreach (var file in Directory.EnumerateFiles(directory))
            {
                try
                {
                    if (matches(file))
                        File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    logError(failure, ex);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logError(failure, ex);
        }
    }

    private string PathOf(string processName)
    {
        // Process names are compared without regard to case everywhere else in the app.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(processName.ToUpperInvariant()));
        return Path.Combine(directory, Convert.ToHexString(hash, 0, 16) + Extension);
    }
}
