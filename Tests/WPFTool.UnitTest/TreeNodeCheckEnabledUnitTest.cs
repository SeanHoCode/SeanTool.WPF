using Xunit;

namespace SeanTool.CSharp.WPFTool.Test
{
    /// <summary>
    /// TreeNodeViewModel 逐節點勾選開關(IsCheckEnabled)單元測試集合
    /// 驗證不允許勾選的節點不會被使用者勾選、不會因 CheckType 傳遞而被勾選，
    /// 以及篩選後產生的 View 節點與原始節點(SourceNode)的狀態一致性
    /// </summary>
    public class TreeNodeCheckEnabledUnitTest
    {
        /// <summary>
        /// 建立「資料夾(不可勾選) + 兩個檔案(可勾選)」的測試樹
        /// </summary>
        private static TreeNodeViewModel CreateFolderWithFiles()
        {
            TreeNode folder = new(
                "folder",
                [
                    new TreeNode("a.txt", value: "a"),
                    new TreeNode("b.txt", value: "b")
                ],
                value: "folder",
                isCheckEnabled: false);

            return new TreeNodeViewModel(folder);
        }

        /// <summary>
        /// 測試：IsCheckEnabled - 預設為 true，並由 TreeNode 的設定帶入 ViewModel
        /// </summary>
        [Fact(DisplayName = "IsCheckEnabled：由 TreeNode 帶入，預設為 true")]
        public void IsCheckEnabled_ComesFromTreeNode()
        {
            TreeNodeViewModel folder = CreateFolderWithFiles();

            Assert.False(folder.IsCheckEnabled);
            Assert.All(folder.Children, child => Assert.True(child.IsCheckEnabled));
        }

        /// <summary>
        /// 測試：CheckType/VisibleCheckType - 直接對不可勾選的節點設值會被忽略
        /// </summary>
        [Fact(DisplayName = "IsCheckEnabled=false：直接設定勾選狀態會被忽略")]
        public void CheckType_OnDisabledNode_IgnoresDirectSet()
        {
            TreeNodeViewModel folder = CreateFolderWithFiles();

            folder.CheckType = CheckType.All;
            Assert.Equal(CheckType.None, folder.CheckType);
            Assert.All(folder.Children, child => Assert.Equal(CheckType.None, child.CheckType));

            folder.VisibleCheckType = CheckType.All;
            Assert.Equal(CheckType.None, folder.CheckType);
        }

        /// <summary>
        /// 測試：CheckType 傳遞 - 子節點全部勾選時，不可勾選的父節點不會變成完全勾選(僅為 HasValue)
        /// </summary>
        [Fact(DisplayName = "IsCheckEnabled=false：子節點全選不會讓父節點被勾選")]
        public void CheckType_OnDisabledParent_DoesNotBecomeAllWhenChildrenChecked()
        {
            TreeNodeViewModel folder = CreateFolderWithFiles();

            foreach (TreeNodeViewModel child in folder.Children)
            {
                child.CheckType = CheckType.All;
            }

            Assert.All(folder.Children, child => Assert.Equal(CheckType.All, child.CheckType));
            Assert.Equal(CheckType.HasValue, folder.CheckType);
            Assert.NotEqual(CheckType.All, folder.VisibleCheckType);
        }

        /// <summary>
        /// 測試：CheckType 傳遞 - 由可勾選的祖先往下傳遞時，子孫節點仍會被勾選，
        /// 但中間不可勾選的節點本身不會變成完全勾選
        /// </summary>
        [Fact(DisplayName = "IsCheckEnabled=false：不阻斷往下傳遞，但自身不被勾選")]
        public void CheckType_CascadeFromEnabledAncestor_SkipsDisabledNodeOnly()
        {
            TreeNode root = new(
                "root",
                [
                    new TreeNode(
                        "folder",
                        [new TreeNode("a.txt", value: "a")],
                        value: "folder",
                        isCheckEnabled: false)
                ],
                value: "root");
            TreeNodeViewModel rootViewModel = new(root);

            rootViewModel.CheckType = CheckType.All;

            TreeNodeViewModel folder = rootViewModel.Children[0];
            Assert.Equal(CheckType.All, folder.Children[0].CheckType);
            Assert.Equal(CheckType.HasValue, folder.CheckType);
            Assert.Equal(CheckType.All, rootViewModel.CheckType);
        }

        /// <summary>
        /// 測試：IsCheckEnabled - 由 true 改為 false 時，既有的勾選狀態會被重新套用限制
        /// </summary>
        [Fact(DisplayName = "IsCheckEnabled：改為 false 時清除既有勾選狀態")]
        public void IsCheckEnabled_SetToFalse_ReappliesRestriction()
        {
            TreeNode leaf = new("a.txt", value: "a");
            TreeNodeViewModel leafViewModel = new(leaf) { CheckType = CheckType.All };

            leafViewModel.IsCheckEnabled = false;

            Assert.Equal(CheckType.None, leafViewModel.CheckType);
        }

        /// <summary>
        /// 測試：篩選後的 View 節點 - IsCheckEnabled 與原始節點(SourceNode)共用同一份狀態
        /// </summary>
        [Fact(DisplayName = "View 節點：IsCheckEnabled 與 SourceNode 一致")]
        public void IsCheckEnabled_OnViewNode_SharesSourceNodeState()
        {
            TreeNodeViewModel folder = CreateFolderWithFiles();
            TreeNodeViewModel fileSource = folder.Children[0];
            TreeNodeViewModel folderView = TreeNodeViewModel.CreateView(
                folder,
                [TreeNodeViewModel.CreateView(fileSource, [])]);
            TreeNodeViewModel fileView = folderView.Children[0];

            Assert.False(folderView.IsCheckEnabled);
            Assert.True(fileView.IsCheckEnabled);

            // View 節點的設值會轉發寫回 SourceNode
            fileView.IsCheckEnabled = false;
            Assert.False(fileSource.IsCheckEnabled);

            // 不可勾選的 View 節點同樣不接受設值
            folderView.CheckType = CheckType.All;
            Assert.Equal(CheckType.None, folder.CheckType);
        }

        /// <summary>
        /// 測試：VirtualTreeViewViewModel - 不可勾選的節點不會出現在 CheckedItems/CheckedValues
        /// </summary>
        [Fact(DisplayName = "CheckedItems：不包含不可勾選的節點")]
        public void CheckedItems_ExcludeDisabledNodes()
        {
            TreeNodeViewModel folder = CreateFolderWithFiles();
            VirtualTreeViewViewModel viewModel = new() { ItemsSource = [folder] };

            foreach (TreeNodeViewModel child in folder.Children)
            {
                child.CheckType = CheckType.All;
            }

            Assert.DoesNotContain(folder, viewModel.CheckedItems);
            Assert.Equal(["a", "b"], viewModel.CheckedValues);
        }
    }
}