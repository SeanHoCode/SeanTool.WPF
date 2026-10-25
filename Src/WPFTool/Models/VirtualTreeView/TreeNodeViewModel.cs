using System.Collections.ObjectModel;
using System.Collections.Specialized;
using SeanTool.CSharp.WPFTool;

namespace SeanTool.CSharp.WPFTool
{
    public class TreeNodeViewModel : ViewModelBase
    {
        private readonly TreeNode _sourceNode;
        private readonly TreeNodeViewModel? _sourceViewModel;
        private TreeNodeViewModel? _parent;
        private CheckType _checkType = CheckType.None;
        private bool _isExpanded;
        private bool _isCheckEnabled;

        public TreeNodeViewModel(TreeNode sourceNode, TreeNodeViewModel? parent = null)
        {
            _sourceNode = sourceNode ?? throw new ArgumentNullException(nameof(sourceNode));
            _isCheckEnabled = sourceNode.IsCheckEnabled;
            _parent = parent;
            foreach (TreeNode child in sourceNode.Children)
            {
                Children.Add(new TreeNodeViewModel(child, this));
            }

            Children.CollectionChanged += OnChildrenChanged;
        }

        private TreeNodeViewModel(TreeNodeViewModel sourceNode, IEnumerable<TreeNodeViewModel> children)
        {
            _sourceNode = sourceNode._sourceNode;
            _sourceViewModel = sourceNode;
            _isCheckEnabled = sourceNode.IsCheckEnabled;
            foreach (TreeNodeViewModel child in children)
            {
                child._parent = this;
                Children.Add(child);
            }

            Children.CollectionChanged += OnChildrenChanged;
        }

        public string Name => _sourceNode.Name;

        public object? Value => _sourceNode.Value;

        public ObservableCollection<TreeNodeViewModel> Children { get; } = [];

        internal TreeNodeViewModel SourceNode => _sourceViewModel ?? this;

        public bool IsThreeState => Children.Count > 0;

        // ponytail: IsThreeState 沒有變更通知，AddChild/RemoveFromParent（或直接操作 Children）
        // 讓節點在葉節點/父節點之間切換時，已產生的 CheckBox 容器不會更新三態顯示。
        private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
            => OnPropertyChanged(nameof(IsThreeState));

        /// <summary>
        /// 是否允許勾選此節點
        /// </summary>
        /// <remarks>
        /// false時 <see cref="CheckType"/>、<see cref="VisibleCheckType"/> 的設值會被忽略（使用者無法勾選），
        /// 且此節點不會被列入 VirtualTreeView 的 CheckedItems/CheckedValues
        /// 篩選後產生的 View 節點會轉發至原始節點（SourceNode），確保兩者狀態一致
        /// </remarks>
        public bool IsCheckEnabled
        {
            get => _sourceViewModel?.IsCheckEnabled ?? _isCheckEnabled;
            set
            {
                if (_sourceViewModel is not null)
                {
                    _sourceViewModel.IsCheckEnabled = value;
                    OnPropertyChanged();
                    return;
                }

                if (_isCheckEnabled == value)
                {
                    return;
                }

                _isCheckEnabled = value;
                OnPropertyChanged();

                // 改為不允許勾選時，重新套用限制，避免先前已勾選的狀態殘留
                if (!value)
                {
                    SetChecked(_checkType, false, true);
                }
            }
        }

        public CheckType CheckType
        {
            get => _sourceViewModel?.CheckType ?? _checkType;
            set
            {
                // 不允許勾選的節點忽略設值，避免使用者或繫結直接將其勾選
                if (!IsCheckEnabled)
                {
                    return;
                }

                if (_sourceViewModel is not null)
                {
                    _sourceViewModel.SetChecked(value, true, true);
                    NotifyCheckedTree();
                    NotifyCheckedAncestors();
                }
                else
                {
                    SetChecked(value, true, true);
                }
            }
        }

        public CheckType VisibleCheckType
        {
            get
            {
                if (_sourceViewModel is null || Children.Count == 0)
                {
                    return CheckType;
                }

                return Children.All(child => child.VisibleCheckType == CheckType.All)
                    // 不允許勾選的節點本身不會呈現為完全勾選，與 CheckType 的行為一致
                    ? (IsCheckEnabled ? CheckType.All : CheckType.HasValue)
                    : Children.All(child => child.VisibleCheckType == CheckType.None)
                        ? CheckType.None
                        : CheckType.HasValue;
            }
            set
            {
                // 不允許勾選的節點忽略設值，避免使用者或繫結直接將其勾選
                if (!IsCheckEnabled)
                {
                    return;
                }

                if (_sourceViewModel is null)
                {
                    CheckType = value;
                    return;
                }

                SetVisibleChecked(value);
                NotifyVisibleCheckedTree();
                NotifyVisibleCheckedAncestors();
            }
        }

