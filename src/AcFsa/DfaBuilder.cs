namespace AcFsa;

internal static class DfaBuilder
{
    public static DfaState Build(List<string> words, out int wordCount)
    {
        var root = new DfaState();
        root.Root = root;
        wordCount = 0;

        foreach (var word in words)
        {
            if (string.IsNullOrEmpty(word)) continue;

            var node = root;
            foreach (var ch in word)
            {
                if (!node.Children.TryGetValue(ch, out var next))
                {
                    next = new DfaState { Root = root };
                    node.Children[ch] = next;
                }
                node = next;
            }

            if (!node.IsEnd)
            {
                node.IsEnd = true;
                node.WordLength = word.Length;
                node.WordId = wordCount++;
            }
        }

        BuildFailLinks(root);
        return root;
    }

    private static void BuildFailLinks(DfaState root)
    {
        var queue = new Queue<DfaState>();

        foreach (var child in root.Children.Values)
        {
            child.Fail = root;
            queue.Enqueue(child);
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            foreach (var (ch, child) in current.Children)
            {
                var fail = current.Fail;
                while (fail != null && !fail.Children.ContainsKey(ch))
                    fail = fail.Fail;

                child.Fail = fail?.Children.GetValueOrDefault(ch) ?? root;
                if (child.Fail == child) child.Fail = root;

                if (child.Fail.IsEnd && child.Fail.WordLength > child.WordLength)
                {
                    child.WordId = child.Fail.WordId;
                    child.WordLength = child.Fail.WordLength;
                }

                queue.Enqueue(child);
            }
        }
    }
}