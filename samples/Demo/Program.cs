using AcFsa;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== AC-FSA 敏感词过滤演示 ===\n");

var matcher = new DfaMatcher();

matcher.LoadWords(["操", "尼玛", "傻逼", "妈的", "草泥马", "狗日", "日你"]);

Console.WriteLine($"已加载词条数: {matcher.WordCount}");
Console.WriteLine();

string[] tests =
[
    "我操尼玛",
    "你好世界",
    "傻逼，妈的",
    "这句话是干净的",
    "草泥马的世界",
];

foreach (var text in tests)
{
    var filtered = matcher.Filter(text);
    var found = matcher.FindAll(text);
    Console.WriteLine($"原文: {text}");
    Console.WriteLine($"过滤: {filtered}");
    if (found.Count > 0)
        Console.WriteLine($"匹配: [{string.Join(", ", found)}]");
    Console.WriteLine();
}

Console.Write("是否下载在线词库进行测试？(y/N): ");
var input = Console.ReadLine();
if (input?.Trim().ToLower() == "y")
{
    Console.WriteLine("正在下载 fwwdn/sensitive-stop-words ...");
    try
    {
        matcher.Reset();
        var words = await WordListLoader.FetchRemoteAsync();
        matcher.LoadWords(words);
        Console.WriteLine($"下载完成，已加载词条: {matcher.WordCount}");

        Console.Write("请输入文本进行测试: ");
        var userInput = Console.ReadLine() ?? "";
        Console.WriteLine($"过滤结果: {matcher.Filter(userInput)}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"下载失败: {ex.Message}");
    }
}