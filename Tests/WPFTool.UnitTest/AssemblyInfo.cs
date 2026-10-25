using Xunit;

// WPF 的靜態初始化（佈景資源載入、控制項建立）在多個 STA 執行緒同時進行時會互相卡死，
// 因此本測試組件停用平行測試；整體測試僅數秒，停用不影響效率
[assembly: CollectionBehavior(DisableTestParallelization = true)]