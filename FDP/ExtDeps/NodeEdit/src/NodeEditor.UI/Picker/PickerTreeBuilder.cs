namespace NodeEditor.UI.Picker;

/// <summary>Pure builder that groups filtered picker entries into a folder/leaf tree
/// from each entry's Category path ("A/B/C"). Used by TreeLayout; unit-testable.</summary>
internal static class PickerTreeBuilder
{
    public sealed class Node
    {
        public string Name = "";                 // segment label (folder) ; leaf uses entry name
        public string FullPath = "";             // full category path of a folder ("A/B")
        public bool IsLeaf;
        public int FilteredIndex = -1;           // leaf: index into state.Filtered ; folder: -1
        public List<Node> Folders = new();       // child folders (sorted, OrdinalIgnoreCase)
        public List<Node> Leaves  = new();        // leaf children at this depth (in input order; by name with sortLeaves)
    }

    /// <summary>Build the root node. <paramref name="items"/> is the filtered list in display order;
    /// each item supplies its filtered index, Category (nullable), and Name.
    /// Folders are created only for categories that actually contain leaves (so empty/filtered-out
    /// folders are absent). Uncategorized entries become leaves directly under the root.</summary>
    public static Node Build(IReadOnlyList<(int FilteredIndex, string? Category, string Name)> items,
                             bool foldSingleChildFolders = false, IReadOnlyList<string>? folderOrder = null, bool sortLeaves = false)
    {
        var root = new Node { Name = "" };

        // Build a temporary tree of folder nodes keyed by full path (case-insensitive).
        var folderMap = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);

        foreach (var (filteredIndex, category, name) in items)
        {
            if (string.IsNullOrEmpty(category))
            {
                // Uncategorized → leaf directly under root.
                root.Leaves.Add(new Node
                {
                    Name = name,
                    IsLeaf = true,
                    FilteredIndex = filteredIndex,
                });
                continue;
            }

            // Split category into segments.
            string[] segments = category.Split('/');
            string currentPath = "";

            // Ensure all ancestor folders exist.
            Node? parentFolder = root;
            for (int s = 0; s < segments.Length; s++)
            {
                string previousPath = currentPath;
                currentPath = s == 0 ? segments[s] : currentPath + "/" + segments[s];

                if (!folderMap.TryGetValue(currentPath, out var folderNode))
                {
                    folderNode = new Node
                    {
                        Name = segments[s],
                        FullPath = currentPath,
                        IsLeaf = false,
                    };
                    folderMap[currentPath] = folderNode;

                    // Add to the correct parent.
                    if (s == 0)
                    {
                        root.Folders.Add(folderNode);
                    }
                    else
                    {
                        var parentFolderNode = folderMap[previousPath];
                        parentFolderNode.Folders.Add(folderNode);
                    }
                }

                parentFolder = folderNode;
            }

            // The leaf goes into the last folder's Leaves list.
            // currentPath is the full category path.
            var leafParent = folderMap[currentPath];
            leafParent.Leaves.Add(new Node
            {
                Name = name,
                IsLeaf = true,
                FilteredIndex = filteredIndex,
            });
        }

        // Sort folders at every level (OrdinalIgnoreCase).
        SortFoldersRecursive(root);
        if (folderOrder is { Count: > 0 })   // ⭐ CE-4359 — the listed folders first, in that order; the rest keep their alphabetical order after them
            RankRecursive(root, folderOrder);   // ⭐ CE-4397 — an entry is a root folder's name ("demos") or a full path ("demos/air"), so a SUB-folder order is expressible too

        if (sortLeaves)   // ⭐ CE-6694 — one alphabetical list per folder: the filtered order (favourites, then recents, then names) read as several lists
            SortLeavesRecursive(root);

        if (foldSingleChildFolders)
            FoldRecursive(root);

        return root;
    }

    /// <summary>Separator shown between the segments of a folded folder row ("Platform › Land").</summary>
    public const string FoldSeparator = " › ";

    /// <summary>CE-1017: a folder whose only content is one sub-folder merges with it into ONE row
    /// (e.g. "Platform › Land › Russia" when nothing else sits on that chain), so a sparse catalog is
    /// not a ladder of one-item folders. The merged row keeps the DEEPEST folder's
    /// <see cref="Node.FullPath"/>, so reveal and open-state keys still name a real category.</summary>
    private static void FoldRecursive(Node node)
    {
        for (int i = 0; i < node.Folders.Count; i++)
        {
            var folder = node.Folders[i];
            while (folder.Leaves.Count == 0 && folder.Folders.Count == 1)
            {
                var only = folder.Folders[0];
                only.Name = folder.Name + FoldSeparator + only.Name;
                folder = only;
            }
            node.Folders[i] = folder;
            FoldRecursive(folder);
        }
    }

    /// <summary>⭐ CE-4397 — at every level the folders named in <paramref name="order"/> (by full category path, case-insensitive) come first, in that order;
    /// the others keep their alphabetical order after them. A root folder's full path is its name, so CE-4359's root-only lists behave as before.</summary>
    private static void RankRecursive(Node node, IReadOnlyList<string> order)
    {
        int Rank(Node n) { for (int i = 0; i < order.Count; i++) if (string.Equals(order[i], n.FullPath, StringComparison.OrdinalIgnoreCase)) return i; return int.MaxValue; }
        var alphabetical = new List<Node>(node.Folders);
        var ranked = new List<Node>(node.Folders);
        ranked.Sort((a, b) => { int c = Rank(a).CompareTo(Rank(b)); return c != 0 ? c : alphabetical.IndexOf(a).CompareTo(alphabetical.IndexOf(b)); });
        node.Folders = ranked;
        foreach (var folder in node.Folders) RankRecursive(folder, order);
    }

    private static void SortLeavesRecursive(Node node)
    {
        node.Leaves.Sort(static (a, b) => { int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); return c != 0 ? c : a.FilteredIndex.CompareTo(b.FilteredIndex); });
        foreach (var folder in node.Folders)
            SortLeavesRecursive(folder);
    }

    private static void SortFoldersRecursive(Node node)
    {
        node.Folders.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        foreach (var folder in node.Folders)
            SortFoldersRecursive(folder);
    }
}
