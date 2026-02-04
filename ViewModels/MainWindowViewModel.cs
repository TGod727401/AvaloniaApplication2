using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using System.Collections.ObjectModel;
using System.Threading;
using System.Timers;

namespace AvaloniaApplication2.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        // 波形数据集合
        public ObservableCollection<double> Values { get; } = new();

        // Chart 使用的 Series
        public ISeries[] Series { get; }

        private double _t = 0;

        public MainWindowViewModel()
        {
            Series = new ISeries[]
            {
                new LineSeries<double>
                {
                    Values = Values,
                    Fill = null,        // 不填充
                    GeometrySize = 0    // 不显示点
                }
            };

            // 模拟实时数据（正弦波）
            var timer = new System.Timers.Timer(30);
            timer.Elapsed += (_, _) =>
            {
                var value = System.Math.Sin(_t);
                _t += 0.1;

                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    Values.Add(value);

                    // 限制点数，形成滚动波形
                    if (Values.Count > 200)
                        Values.RemoveAt(0);
                });
            };

            timer.Start();
        }
    }
}
