namespace AcFsa;

public sealed class AuditResult
{
    public List<Violation> Violations { get; } = new();
    public bool HasViolation => Violations.Count > 0;
    public int HitCount => Violations.Count;

    public void AddViolation(int start, int end, int wordId)
    {
        Violations.Add(new Violation(start, end, wordId));
    }

    public readonly struct Violation(int start, int end, int wordId)
    {
        public int Start => start;
        public int End => end;
        public int WordId => wordId;
    }
}

public sealed class DfaMatcher
{
    private DfaState _activeBuffer;
    private DfaState _loadingBuffer;
    private int _wordCount;
    private int _version;

    public DfaMatcher()
    {
        var root = new DfaState { Root = null! };
        root.Root = root;
        _activeBuffer = root;
        _loadingBuffer = root;
    }

    public int WordCount => _wordCount;

    public int Version => _version;

    public void LoadWords(IEnumerable<string> words)
    {
        var wordList = words.Where(w => !string.IsNullOrEmpty(w)).ToList();
        var newRoot = DfaBuilder.Build(wordList, out var count);
        newRoot.Root = newRoot;

        _loadingBuffer = newRoot;
        Interlocked.Exchange(ref _wordCount, count);
        Interlocked.Increment(ref _version);

        _activeBuffer = newRoot;
    }

    public void Reload(IEnumerable<string> words)
    {
        LoadWords(words);
    }

    public void LoadFile(string filePath, System.Text.Encoding? encoding = null)
    {
        var lines = System.IO.File.ReadAllLines(filePath, encoding ?? System.Text.Encoding.UTF8);
        LoadWords(lines);
    }

    public void LoadDirectory(string directoryPath, string pattern = "*.txt", System.Text.Encoding? encoding = null)
    {
        var allWords = new List<string>();
        foreach (var file in System.IO.Directory.EnumerateFiles(directoryPath, pattern, System.IO.SearchOption.AllDirectories))
        {
            var lines = System.IO.File.ReadAllLines(file, encoding ?? System.Text.Encoding.UTF8);
            allWords.AddRange(lines.Where(l => !string.IsNullOrEmpty(l)));
        }
        LoadWords(allWords);
    }

    public AuditResult Audit(string text)
    {
        if (string.IsNullOrEmpty(text)) return new AuditResult();

        var state = _activeBuffer;
        var result = new AuditResult();

        for (int i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (state.Children.TryGetValue(ch, out var next))
            {
                state = next;
            }
            else
            {
                var fail = state.Fail;
                while (fail is not null && !fail.Children.TryGetValue(ch, out next))
                {
                    fail = fail.Fail;
                }

                if (fail is not null && next is not null)
                {
                    state = next;
                }
                else
                {
                    state = state.Root;
                    continue;
                }
            }

            if (state.IsEnd)
            {
                result.AddViolation(i - state.WordLength + 1, i, state.WordId);
            }
        }

        return result;
    }

    public bool ContainsSensitiveWord(string text)
    {
        return Audit(text).HasViolation;
    }

    public string Filter(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        var result = Audit(text);
        if (!result.HasViolation) return text;

        var chars = text.ToCharArray();
        foreach (var v in result.Violations)
        {
            for (int i = v.Start; i <= v.End && i < chars.Length; i++)
                chars[i] = '*';
        }

        return new string(chars);
    }

    public IReadOnlyList<string> FindAll(string text)
    {
        var result = Audit(text);
        return result.Violations.Select(v => v.WordId.ToString()).Distinct().ToList();
    }

    public void Reset()
    {
        var root = new DfaState { Root = null! };
        root.Root = root;
        _activeBuffer = root;
        _loadingBuffer = root;
        Interlocked.Exchange(ref _wordCount, 0);
        Interlocked.Increment(ref _version);
    }
}