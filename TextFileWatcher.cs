
using System.IO;
using System.Text;

namespace Payload;

public sealed class TextFileWatcher : IDisposable
{
    private const int MaxReadBytes = 256 * 1024;

    private readonly string _filePath;
    private readonly Encoding _encoding;
    private readonly FileSystemWatcher _watcher;

    public event EventHandler? Changed;

    public TextFileWatcher(string filePath, string encodingName)
    {
        _filePath = Path.GetFullPath(filePath);

        _encoding = CreateEncoding(encodingName);

        if (!File.Exists(_filePath))
        {
            throw new FileNotFoundException(
                "指定されたファイルが見つかりません。",
                _filePath);
        }

        string directory = Path.GetDirectoryName(_filePath)
            ?? throw new ArgumentException("ファイルパスが不正です。");

        string fileName = Path.GetFileName(_filePath);

        _watcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter =
                NotifyFilters.LastWrite |
                NotifyFilters.Size |
                NotifyFilters.FileName,

            IncludeSubdirectories = false,
            EnableRaisingEvents = false
        };

        _watcher.Changed += OnFileChanged;
        _watcher.Created += OnFileChanged;
        _watcher.Renamed += OnFileRenamed;
        _watcher.Error += OnWatcherError;

        _watcher.EnableRaisingEvents = true;
    }

    private static Encoding CreateEncoding(string encodingName)
    {
        if (encodingName.Equals(
                "sjis",
                StringComparison.OrdinalIgnoreCase))
        {
            Encoding.RegisterProvider(
                CodePagesEncodingProvider.Instance);

            return Encoding.GetEncoding(932);
        }

        return new UTF8Encoding(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: false);
    }

    public string ReadCurrentTail()
    {
        using var stream = new FileStream(
            _filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        long startPosition = Math.Max(
            0,
            stream.Length - MaxReadBytes);

        stream.Seek(startPosition, SeekOrigin.Begin);

        using var reader = new StreamReader(
            stream,
            _encoding,
            detectEncodingFromByteOrderMarks: true);

        string content = reader.ReadToEnd();

        // 途中から読み込んだ場合は、先頭の不完全な行を除外
        if (startPosition > 0)
        {
            int firstNewLine = content.IndexOf('\n');

            if (firstNewLine >= 0)
            {
                content = content[(firstNewLine + 1)..];
            }
        }

        return content;
    }

    private void OnFileChanged(
        object sender,
        FileSystemEventArgs e)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnFileRenamed(
        object sender,
        RenamedEventArgs e)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnWatcherError(
        object sender,
        ErrorEventArgs e)
    {
        // 監視イベントを取りこぼした場合も、
        // 現在のファイル内容を読み直す。
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _watcher.EnableRaisingEvents = false;

        _watcher.Changed -= OnFileChanged;
        _watcher.Created -= OnFileChanged;
        _watcher.Renamed -= OnFileRenamed;
        _watcher.Error -= OnWatcherError;

        _watcher.Dispose();
    }
}
