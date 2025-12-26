using RunPlcNet.Application.Modbus;
using RunPlcNet.Application.Run;
using RunPlcNet.Application.Repositories;
using RunPlcNet.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace RunPlcNet.App;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly IPlcInfoRepository _plcInfoRepository;
    private readonly IPlcAddrRepository _plcAddrRepository;
    private readonly IModbusService _modbusService;
    private readonly IPlcRunRepository _plcRunRepository;
    private readonly PlcRunExecutor _plcRunExecutor;

    private CancellationTokenSource? _runCts;

    private CancellationTokenSource? _realtimeCts;
    private Task? _realtimeTask;

    private readonly ObservableCollection<RunDetailRow> _runDetails = new ObservableCollection<RunDetailRow>();
    private List<AddrOption> _runDetailAddrOptions = new List<AddrOption>();

    private readonly ObservableCollection<RealtimeRow> _realtimeRows = new ObservableCollection<RealtimeRow>();

    public ObservableCollection<PlcInfo> PlcInfos { get; } = new ObservableCollection<PlcInfo>();
    public ObservableCollection<PlcAddr> PlcAddrs { get; } = new ObservableCollection<PlcAddr>();
    public ObservableCollection<PlcRun> PlcRuns { get; } = new ObservableCollection<PlcRun>();

    public ObservableCollection<RunDetailRow> RunDetails => _runDetails;

    public ObservableCollection<RealtimeRow> RealtimeRows => _realtimeRows;

    public MainWindow(
        IPlcInfoRepository plcInfoRepository,
        IPlcAddrRepository plcAddrRepository,
        IModbusService modbusService,
        IPlcRunRepository plcRunRepository,
        PlcRunExecutor plcRunExecutor)
    {
        _plcInfoRepository = plcInfoRepository;
        _plcAddrRepository = plcAddrRepository;
        _modbusService = modbusService;
        _plcRunRepository = plcRunRepository;
        _plcRunExecutor = plcRunExecutor;

        InitializeComponent();
        DataContext = this;
        Loaded += (_, _) => _ = ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            StatusText.Text = "加载中...";

            var list = await _plcInfoRepository.GetAllAsync();

            PlcInfos.Clear();
            foreach (var item in list)
            {
                PlcInfos.Add(item);
            }

            StatusText.Text = $"共 {PlcInfos.Count} 条";

            PlcSelect.ItemsSource = PlcInfos;
            if (PlcSelect.SelectedItem == null && PlcInfos.Count > 0)
            {
                PlcSelect.SelectedIndex = 0;
            }

            RunDetailPlcSelect.ItemsSource = PlcInfos;
            if (RunDetailPlcSelect.SelectedItem == null && PlcInfos.Count > 0)
            {
                RunDetailPlcSelect.SelectedIndex = 0;
            }

            RealtimePlcSelect.ItemsSource = PlcInfos;
            if (RealtimePlcSelect.SelectedItem == null && PlcInfos.Count > 0)
            {
                RealtimePlcSelect.SelectedIndex = 0;
            }

            await ReloadAddrsAsync();
            await ReloadRunsAsync();

            await ReloadRunDetailAddrOptionsAsync();

            await ReloadRunDetailsFromSelectedAsync();

            await ReloadRealtimeRowsFromSelectedPlcAsync();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
    }

    private async Task ReloadRunsAsync()
    {
        try
        {
            RunStatusText.Text = "加载中...";
            var list = await _plcRunRepository.GetAllAsync();

            PlcRuns.Clear();
            foreach (var item in list)
            {
                PlcRuns.Add(item);
            }

            RunSelect.ItemsSource = PlcRuns;
            if (RunSelect.SelectedItem == null && PlcRuns.Count > 0)
            {
                RunSelect.SelectedIndex = 0;
            }

            RunStatusText.Text = $"共 {PlcRuns.Count} 条";
        }
        catch (Exception ex)
        {
            RunStatusText.Text = ex.Message;
        }
    }

    private int? GetSelectedPlcInfoId()
    {
        if (PlcSelect.SelectedItem is PlcInfo plc && plc.Id > 0)
        {
            return plc.Id;
        }
        return null;
    }

    private int GetSelectedAddrType()
    {
        if (AddrTypeCombo.SelectedItem is ComboBoxItem item)
        {
            var tag = item.Tag?.ToString();
            if (int.TryParse(tag, out var v))
            {
                return v;
            }
        }
        return 1;
    }

    private async Task ReloadAddrsAsync()
    {
        var plcInfoId = GetSelectedPlcInfoId();
        if (plcInfoId == null)
        {
            PlcAddrs.Clear();
            AddrStatusText.Text = "请选择PLC";
            return;
        }

        try
        {
            AddrStatusText.Text = "加载中...";
            var list = await _plcAddrRepository.GetByPlcInfoIdAsync(plcInfoId.Value);
            PlcAddrs.Clear();
            foreach (var item in list)
            {
                PlcAddrs.Add(item);
            }

            AddrStatusText.Text = $"共 {PlcAddrs.Count} 条";
        }
        catch (Exception ex)
        {
            AddrStatusText.Text = ex.Message;
        }
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        await ReloadAsync();
    }

    private async void AddBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var ip = IpText.Text?.Trim() ?? string.Empty;
            var portStr = PortText.Text?.Trim() ?? string.Empty;
            if (!int.TryParse(portStr, out var port))
            {
                MessageBox.Show("端口号不合法");
                return;
            }

            await _plcInfoRepository.AddAsync(ip, port);
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void DeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        var selected = PlcGrid.SelectedItem as PlcInfo;
        if (selected == null)
        {
            return;
        }

        var ok = MessageBox.Show($"确定删除 PLC：{selected.IpAddr}:{selected.PortNo} 吗？", "确认删除", MessageBoxButton.OKCancel) == MessageBoxResult.OK;
        if (!ok)
        {
            return;
        }

        try
        {
            await _plcInfoRepository.DeleteByIdAsync(selected.Id);
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void PlcSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        await ReloadAddrsAsync();
    }

    private async void AddrRefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        await ReloadAddrsAsync();
    }

    private async void AddrAddBtn_Click(object sender, RoutedEventArgs e)
    {
        var plcInfoId = GetSelectedPlcInfoId();
        if (plcInfoId == null)
        {
            MessageBox.Show("请选择PLC");
            return;
        }

        var offsetStr = AddrOffsetText.Text?.Trim() ?? string.Empty;
        if (!int.TryParse(offsetStr, out var plcNo))
        {
            MessageBox.Show("offset 不合法");
            return;
        }

        var name = AddrNameText.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("名称不能为空");
            return;
        }

        var type = GetSelectedAddrType();
        try
        {
            await _plcAddrRepository.AddAsync(plcInfoId.Value, plcNo, name, type);
            await ReloadAddrsAsync();
            await ReloadRunDetailAddrOptionsAsync();
            await ReloadRealtimeRowsFromSelectedPlcAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void AddrDeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (AddrGrid.SelectedItem is not PlcAddr addr)
        {
            return;
        }

        var ok = MessageBox.Show($"确定删除点位：offset={addr.PlcNo}，名称={addr.Name} 吗？", "确认删除", MessageBoxButton.OKCancel) == MessageBoxResult.OK;
        if (!ok)
        {
            return;
        }

        try
        {
            await _plcAddrRepository.DeleteByIdAsync(addr.Id);
            await ReloadAddrsAsync();
            await ReloadRunDetailAddrOptionsAsync();
            await ReloadRealtimeRowsFromSelectedPlcAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private bool TryGetSelectedPlcConn(out string ipAddr, out int portNo)
    {
        ipAddr = string.Empty;
        portNo = 0;
        if (PlcSelect.SelectedItem is not PlcInfo plc)
        {
            return false;
        }

        ipAddr = plc.IpAddr;
        portNo = plc.PortNo;
        return !string.IsNullOrWhiteSpace(ipAddr) && portNo > 0;
    }

    private bool TryPromptText(string title, string prompt, string defaultValue, out string value)
    {
        value = defaultValue;

        var win = new Window
        {
            Title = title,
            Width = 420,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Owner = this
        };

        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 8) });
        var tb = new TextBox { Text = defaultValue };
        panel.Children.Add(tb);
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var okBtn = new Button { Content = "确定", Width = 80, Margin = new Thickness(0, 0, 8, 0) };
        var cancelBtn = new Button { Content = "取消", Width = 80 };
        btnPanel.Children.Add(okBtn);
        btnPanel.Children.Add(cancelBtn);
        panel.Children.Add(btnPanel);
        win.Content = panel;

        okBtn.Click += (_, _) => { win.DialogResult = true; win.Close(); };
        cancelBtn.Click += (_, _) => { win.DialogResult = false; win.Close(); };

        var result = win.ShowDialog() == true;
        if (!result)
        {
            return false;
        }

        value = tb.Text?.Trim() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private bool TryPromptShort(string title, string prompt, short defaultValue, out short value)
    {
        value = defaultValue;
        if (!TryPromptText(title, prompt, defaultValue.ToString(), out var txt))
        {
            return false;
        }

        if (!short.TryParse(txt, out value))
        {
            MessageBox.Show("输入值不合法");
            return false;
        }

        return true;
    }

    private async void AddrReadBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedPlcConn(out var ipAddr, out var portNo))
        {
            MessageBox.Show("请选择PLC");
            return;
        }

        var addr = (sender as FrameworkElement)?.DataContext as PlcAddr;
        if (addr == null)
        {
            return;
        }

        try
        {
            AddrStatusText.Text = "读取中...";
            var v = await _modbusService.ReadHoldingRegisterShortAsync(ipAddr, portNo, addr.PlcNo);
            AddrStatusText.Text = $"读 offset={addr.PlcNo} => {v}";
            MessageBox.Show($"读取成功：offset={addr.PlcNo}\n值={v}");
        }
        catch (Exception ex)
        {
            AddrStatusText.Text = ex.Message;
            MessageBox.Show(ex.Message);
        }
    }

    private async void AddrWriteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedPlcConn(out var ipAddr, out var portNo))
        {
            MessageBox.Show("请选择PLC");
            return;
        }

        var addr = (sender as FrameworkElement)?.DataContext as PlcAddr;
        if (addr == null)
        {
            return;
        }

        if (!TryPromptShort("写入点位", $"请输入写入值（offset={addr.PlcNo}）", 0, out var value))
        {
            return;
        }

        try
        {
            AddrStatusText.Text = "写入中...";
            await _modbusService.WriteSingleRegisterShortAsync(ipAddr, portNo, addr.PlcNo, value);
            AddrStatusText.Text = $"写 offset={addr.PlcNo} <= {value} (OK)";
            MessageBox.Show($"写入成功：offset={addr.PlcNo}\n值={value}");
        }
        catch (Exception ex)
        {
            AddrStatusText.Text = ex.Message;
            MessageBox.Show(ex.Message);
        }
    }

    private async void RunRefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        await ReloadRunsAsync();
        await ReloadRunDetailsFromSelectedAsync();
    }

    private async void RunStartBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_runCts != null)
        {
            MessageBox.Show("已经有一个运行任务正在执行");
            return;
        }

        if (RunSelect.SelectedItem is not PlcRun run)
        {
            MessageBox.Show("请选择组合");
            return;
        }

        var loopStr = RunLoopCountText.Text?.Trim() ?? string.Empty;
        if (!int.TryParse(loopStr, out var loopCount) || loopCount <= 0)
        {
            MessageBox.Show("循环次数不合法（必须为 >= 1 的整数）");
            return;
        }

        RunLogText.Clear();
        RunStatusText.Text = "执行中...";
        RunStartBtn.IsEnabled = false;
        RunStopBtn.IsEnabled = true;

        _runCts = new CancellationTokenSource();
        var progress = new Progress<string>(line =>
        {
            RunLogText.AppendText(line + Environment.NewLine);
            RunLogText.ScrollToEnd();
        });

        try
        {
            await _plcRunExecutor.ExecuteAsync(run.Id, loopCount, progress, _runCts.Token);
            RunStatusText.Text = "执行完成";
        }
        catch (OperationCanceledException)
        {
            RunStatusText.Text = "已停止";
        }
        catch (Exception ex)
        {
            RunStatusText.Text = "执行失败";
            MessageBox.Show(ex.Message);
        }
        finally
        {
            _runCts.Dispose();
            _runCts = null;
            RunStartBtn.IsEnabled = true;
            RunStopBtn.IsEnabled = false;
        }
    }

    private void RunStopBtn_Click(object sender, RoutedEventArgs e)
    {
        _runCts?.Cancel();
    }

    private async void RunSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        await ReloadRunDetailsFromSelectedAsync();
    }

    private async void RunAddBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!TryPromptText("新增组合", "请输入组合名称", string.Empty, out var name))
        {
            return;
        }

        try
        {
            var created = await _plcRunRepository.AddAsync(name);
            await ReloadRunsAsync();

            RunSelect.SelectedItem = PlcRuns.FirstOrDefault(x => x.Id == created.Id);
            _runDetails.Clear();
            MessageBox.Show("组合已创建，请添加明细并点击【保存明细】");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void RunDeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (RunSelect.SelectedItem is not PlcRun run)
        {
            MessageBox.Show("请选择组合");
            return;
        }

        var ok = MessageBox.Show($"确定删除组合：{run.Name} 吗？", "确认删除", MessageBoxButton.OKCancel) == MessageBoxResult.OK;
        if (!ok)
        {
            return;
        }

        try
        {
            await _plcRunRepository.DeleteByIdAsync(run.Id);
            await ReloadRunsAsync();
            _runDetails.Clear();
            await ReloadRunDetailsFromSelectedAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task ReloadRunDetailAddrOptionsAsync()
    {
        try
        {
            if (RunDetailPlcSelect.SelectedItem is not PlcInfo plc || plc.Id <= 0)
            {
                _runDetailAddrOptions = new List<AddrOption>();
                RunDetailAddrSelect.ItemsSource = _runDetailAddrOptions;
                return;
            }

            var list = await _plcAddrRepository.GetByPlcInfoIdAsync(plc.Id);
            _runDetailAddrOptions = list
                .Select(a => new AddrOption
                {
                    PlcAddrId = a.Id,
                    Addr = a,
                    Display = $"{a.PlcNo} - {a.Name}"
                })
                .OrderBy(x => x.Display)
                .ToList();

            RunDetailAddrSelect.ItemsSource = _runDetailAddrOptions;
            if (RunDetailAddrSelect.SelectedItem == null && _runDetailAddrOptions.Count > 0)
            {
                RunDetailAddrSelect.SelectedIndex = 0;
            }
        }
        catch
        {
            _runDetailAddrOptions = new List<AddrOption>();
            RunDetailAddrSelect.ItemsSource = _runDetailAddrOptions;
        }
    }

    private async Task ReloadRunDetailsFromSelectedAsync()
    {
        _runDetails.Clear();
        if (RunSelect.SelectedItem is not PlcRun run)
        {
            return;
        }

        var full = await _plcRunRepository.GetByIdWithDetailsAsync(run.Id);
        if (full?.Details == null)
        {
            return;
        }

        foreach (var d in full.Details.OrderBy(x => x.SortNo))
        {
            var addr = d.PlcAddr;
            var plc = addr?.PlcInfo;

            _runDetails.Add(new RunDetailRow
            {
                SortNo = d.SortNo,
                PlcAddrId = d.PlcAddrId,
                Offset = addr?.PlcNo ?? 0,
                AddrName = addr?.Name ?? string.Empty,
                PlcEndpoint = plc == null ? string.Empty : $"{plc.IpAddr}:{plc.PortNo}",
                AddrType = addr?.Type ?? 0,
                PlcValue = d.PlcValue,
                TimeOutSecond = d.TimeOutSecond
            });
        }

        RecalculateRunDetailSort();
    }

    private async void RunDetailPlcSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        await ReloadRunDetailAddrOptionsAsync();
    }

    private void RecalculateRunDetailSort()
    {
        for (var i = 0; i < _runDetails.Count; i++)
        {
            _runDetails[i].SortNo = i + 1;
        }

        RunDetailGrid?.Items.Refresh();
    }

    private void RunDetailAddBtn_Click(object sender, RoutedEventArgs e)
    {
        if (RunSelect.SelectedItem is not PlcRun)
        {
            MessageBox.Show("请先选择组合");
            return;
        }

        if (RunDetailAddrSelect.SelectedItem is not AddrOption opt)
        {
            MessageBox.Show("请选择点位");
            return;
        }

        if (RunDetailPlcSelect.SelectedItem is not PlcInfo plc)
        {
            MessageBox.Show("请选择PLC");
            return;
        }

        _runDetails.Add(new RunDetailRow
        {
            SortNo = _runDetails.Count + 1,
            PlcAddrId = opt.PlcAddrId,
            Offset = opt.Addr?.PlcNo ?? 0,
            AddrName = opt.Addr?.Name ?? string.Empty,
            PlcEndpoint = $"{plc.IpAddr}:{plc.PortNo}",
            AddrType = opt.Addr?.Type ?? 0,
            PlcValue = 0,
            TimeOutSecond = 60
        });

        RecalculateRunDetailSort();
    }

    private void RunDetailDeleteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (RunDetailGrid.SelectedItem is RunDetailRow row)
        {
            _runDetails.Remove(row);
            RecalculateRunDetailSort();
        }
    }

    private void RunDetailMoveUpBtn_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not RunDetailRow row)
        {
            return;
        }

        var idx = _runDetails.IndexOf(row);
        if (idx <= 0)
        {
            return;
        }

        _runDetails.Move(idx, idx - 1);
        RecalculateRunDetailSort();
    }

    private void RunDetailMoveDownBtn_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not RunDetailRow row)
        {
            return;
        }

        var idx = _runDetails.IndexOf(row);
        if (idx < 0 || idx >= _runDetails.Count - 1)
        {
            return;
        }

        _runDetails.Move(idx, idx + 1);
        RecalculateRunDetailSort();
    }

    private async void RunDetailSaveBtn_Click(object sender, RoutedEventArgs e)
    {
        if (RunSelect.SelectedItem is not PlcRun run)
        {
            MessageBox.Show("请选择组合");
            return;
        }

        try
        {
            RunDetailGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            RunDetailGrid.CommitEdit(DataGridEditingUnit.Row, true);
            RecalculateRunDetailSort();

            foreach (var row in _runDetails)
            {
                if (row.PlcAddrId <= 0)
                {
                    MessageBox.Show("明细点位不能为空");
                    return;
                }

                if (row.TimeOutSecond <= 0)
                {
                    MessageBox.Show("超时不合法（必须为 >= 1 的整数）");
                    return;
                }
            }

            var details = _runDetails
                .OrderBy(x => x.SortNo)
                .Select(x => new PlcRunDetail
                {
                    PlcRunId = run.Id,
                    PlcAddrId = x.PlcAddrId,
                    SortNo = x.SortNo,
                    PlcValue = x.PlcValue,
                    TimeOutSecond = x.TimeOutSecond
                })
                .ToList();

            await _plcRunRepository.ReplaceDetailsAsync(run.Id, details);
            await ReloadRunDetailsFromSelectedAsync();
            MessageBox.Show("保存成功");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async Task ReloadRealtimeRowsFromSelectedPlcAsync()
    {
        await Dispatcher.InvokeAsync(() =>
        {
            RealtimeStatusText.Text = string.Empty;
        });

        if (RealtimePlcSelect.SelectedItem is not PlcInfo plc || plc.Id <= 0)
        {
            _realtimeRows.Clear();
            await Dispatcher.InvokeAsync(() =>
            {
                RealtimeStatusText.Text = "请选择PLC";
            });
            return;
        }

        try
        {
            var list = await _plcAddrRepository.GetByPlcInfoIdAsync(plc.Id);
            _realtimeRows.Clear();
            foreach (var a in list.OrderBy(x => x.PlcNo))
            {
                _realtimeRows.Add(new RealtimeRow
                {
                    Offset = a.PlcNo,
                    Name = a.Name,
                    PlcEndpoint = $"{plc.IpAddr}:{plc.PortNo}",
                    AddrType = a.Type,
                    RealTimeValueText = string.Empty,
                    IsFailed = false
                });
            }

            await Dispatcher.InvokeAsync(() =>
            {
                RealtimeStatusText.Text = $"共 {_realtimeRows.Count} 条";
            });
        }
        catch (Exception ex)
        {
            _realtimeRows.Clear();
            await Dispatcher.InvokeAsync(() =>
            {
                RealtimeStatusText.Text = ex.Message;
            });
        }
    }

    private async void RealtimePlcSelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        await RealtimeStopInternalAsync();
        await ReloadRealtimeRowsFromSelectedPlcAsync();
    }

    private async void RealtimeStartBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_realtimeCts != null)
        {
            return;
        }

        if (RealtimePlcSelect.SelectedItem is not PlcInfo plc || plc.Id <= 0)
        {
            RealtimeStatusText.Text = "请选择PLC";
            return;
        }

        if (_realtimeRows.Count == 0)
        {
            await ReloadRealtimeRowsFromSelectedPlcAsync();
        }

        RealtimeStartBtn.IsEnabled = false;
        RealtimeStopBtn.IsEnabled = true;
        RealtimeStatusText.Text = "读取中...";

        _realtimeCts = new CancellationTokenSource();
        var token = _realtimeCts.Token;
        _realtimeTask = Task.Run(() => RealtimeLoopAsync(plc, token), token);
        await Task.CompletedTask;
    }

    private async void RealtimeStopBtn_Click(object sender, RoutedEventArgs e)
    {
        await RealtimeStopInternalAsync();
    }

    private async Task RealtimeStopInternalAsync()
    {
        var cts = _realtimeCts;
        if (cts == null)
        {
            RealtimeStartBtn.IsEnabled = true;
            RealtimeStopBtn.IsEnabled = false;
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch
        {
        }

        try
        {
            if (_realtimeTask != null)
            {
                await _realtimeTask;
            }
        }
        catch
        {
        }
        finally
        {
            cts.Dispose();
            _realtimeCts = null;
            _realtimeTask = null;
            RealtimeStartBtn.IsEnabled = true;
            RealtimeStopBtn.IsEnabled = false;
        }
    }

    private async Task RealtimeLoopAsync(PlcInfo plc, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var cycleStart = DateTime.UtcNow;

                List<RealtimeRow> snapshot;
                try
                {
                    snapshot = await Dispatcher.InvokeAsync(() => _realtimeRows.ToList());
                }
                catch
                {
                    snapshot = new List<RealtimeRow>();
                }

                var results = new List<(RealtimeRow Row, bool Ok, string Text)>();
                foreach (var row in snapshot)
                {
                    if (token.IsCancellationRequested)
                    {
                        break;
                    }

                    try
                    {
                        var v = await _modbusService.ReadHoldingRegisterShortAsync(plc.IpAddr, plc.PortNo, row.Offset);
                        results.Add((row, true, v.ToString()));
                    }
                    catch
                    {
                        results.Add((row, false, "失败"));
                    }
                }

                await Dispatcher.InvokeAsync(() =>
                {
                    foreach (var r in results)
                    {
                        r.Row.IsFailed = !r.Ok;
                        r.Row.RealTimeValueText = r.Text;
                    }

                    var elapsedMs = (int)(DateTime.UtcNow - cycleStart).TotalMilliseconds;
                    RealtimeStatusText.Text = $"读取中... {elapsedMs}ms";
                });

                var remain = 100 - (int)(DateTime.UtcNow - cycleStart).TotalMilliseconds;
                if (remain > 0)
                {
                    await Task.Delay(remain, token);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            await Dispatcher.InvokeAsync(() =>
            {
                if (RealtimeStatusText.Text.StartsWith("读取中"))
                {
                    RealtimeStatusText.Text = "已停止";
                }
            });
        }
    }

    private sealed class AddrOption
    {
        public int PlcAddrId { get; set; }
        public PlcAddr? Addr { get; set; }
        public string Display { get; set; } = string.Empty;
    }

    public sealed class RunDetailRow
    {
        public int SortNo { get; set; }
        public int PlcAddrId { get; set; }
        public int Offset { get; set; }
        public string AddrName { get; set; } = string.Empty;
        public string PlcEndpoint { get; set; } = string.Empty;
        public int AddrType { get; set; }
        public short PlcValue { get; set; }
        public int TimeOutSecond { get; set; }
    }

    public sealed class RealtimeRow : INotifyPropertyChanged
    {
        private string _realTimeValueText = string.Empty;
        private bool _isFailed;

        public int Offset { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PlcEndpoint { get; set; } = string.Empty;
        public int AddrType { get; set; }

        public string RealTimeValueText
        {
            get => _realTimeValueText;
            set
            {
                if (_realTimeValueText != value)
                {
                    _realTimeValueText = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RealTimeValueText)));
                }
            }
        }

        public bool IsFailed
        {
            get => _isFailed;
            set
            {
                if (_isFailed != value)
                {
                    _isFailed = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFailed)));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }
}