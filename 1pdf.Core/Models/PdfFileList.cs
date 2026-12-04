namespace _1pdf.Models;

/// <summary>
/// Maintains the ordered list of PDF files selected for merging.
/// Encapsulates all list mutations (add, remove, reorder) so the UI
/// only reflects state instead of owning it.
/// </summary>
public class PdfFileList
{
    private readonly List<string> _files = [];

    /// <summary>
    /// Read-only view of the current files in merge order.
    /// </summary>
    public IReadOnlyList<string> Files => _files;

    public int Count => _files.Count;

    /// <summary>
    /// True when the path has a .pdf extension (case-insensitive).
    /// </summary>
    public static bool IsPdf(string path) =>
        Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Adds files to the list. Only existing .pdf files are accepted and
    /// duplicates (same full path, ignoring case) are skipped.
    /// Returns the normalized paths actually added.
    /// </summary>
    public IReadOnlyList<string> AddRange(IEnumerable<string> paths)
    {
        var added = new List<string>();

        foreach (var path in paths)
        {
            if (!IsPdf(path) || !File.Exists(path)) continue;

            string fullPath = Path.GetFullPath(path);
            if (!Contains(fullPath))
            {
                _files.Add(fullPath);
                added.Add(fullPath);
            }
        }

        return added;
    }

    public bool Contains(string path) =>
        _files.Contains(path, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Removes a file by its path. No-op when not present.
    /// </summary>
    public void Remove(string path)
    {
        int index = _files.FindIndex(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
        if (index >= 0) _files.RemoveAt(index);
    }

    public void Clear() => _files.Clear();

    public int IndexOf(string path) =>
        _files.FindIndex(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));

    public void RemoveAt(int index)
    {
        if (index >= 0 && index < _files.Count)
        {
            _files.RemoveAt(index);
        }
    }

    /// <summary>
    /// Moves the item at the given index one position up.
    /// Returns the new index, or the original index if no move happened.
    /// </summary>
    public int MoveUp(int index)
    {
        if (index <= 0 || index >= _files.Count) return index;
        (_files[index - 1], _files[index]) = (_files[index], _files[index - 1]);
        return index - 1;
    }

    /// <summary>
    /// Moves the item at the given index one position down.
    /// Returns the new index, or the original index if no move happened.
    /// </summary>
    public int MoveDown(int index)
    {
        if (index < 0 || index >= _files.Count - 1) return index;
        (_files[index + 1], _files[index]) = (_files[index], _files[index + 1]);
        return index + 1;
    }

    /// <summary>
    /// Moves the item at <paramref name="fromIndex"/> to
    /// <paramref name="toIndex"/> (clamped to the list bounds).
    /// Returns the index where the item ended up.
    /// </summary>
    public int Move(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _files.Count) return fromIndex;

        toIndex = Math.Clamp(toIndex, 0, _files.Count - 1);
        if (toIndex == fromIndex) return fromIndex;

        string item = _files[fromIndex];
        _files.RemoveAt(fromIndex);
        _files.Insert(toIndex, item);
        return toIndex;
    }

    /// <summary>
    /// Builds a default output path based on the first file:
    /// same folder, prefixed with "_1PDF-".
    /// </summary>
    public string BuildDefaultOutputName()
    {
        if (_files.Count == 0) return string.Empty;

        string dir = Path.GetDirectoryName(_files[0]) ?? string.Empty;
        string name = Path.GetFileName(_files[0]);
        return Path.Combine(dir, "_1PDF-" + name);
    }
}
