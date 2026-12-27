#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AssignNumberedNames
{
    const string MenuPath = "GameObject/Assign numbered names";
    const string UndoName = "Assign numbered names";
    const int MenuPriority = 0;
    const int MaxParentsListedInDialog = 10;

    static bool isScheduled;

    // The Hierarchy context menu invokes GameObject/ menu items once per selected object.
    // Each invocation would process the whole selection again, so collapse them into a single run.
    [MenuItem(MenuPath, false, MenuPriority)]
    static void Execute()
    {
        if (isScheduled)
            return;

        isScheduled = true;
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        isScheduled = false;

        Transform[] parents = GetTargetParents();
        if (parents.Length == 0)
            return;

        if (!EditorUtility.DisplayDialog(UndoName, BuildConfirmationMessage(parents), "Rename", "Cancel"))
            return;

        Undo.SetCurrentGroupName(UndoName);
        int undoGroup = Undo.GetCurrentGroup();

        foreach (Transform parent in parents)
            RenameChildren(parent);

        Undo.CollapseUndoOperations(undoGroup);
    }

    [MenuItem(MenuPath, true, MenuPriority)]
    static bool Validate()
    {
        return GetTargetParents().Length > 0;
    }

    static Transform[] GetTargetParents()
    {
        return Selection.GetTransforms(SelectionMode.Editable | SelectionMode.ExcludePrefab)
            .Where(t => t.childCount > 0)
            .ToArray();
    }

    static void RenameChildren(Transform parent)
    {
        string baseName = parent.GetChild(0).name;
        int childCount = parent.childCount;

        GameObject[] children = new GameObject[childCount];
        for (int i = 0; i < childCount; i++)
            children[i] = parent.GetChild(i).gameObject;

        Undo.RecordObjects(children, UndoName);

        for (int i = 0; i < childCount; i++)
            children[i].name = NumberedName(baseName, i + 1);
    }

    static string NumberedName(string baseName, int number)
    {
        return $"{baseName} {number}";
    }

    static string BuildConfirmationMessage(IReadOnlyList<Transform> parents)
    {
        if (parents.Count == 1)
        {
            Transform parent = parents[0];
            return $"This will rename all {parent.childCount} children of \"{parent.name}\" to {DescribeRange(parent)}.";
        }

        StringBuilder message = new StringBuilder();
        message.AppendLine($"This will rename all children of the {parents.Count} selected objects:");
        message.AppendLine();

        int listed = Mathf.Min(parents.Count, MaxParentsListedInDialog);
        for (int i = 0; i < listed; i++)
            message.AppendLine($"\"{parents[i].name}\" ({parents[i].childCount}): {DescribeRange(parents[i])}");

        if (parents.Count > listed)
            message.AppendLine($"…and {parents.Count - listed} more.");

        return message.ToString().TrimEnd();
    }

    static string DescribeRange(Transform parent)
    {
        string baseName = parent.GetChild(0).name;
        int childCount = parent.childCount;

        string first = $"\"{NumberedName(baseName, 1)}\"";
        if (childCount == 1)
            return first;

        return $"{first} … \"{NumberedName(baseName, childCount)}\"";
    }
}
#endif
