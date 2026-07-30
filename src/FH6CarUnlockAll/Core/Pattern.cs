namespace FH6CarUnlockAll.Core;

internal readonly record struct PatternByte(byte Value, bool Wildcard);

internal static class Pattern
{
    public static PatternByte[] Parse(string signature)
    {
        if (string.IsNullOrWhiteSpace(signature))
            throw new ArgumentException("The signature is empty.", nameof(signature));

        return signature
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(token =>
            {
                if (token is "?" or "??")
                    return new PatternByte(0, true);

                return new PatternByte(Convert.ToByte(token, 16), false);
            })
            .ToArray();
    }

    public static IEnumerable<int> FindAll(byte[] data, PatternByte[] pattern, int maxMatches)
    {
        if (data.Length == 0 || pattern.Length == 0 || pattern.Length > data.Length || maxMatches <= 0)
            yield break;

        var found = 0;
        var last = data.Length - pattern.Length;

        for (var offset = 0; offset <= last; offset++)
        {
            var matches = true;
            for (var i = 0; i < pattern.Length; i++)
            {
                if (!pattern[i].Wildcard && data[offset + i] != pattern[i].Value)
                {
                    matches = false;
                    break;
                }
            }

            if (!matches)
                continue;

            yield return offset;
            found++;
            if (found >= maxMatches)
                yield break;
        }
    }
}
