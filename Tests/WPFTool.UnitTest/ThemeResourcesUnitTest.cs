using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace SeanTool.CSharp.WPFTool.Test
{
    /// <summary>
    /// 佈景主題資源單元測試集合
    /// 驗證外部應用程式可透過 pack URI 直接合併 WPFTool 的 Styles/Theme.xaml
    /// （外部消費是以組件名稱 WPFTool 解析，而非套件名稱 SeanTool.CSharp.WPFTool）
    /// </summary>
    public class ThemeResourcesUnitTest
    {
        /// <summary>
        /// 外部應用程式合併佈景主題時所使用的 pack URI
        /// </summary>
        private const string ThemeUri = "pack://application:,,,/WPFTool;component/Styles/Theme.xaml";

        /// <summary>
        /// 測試：Theme.xaml 可由 pack URI 載入，且內含的 WPF-UI 佈景與覆寫樣式皆可解析
        /// </summary>
        [Fact(DisplayName = "Theme.xaml：可透過 pack URI 載入並解析樣式")]
        public void Theme_LoadedFromPackUri_ResolvesStyles()
        {
            RunOnStaThread(() =>
            {
                ResourceDictionary theme = new() { Source = new Uri(ThemeUri) };

                // WPF-UI 的 ThemesDictionary/ControlsDictionary 有被合併進來
                Assert.NotNull(theme["TextFillColorPrimaryBrush"]);
                Assert.NotNull(theme["DefaultButtonStyle"]);

                // 本專案覆寫的隱式樣式（Button/TextBlock/CheckBox）可被外部應用程式套用
                Assert.IsType<Style>(theme[typeof(Button)]);
                Assert.IsType<Style>(theme[typeof(TextBlock)]);
                Assert.IsType<Style>(theme[typeof(CheckBox)]);
            });
        }

        /// <summary>
        /// 測試：Theme.xaml 合併的 WPFUICheckBox.xaml 使用絕對 pack URI，外部合併時仍可解析
        /// </summary>
        [Fact(DisplayName = "Theme.xaml：CheckBox 覆寫樣式取自 WPFUICheckBox.xaml")]
        public void Theme_CheckBoxStyle_ComesFromOverrideDictionary()
        {
            RunOnStaThread(() =>
            {
                ResourceDictionary checkBoxStyles = new()
                {
                    Source = new Uri("pack://application:,,,/WPFTool;component/Styles/WPFUICheckBox.xaml")
                };

                Style overrideStyle = (Style)checkBoxStyles[typeof(CheckBox)];
                ResourceDictionary theme = new() { Source = new Uri(ThemeUri) };
                Style themeStyle = (Style)theme[typeof(CheckBox)];

                Assert.Equal(overrideStyle.Setters.Count, themeStyle.Setters.Count);
            });
        }

        /// <summary>
        /// 於 STA 執行緒執行測試動作（WPF 資源僅能在 STA 執行緒載入）
        /// </summary>
        /// <param name="action">測試動作</param>
        private static void RunOnStaThread(Action action)
        {
            Exception? exception = null;

            Thread thread = new(() =>
            {
                try
                {
                    // 讀取 Application 的靜態成員以觸發其靜態建構式註冊 pack URI 的 WebRequest 工廠
                    // （不建立 Application 執行個體，避免測試程序結束時的關閉死結）
                    _ = Application.ResourceAssembly;

                    action();
                }
                catch (Exception ex)
                {
                    exception = ex;
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (exception != null)
                throw exception;
        }
    }
}