        private void SetChecked(CheckType value, bool updateChildren, bool updateParent)
        {
            // 不允許勾選的節點本身不會進入完全勾選狀態，僅以 HasValue 反映子節點的勾選情況
            // （子節點的傳遞值不受影響，仍使用原始的 value）
            CheckType ownValue = !IsCheckEnabled && value == CheckType.All
                ? (Children.Count > 0 ? CheckType.HasValue : CheckType.None)
                : value;

            if (_checkType != ownValue)
            {
                _checkType = ownValue;
                OnPropertyChanged(nameof(CheckType));

                // ponytail: CheckBox 實際綁定的是 VisibleCheckType，只通知 CheckType
                // 會讓已經產生的子/父節點 CheckBox 容器讀不到新值（資料其實是對的，UI 沒刷新）。
                OnPropertyChanged(nameof(VisibleCheckType));
            }

            if (updateChildren)
            {
                foreach (TreeNodeViewModel child in Children)
                {
                    child.SetChecked(value == CheckType.All ? CheckType.All : CheckType.None, true, false);
                }
            }

            if (updateParent)
            {
                _parent?.UpdateCheckedFromChildren();
            }
        }

        private void SetVisibleChecked(CheckType value)
        {
            if (Children.Count == 0)
            {
                CheckType = value;
                return;
            }

            foreach (TreeNodeViewModel child in Children)
            {
                child.SetVisibleChecked(value);
            }
        }

        private void UpdateCheckedFromChildren()
        {
            CheckType value = Children.Count == 0
                ? CheckType.None
                : Children.All(child => child.CheckType == CheckType.All)
                    ? CheckType.All
                    : Children.All(child => child.CheckType == CheckType.None)
                    ? CheckType.None
                    : CheckType.HasValue;
            SetChecked(value, false, true);
        }

        private void NotifyCheckedTree()
        {
            OnPropertyChanged(nameof(CheckType));
            OnPropertyChanged(nameof(VisibleCheckType));
            foreach (TreeNodeViewModel child in Children)
            {
                child.NotifyCheckedTree();
            }
        }

        private void NotifyCheckedAncestors()
        {
            _parent?.OnPropertyChanged(nameof(CheckType));
            _parent?.OnPropertyChanged(nameof(VisibleCheckType));
            _parent?.NotifyCheckedAncestors();
        }

        private void NotifyVisibleCheckedTree()
        {
            OnPropertyChanged(nameof(VisibleCheckType));
            foreach (TreeNodeViewModel child in Children)
            {
                child.NotifyVisibleCheckedTree();
            }
        }

        private void NotifyVisibleCheckedAncestors()
        {
            _parent?.OnPropertyChanged(nameof(VisibleCheckType));
            _parent?.NotifyVisibleCheckedAncestors();
        }

        public bool IsExpanded
        {
            get => _sourceViewModel?.IsExpanded ?? _isExpanded;
            set
            {
                if (_sourceViewModel is not null)
                {
                    _sourceViewModel.IsExpanded = value;
                    OnPropertyChanged();
                }
                else
                {
                    if (_isExpanded == value)
                    {
                        return;
                    }

                    _isExpanded = value;
                    OnPropertyChanged();
                }
            }
        }

        public TreeNodeViewModel AddChild(string name, object? value = null, bool isCheckEnabled = true)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            TreeNodeViewModel sourceNode = SourceNode;
            TreeNodeViewModel child = new(new TreeNode(name, value: value, isCheckEnabled: isCheckEnabled), sourceNode);
            sourceNode.Children.Add(child);
            sourceNode.UpdateCheckedFromChildren();
            return child;
        }

        public bool RemoveFromParent()
        {
            TreeNodeViewModel sourceNode = SourceNode;
            TreeNodeViewModel? parent = sourceNode._parent;
            bool removed = parent?.Children.Remove(sourceNode) == true;
            if (removed)
            {
                parent!.UpdateCheckedFromChildren();
            }

            return removed;
        }

        public static TreeNodeViewModel CreateView(TreeNodeViewModel sourceNode, IEnumerable<TreeNodeViewModel> children)
        {
            return new TreeNodeViewModel(sourceNode, children);
        }
    }
}
