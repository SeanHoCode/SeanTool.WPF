using System.Collections.ObjectModel;

namespace SeanTool.CSharp.WPFTool
{
    /// <summary>
    /// 樹的節點
    /// </summary>
    public class TreeNode
    {
        /// <summary>
        /// 建構子
        /// </summary>
        /// <param name="name">節點名稱</param>
        /// <param name="children">子節點集合</param>
        /// <param name="value">節點值</param>
        /// <param name="isCheckEnabled">是否允許勾選此節點，預設為true</param>
        public TreeNode(string name = "", IEnumerable<TreeNode>? children = null, object? value = null, bool isCheckEnabled = true)
        {
            Name = name;
            Value = value;
            IsCheckEnabled = isCheckEnabled;
            if (children is not null) { foreach (TreeNode child in children) { Children.Add(child); } }
        }

        /// <summary>
        /// 節點名稱
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 節點值
        /// </summary>
        public object? Value { get; }

        /// <summary>
        /// 是否允許勾選此節點
        /// </summary>
        /// <remarks>false時此節點不會被使用者勾選，也不會被視為已勾選項目（例如僅允許勾選檔案、不允許勾選資料夾）</remarks>
        public bool IsCheckEnabled { get; }

        /// <summary>
        /// 子節點
        /// </summary>
        public ObservableCollection<TreeNode> Children { get; } = [];
    }
}
