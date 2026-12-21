using System;
using System.Collections.Generic;
using UnityEditor;

namespace UnityEditorPlus.Editor.FolderStyles
{
    /// <summary>按 GUID 和名称查找规则，重复的条件优先返回列表中的第一项。</summary>
    internal sealed class FolderRuleIndex
    {
        private readonly List<(FolderRule Rule, int Order)> _rulesByName = new();
        private readonly Dictionary<string, FolderRule> _rulesByGuid = new(StringComparer.Ordinal);

        internal bool IsEmpty => _rulesByName.Count == 0 && _rulesByGuid.Count == 0;

        internal void Build(List<FolderRule> rules, bool inheritedOnly)
        {
            Clear();
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule == null || (inheritedOnly && !rule._recursive)) continue;
                if (rule._byFolder)
                {
                    if (!string.IsNullOrEmpty(rule._guid)) _rulesByGuid.TryAdd(rule._guid, rule);
                }
                else if (!string.IsNullOrEmpty(rule._name))
                {
                    _rulesByName.Add((rule, i));
                }
            }

            // 一次排序避免逐条有序插入移动整个数组。名称相同时显式保留用户的优先级。
            _rulesByName.Sort(static (left, right) =>
            {
                int order = StringComparer.OrdinalIgnoreCase.Compare(left.Rule._name, right.Rule._name);
                return order != 0 ? order : left.Order.CompareTo(right.Order);
            });
        }

        internal FolderRule FindRule(string path, string guid, int separatorIndex, int pathLength)
        {
            if (_rulesByGuid.Count > 0)
            {
                // 仅按 GUID 继承时需要向 AssetDatabase 查询父目录。
                guid ??= AssetDatabase.AssetPathToGUID(path.Substring(0, pathLength));
                if (_rulesByGuid.TryGetValue(guid, out var exact)) return exact;
            }

            // 直接比较路径中的一段，避免按层创建文件夹名和父路径字符串。
            return FindByName(path.AsSpan(separatorIndex + 1, pathLength - separatorIndex - 1));
        }

        private FolderRule FindByName(ReadOnlySpan<char> name)
        {
            FolderRule firstMatch = null;
            int lower = 0;
            int upper = _rulesByName.Count - 1;
            while (lower <= upper)
            {
                int middle = lower + (upper - lower) / 2;
                var rule = _rulesByName[middle].Rule;
                int order = name.CompareTo(rule._name.AsSpan(), StringComparison.OrdinalIgnoreCase);
                if (order == 0) firstMatch = rule;
                if (order <= 0) upper = middle - 1;
                else lower = middle + 1;
            }
            return firstMatch;
        }

        internal void Clear()
        {
            _rulesByGuid.Clear();
            _rulesByName.Clear();
        }
    }
}
