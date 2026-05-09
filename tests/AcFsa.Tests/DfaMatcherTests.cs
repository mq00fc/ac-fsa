using AcFsa;
using Xunit;

namespace AcFsa.Tests;

public class DfaMatcherTests
{
    [Fact]
    public void LoadWords_WithValidWords_ShouldBuildCorrectDfa()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        Assert.Equal(4, matcher.WordCount);
    }

    [Fact]
    public void Audit_WithSensitiveWord_ShouldDetectViolation()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        var result = matcher.Audit("我操尼玛");

        Assert.True(result.HasViolation);
        Assert.Equal(2, result.HitCount);
    }

    [Fact]
    public void Audit_WithCleanText_ShouldReturnEmptyResult()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        var result = matcher.Audit("你好世界");

        Assert.False(result.HasViolation);
        Assert.Equal(0, result.HitCount);
    }

    [Fact]
    public void Filter_WithSensitiveWords_ShouldReplaceWithAsterisks()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        var result = matcher.Filter("我操尼玛");

        Assert.Equal("我***", result);
    }

    [Fact]
    public void Filter_WithLongText_ShouldHandleCorrectly()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["敏感词"]);

        var text = new string('a', 1000) + "敏感词" + new string('b', 1000);
        var result = matcher.Filter(text);

        Assert.Contains("***", result);
        Assert.Equal(text.Length, result.Length);
    }

    [Fact]
    public void ContainsSensitiveWord_WithExistingWord_ShouldReturnTrue()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        Assert.True(matcher.ContainsSensitiveWord("我操尼玛"));
    }

    [Fact]
    public void ContainsSensitiveWord_WithCleanText_ShouldReturnFalse()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的"]);

        Assert.False(matcher.ContainsSensitiveWord("你好世界"));
    }

    [Fact]
    public void Reload_WithNewWords_ShouldUpdateDfa()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛"]);

        matcher.Reload(["你好", "世界"]);

        Assert.Equal(2, matcher.WordCount);
        Assert.False(matcher.ContainsSensitiveWord("我操尼玛"));
        Assert.True(matcher.ContainsSensitiveWord("你好世界"));
    }

    [Fact]
    public void LoadFile_WithValidFile_ShouldLoadWords()
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, "操\n尼玛\n傻逼\n妈的\n");

            var matcher = new DfaMatcher();
            matcher.LoadFile(tempFile);

            Assert.Equal(4, matcher.WordCount);
            Assert.True(matcher.ContainsSensitiveWord("我操尼玛"));
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void LoadDirectory_WithValidPath_ShouldLoadAllFiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "操\n尼玛\n");
            File.WriteAllText(Path.Combine(tempDir, "file2.txt"), "傻逼\n妈的\n");

            var matcher = new DfaMatcher();
            matcher.LoadDirectory(tempDir);

            Assert.Equal(4, matcher.WordCount);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Reset_ShouldClearAllWords()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛"]);

        matcher.Reset();

        Assert.Equal(0, matcher.WordCount);
        Assert.False(matcher.ContainsSensitiveWord("我操尼玛"));
    }

    [Fact]
    public void Audit_WithOverlappingWords_ShouldDetectAll()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["abc", "bcd", "cde"]);

        var result = matcher.Audit("abcdef");

        Assert.True(result.HasViolation);
    }

    [Fact]
    public void Audit_WithEmptyString_ShouldReturnEmptyResult()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛"]);

        var result = matcher.Audit("");

        Assert.False(result.HasViolation);
        Assert.Equal(0, result.HitCount);
    }

    [Fact]
    public void Filter_WithEmptyString_ShouldReturnEmpty()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛"]);

        var result = matcher.Filter("");

        Assert.Equal("", result);
    }

    [Fact]
    public void FindAll_ShouldReturnMatchedWordIds()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼"]);

        var words = matcher.FindAll("我操尼玛");

        Assert.Equal(2, words.Count);
    }

    [Fact]
    public void ConcurrentAccess_ShouldBeThreadSafe()
    {
        var matcher = new DfaMatcher();
        matcher.LoadWords(["操", "尼玛", "傻逼", "妈的", "该死", "可恶"]);

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => matcher.Audit("我操尼玛该死的可恶世界")));

        Task.WaitAll(tasks.ToArray());

        Assert.True(matcher.ContainsSensitiveWord("我操尼玛该死的可恶"));
    }
}