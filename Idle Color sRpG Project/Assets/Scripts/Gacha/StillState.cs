using System.Collections.Generic;
using System.Globalization;
using System.IO;

// スチルの所持凸数。0=未取得、1〜5=取得済み（5が上限）。未知IDは読み飛ばし。
public sealed class StillState
{
    readonly Dictionary<int, int> _copies = new Dictionary<int, int>();

    public void Clear()
    {
        _copies.Clear();
    }

    public StillState Clone()
    {
        StillState copy = new StillState();
        foreach (KeyValuePair<int, int> pair in _copies)
            copy._copies[pair.Key] = pair.Value;
        return copy;
    }

    public int Copies(int stillId)
    {
        int copies;
        if (!_copies.TryGetValue(stillId, out copies) || copies < 0)
            return 0;
        if (copies > StillCatalog.MaxCopies)
            return StillCatalog.MaxCopies;
        return copies;
    }

    public bool IsOwned(int stillId)
    {
        return Copies(stillId) > 0;
    }

    public int TotalCopies()
    {
        int total = 0;
        foreach (KeyValuePair<int, int> pair in _copies)
        {
            int copies = pair.Value;
            if (copies <= 0)
                continue;
            if (copies > StillCatalog.MaxCopies)
                copies = StillCatalog.MaxCopies;
            if (total > int.MaxValue - copies)
                return int.MaxValue;
            total += copies;
        }
        return total;
    }

    public bool IsMaxed(int stillId)
    {
        return Copies(stillId) >= StillCatalog.MaxCopies;
    }

    public bool AllMaxed()
    {
        StillDef[] all = StillCatalog.All;
        if (all == null || all.Length == 0)
            return true;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null)
                continue;
            if (!IsMaxed(all[i].Id))
                return false;
        }
        return true;
    }

    public bool HasSelectable()
    {
        StillDef[] all = StillCatalog.All;
        if (all == null)
            return false;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && Copies(all[i].Id) < StillCatalog.MaxCopies)
                return true;
        }
        return false;
    }

    // 1凸分だけ進める。上限を超えない。実際に進んだら true。
    public bool TryAddCopy(int stillId)
    {
        if (StillCatalog.Find(stillId) == null)
            return false;
        int next = Copies(stillId) + 1;
        if (next > StillCatalog.MaxCopies)
            return false;
        _copies[stillId] = next;
        return true;
    }

    public void CollectOwnedIds(List<int> into)
    {
        if (into == null)
            return;
        into.Clear();
        foreach (KeyValuePair<int, int> pair in _copies)
        {
            if (pair.Value > 0)
                into.Add(pair.Key);
        }
        into.Sort();
    }

    public void Write(StreamWriter sw)
    {
        if (sw == null)
            return;
        foreach (KeyValuePair<int, int> pair in _copies)
        {
            if (pair.Key <= 0 || pair.Value <= 0)
                continue;
            int copies = pair.Value;
            if (copies > StillCatalog.MaxCopies)
                copies = StillCatalog.MaxCopies;
            sw.WriteLine("StillOwned[" + pair.Key.ToString(CultureInfo.InvariantCulture) + "],"
                + copies.ToString(CultureInfo.InvariantCulture));
        }
    }

    public bool TryRead(string key, string value)
    {
        if (string.IsNullOrEmpty(key) || !key.StartsWith("StillOwned[", System.StringComparison.Ordinal))
            return false;
        int close = key.IndexOf(']');
        if (close <= "StillOwned[".Length)
            return true;
        int id;
        if (!int.TryParse(key.Substring("StillOwned[".Length, close - "StillOwned[".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            return true;
        if (id <= 0)
            return true;
        // カタログに無いIDは将来追加用として保持する。
        int copies;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out copies) || copies < 0)
            copies = 0;
        if (copies > StillCatalog.MaxCopies)
            copies = StillCatalog.MaxCopies;
        if (copies <= 0)
            _copies.Remove(id);
        else
            _copies[id] = copies;
        return true;
    }
}
