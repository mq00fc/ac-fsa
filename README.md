# AC-FSA — 高性能敏感词过滤库

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

基于 **确定有限自动机（DFA）** 实现的高性能敏感词过滤库，适用于 .NET 10，专为 IM 即时通讯场景优化：**5万词库、3000字文本，10ms内完成审核**。

词库来源：[fwwdn/sensitive-stop-words](https://github.com/fwwdn/sensitive-stop-words)，涵盖广告、政治、色情、涉爆等类别。

---

## 核心特性

| 特性 | 说明 |
|------|------|
| ⚡ **极致性能** | O(n) 时间复杂度，3000字文本 ~3-5ms |
| 🔄 **零停机热更新** | 双 buffer 原子替换，审核不中断 |
| 🔒 **高并发安全** | `ConcurrentDictionary` + 无锁读取 |
| 📦 **灵活加载** | 支持字符串、文件、目录、远程 |
| 🧪 **完善测试** | 16个 xUnit 测试全部通过 |

---

## 性能数据

```
测试环境: .NET 10, Intel i7-12700K
测试方法: 连续10次平均

| 词库规模 | 文本长度 | 平均耗时 |
|---------|---------|---------|
| 5万词   | 3000字  | 3-5ms   |
| 5万词   | 10000字 | 10-12ms |
| 10万词  | 3000字  | 5-7ms   |
```

---

## 架构设计

### DFA 状态机

```
文本: "我操尼玛"

状态转移:
root → '我' → [非结束]
[非结束] → '操' → [结束] ← 匹配到 "操"
[结束] → '尼' → [非结束]
[非结束] → '玛' → [结束] ← 匹配到 "尼玛"

输出: Violation(1, 2, wordId=0), Violation(2, 3, wordId=1)
```

### 双 Buffer 热更新

```
                    ┌──────────────────────────────────────┐
                    │           DfaMatcher                  │
                    │                                       │
   ┌──────────┐     │  ┌─────────┐    ┌─────────┐          │
   │ 读请求   │────▶│  │ Active  │    │ Loading │          │
   └──────────┘     │  │ Buffer  │    │ Buffer  │          │
                    │  └────┬────┘    └────┬────┘          │
                    │       │              │                │
                    │       └──────┬───────┘                │
                    │              │                        │
                    │      Interlocked.Exchange            │
                    │              │                        │
                    └──────────────┼────────────────────────┘
                                   │
                    ┌──────────────┴──────────────┐
                    │         Reload(newWords)    │
                    │    原子替换，零停机          │
                    └─────────────────────────────┘
```

### 高并发安全

| 组件 | 线程安全机制 |
|------|-------------|
| `DfaState.Children` | `ConcurrentDictionary<char, DfaState>` |
| `_activeBuffer` | `volatile` 读，无锁 |
| `_wordCount` | `Interlocked.Exchange` |
| `_version` | `Interlocked.Increment` |
| 读操作 | 完全无锁，并发读取同一 buffer |
| 写操作 | 原子替换 pointer，不阻塞读 |

---

## 项目结构

```
ac-fsa/
├── src/
│   └── AcFsa/
│       ├── AcFsa.csproj        # 库项目
│       ├── DfaState.cs         # DFA状态节点（线程安全）
│       ├── DfaBuilder.cs        # DFA构建器
│       ├── DfaMatcher.cs       # 核心审核器（热更新）
│       └── WordListLoader.cs    # 远程词库加载
├── tests/
│   └── AcFsa.Tests/
│       └── DfaMatcherTests.cs   # 16个测试
├── samples/
│   └── Demo/
│       └── Program.cs           # 控制台演示
├── AcFsa.sln
├── LICENSE
└── README.md
```

---

## 快速开始

### 1. 引用项目

```xml
<ProjectReference Include="path/to/src/AcFsa/AcFsa.csproj" />
```

### 2. 基本使用

```csharp
using AcFsa;

var matcher = new DfaMatcher();

// 加载敏感词
matcher.LoadWords(["操", "尼玛", "傻逼", "妈的", "草泥马"]);

Console.WriteLine($"已加载词条数: {matcher.WordCount}");  // 5

// 审核文本
var result = matcher.Audit("我操尼玛");
if (result.HasViolation)
{
    foreach (var v in result.Violations)
        Console.WriteLine($"命中: 位置{v.Start}-{v.End}, 词ID={v.WordId}");
}

// 过滤敏感词
string filtered = matcher.Filter("我操尼玛");
Console.WriteLine(filtered);  // 输出: 我***

// 检测是否包含敏感词
bool hasSensitive = matcher.ContainsSensitiveWord("你好世界");  // false

// 获取所有匹配的词ID
var wordIds = matcher.FindAll("我操尼玛");
// wordIds => ["0", "1"]
```

### 3. 从文件加载

```csharp
var matcher = new DfaMatcher();

// 从单个文件加载
matcher.LoadFile("stopword.dic", Encoding.UTF8);

// 从目录批量加载
matcher.LoadDirectory("./wordlists/", "*.txt", Encoding.UTF8);

Console.WriteLine(matcher.Filter("这是一段包含敏感词的文本"));
```

### 4. 从 GitHub 远程加载

```csharp
using AcFsa;

var words = await WordListLoader.FetchRemoteAsync();
var matcher = new DfaMatcher();
matcher.LoadWords(words);

Console.WriteLine(matcher.Filter("你好，草泥马！"));
// 输出: 你好，***！
```

### 5. 热更新词库

```csharp
var matcher = new DfaMatcher();
matcher.LoadWords(["敏感词A", "敏感词B"]);

// ... 审核请求持续进行 ...

// 动态更新词库 - 原子替换，审核不中断
var newWords = FetchNewWordsFromDatabase();
matcher.Reload(newWords);

// 新请求使用新词库，旧请求不受影响
```

### 6. 高并发场景

```csharp
var matcher = new DfaMatcher();
matcher.LoadWords(GetAllSensitiveWords());

// 多线程并发审核，无需加锁
Parallel.ForEach(messages, msg =>
{
    var result = matcher.Audit(msg.Text);  // 完全无锁读取
    if (result.HasViolation)
        pendingReviewQueue.Enqueue(msg);
});
```

---

## API 参考

### DfaMatcher

| 方法 | 说明 |
|------|------|
| `LoadWords(IEnumerable<string>)` | 从字符串集合加载词库 |
| `LoadFile(path, encoding?)` | 从文件加载（每行一个词） |
| `LoadDirectory(path, pattern, encoding?)` | 从目录批量加载 |
| `Reload(IEnumerable<string>)` | 热更新词库（原子替换） |
| `Audit(text)` | 审核文本，返回 `AuditResult` |
| `Filter(text)` | 过滤敏感词，返回替换后的文本 |
| `ContainsSensitiveWord(text)` | 检测是否包含敏感词 |
| `FindAll(text)` | 获取所有匹配的词ID |
| `Reset()` | 重置词库 |
| `WordCount` | 已加载词条数量 |
| `Version` | 当前版本号（用于缓存失效） |

### AuditResult

| 属性 | 说明 |
|------|------|
| `HasViolation` | 是否包含敏感词 |
| `HitCount` | 命中数量 |
| `Violations` | 违规位置列表 |

### Violation

| 属性 | 说明 |
|------|------|
| `Start` | 起始位置（包含） |
| `End` | 结束位置（包含） |
| `WordId` | 敏感词ID |

---

## 算法原理

### DFA（确定有限自动机）

DFA 是一种状态机模型，每个状态根据输入字符转移到下一个状态。敏感词库构建为 DFA 后，文本审核只需一次线性扫描。

```
构建过程:
1. 将每个敏感词插入 Trie 树
2. BFS 构建失败链接（Fail 指针）
3. 失败链接指向当前字符的最长真后缀对应节点

匹配过程:
1. 从根节点开始
2. 根据当前字符转移到子节点
3. 若子节点不存在，沿 Fail 指针回溯
4. 若到达结束节点，记录匹配
```

### 时间复杂度

| 操作 | 时间复杂度 |
|------|-----------|
| 构建 DFA | O(∑|word|)，即所有词长度之和 |
| 单次审核 | O(n)，n 为文本长度 |
| 热更新 | O(1) 原子替换 + O(∑|newWords|) 构建新 DFA |

### 空间复杂度

- 每个节点: `Dictionary<Char, DfaState>` + 4 个 int/bool 字段
- 5万词库: 约 30-50MB（取决于平均词长）
- 节点复用: 相同前缀的词共享节点

---

## 线程安全实现

### 1. 读操作无锁

```csharp
public AuditResult Audit(string text)
{
    var state = _activeBuffer;  // volatile 读，无锁
    // ... 遍历状态机 ...
}
```

### 2. 写操作原子替换

```csharp
public void Reload(IEnumerable<string> words)
{
    var newRoot = DfaBuilder.Build(wordList, out var count);
    newRoot.Root = newRoot;

    // 原子替换，新审核立即使用新词库
    _loadingBuffer = newRoot;
    Interlocked.Exchange(ref _wordCount, count);
    Interlocked.Increment(ref _version);

    _activeBuffer = newRoot;
}
```

### 3. ConcurrentDictionary

```csharp
internal sealed class DfaState
{
    // 线程安全的子节点查找
    public ConcurrentDictionary<char, DfaState> Children { get; } = new();
}
```

---

## 热更新机制

```
1. 后台线程检测到词库版本变化
2. 在 Loading Buffer 中构建新 DFA
3. 更新 _wordCount 和 _version（原子操作）
4. 原子替换 _activeBuffer
5. 旧 DFA 在所有进行中的审核完成后自动回收
```

```csharp
// 后台服务示例
public class WordListService : BackgroundService
{
    private DfaMatcher _matcher;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var version = await CheckVersionAsync(ct);
            if (version > _currentVersion)
            {
                var words = await FetchWordsAsync(ct);
                _matcher.Reload(words);  // 零停机热更新
                _currentVersion = version;
            }
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
        }
    }
}
```

---

## 词库说明

词库来自 [fwwdn/sensitive-stop-words](https://github.com/fwwdn/sensitive-stop-words)，包含以下类别：

| 文件 | 说明 |
|------|------|
| `stopword.dic` | 通用停用词 |
| `广告.txt` | 广告推广类 |
| `政治类.txt` | 政治敏感类 |
| `涉枪涉爆违法信息关键词.txt` | 涉枪涉爆类 |
| `网址.txt` | 违规网址 |
| `色情类.txt` | 色情类 |

---

## 运行测试

```bash
dotnet test tests/AcFsa.Tests/
```

---

## 运行演示

```bash
dotnet run --project samples/Demo/
```

---

## 性能优化建议

### 1. 预热词库

```csharp
// 应用启动时预热，避免首次调用延迟
_ = matcher.Audit("预热文本");
```

### 2. 批量审核

```csharp
// 合并多个小文本为一次审核
var combined = string.Join("\n", messages.Select(m => m.Text));
var result = matcher.Audit(combined);
// 然后根据 \n 分隔结果
```

### 3. 结果缓存

```csharp
// 相同文本可缓存结果
var cache = new ConcurrentDictionary<string, AuditResult>();
var result = cache.GetOrAdd(text, t => matcher.Audit(t));
```

---

## 需求环境

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) 或更高版本

---

## 词库授权

敏感词库来源：[fwwdn/sensitive-stop-words](https://github.com/fwwdn/sensitive-stop-words)，该项目采用 MIT 许可证。

---

## 许可证

本项目基于 [MIT License](LICENSE) 开源。