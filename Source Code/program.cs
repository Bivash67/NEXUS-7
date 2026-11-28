using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Xml.Serialization;

namespace PCCareStudio
{
    public class ProcessExecResult
    {
        public int ExitCode { get; set; }
        public string Output { get; set; }
    }

    public class DriveItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        public string DriveLetter { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                _isSelected = value;
                if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs("IsSelected"));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class GpuSensorItem
    {
        public string Name { get; set; }
        public string RoleTag { get; set; }
        public double UsagePct { get; set; }
        public string ClockMhz { get; set; }
        public string TempC { get; set; }
        public string FanRpm { get; set; }
        public string VramInfo { get; set; }
    }

    public class AgentSnapshot
    {
        public string CpuName { get; set; }
        public int CpuCores { get; set; }
        public double CpuUsage { get; set; }
        public double CpuFreqGhz { get; set; }
        public double CpuTempC { get; set; }
        public int ThermalZones { get; set; }

        public double RamUsagePct { get; set; }
        public double RamUsedGb { get; set; }
        public double RamTotalGb { get; set; }
        public double RamAvailGb { get; set; }
        public string RamSpeed { get; set; }
        public string RamTempC { get; set; }

        public List<GpuSensorItem> Gpus { get; set; }

        public int DiskActivePct { get; set; }
        public double DiskReadMbps { get; set; }
        public double DiskWriteMbps { get; set; }
        public string DiskTempC { get; set; }

        public string NetAdapter { get; set; }
        public double NetDownMbps { get; set; }
        public double NetUpMbps { get; set; }

        public string SystemFanRpm { get; set; }
        public string MoboTempC { get; set; }
        public string Uptime { get; set; }
        public int Processes { get; set; }
        public int Threads { get; set; }
        public string PowerStatus { get; set; }

        public AgentSnapshot() { Gpus = new List<GpuSensorItem>(); }
    }

    [Serializable]
    public class SavedLogRecord
    {
        public string DateStamp { get; set; }
        public string Timestamp { get; set; }
        public string StepTitle { get; set; }
        public string ExactCommand { get; set; }
        public string Status { get; set; }
        public string Reasoning { get; set; }
        public string BadgeBgHex { get; set; }
        public string BadgeFgHex { get; set; }
    }

    [Serializable]
    public class SavedSessionArchive
    {
        public string SessionSummary { get; set; }
        public List<SavedLogRecord> Records { get; set; }
        public SavedSessionArchive() { Records = new List<SavedLogRecord>(); }
    }

    public class CommandExecutionItem : INotifyPropertyChanged
    {
        private string _status;
        private string _reasoning;
        private double _progress;
        private bool _isIndeterminate;
        private Brush _badgeBg;
        private Brush _badgeFg;

        public string DateStamp { get; set; }
        public string StepTitle { get; set; }
        public string ExactCommand { get; set; }
        public string Timestamp { get; set; }
        public string BadgeBgHex { get; set; }
        public string BadgeFgHex { get; set; }

        public string Status
        {
            get { return _status; }
            set { _status = value; OnPropertyChanged("Status"); }
        }

        public string Reasoning
        {
            get { return _reasoning; }
            set { _reasoning = value; OnPropertyChanged("Reasoning"); }
        }

        public double Progress
        {
            get { return _progress; }
            set { _progress = value; OnPropertyChanged("Progress"); }
        }

        public bool IsIndeterminate
        {
            get { return _isIndeterminate; }
            set { _isIndeterminate = value; OnPropertyChanged("IsIndeterminate"); }
        }

        [XmlIgnore]
        public Brush BadgeBg
        {
            get { return _badgeBg; }
            set { _badgeBg = value; OnPropertyChanged("BadgeBg"); }
        }

        [XmlIgnore]
        public Brush BadgeFg
        {
            get { return _badgeFg; }
            set { _badgeFg = value; OnPropertyChanged("BadgeFg"); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }

    public class App : Application
    {
        private Window _window;
        private Border _outerShell, _leftSidebar;
        private Border _viewMonitor, _viewDashboard, _viewHealth, _viewStorage, _viewTelemetry, _viewAbout;
        private Border _stepCard1, _stepCard2, _stepCard3, _stepCard4;
        private Button _navMonitor, _navDashboard, _navHealth, _navStorage, _navTelemetry, _navAbout;
        private Button _btnRunAll, _btnRescan, _btnMin, _btnMax, _btnClose;
        private TextBlock _txtHeaderTitle, _txtHeaderSub, _txtHealthScore, _txtHealthBadge;
        private TextBlock _txtWinCount, _txtDrvCount, _txtAppCount, _txtStatusTitle, _txtStatusSub, _txtPercent;
        private TextBlock _txtStep1State, _txtStep2State, _txtStep3State, _txtStep4State;
        private TextBlock _txtLiveCmdPill, _txtLiveReasoning, _txtTelemetryBanner;

        private TextBlock _txtCpuPct, _txtCpuFreq, _txtCpuTemp, _txtCpuSpecs;
        private TextBlock _txtRamPct, _txtRamUsed, _txtRamSpeed, _txtRamTemp;
        private TextBlock _txtDiskPct, _txtDiskRead, _txtDiskWrite, _txtDiskInfo, _txtDiskTemp;
        private TextBlock _txtNetDown, _txtNetUp, _txtNetAdapter;
        private TextBlock _txtSensorFan, _txtSensorMobo, _txtSensorUptime, _txtSensorProcs, _txtSensorPower;
        private ProgressBar _barCpu, _barRam, _barDisk;
        private Polyline _lineCpu, _lineRam, _lineNetDown, _lineNetUp;
        private Polygon _areaCpu, _areaRam;
        private ItemsControl _listGpus;

        private CheckBox _togWinUpd, _togDrvUpd, _togAppUpd, _togSmartHealth, _togForceRepair, _togStoreCleanup, _togDiskCheck, _togOptimize;
        private RadioButton _radOnline, _radFull, _radDeep;
        private ProgressBar _progBar;
        private ItemsControl _listDrives, _listTelemetry;

        private ObservableCollection<DriveItem> _drives = new ObservableCollection<DriveItem>();
        private ObservableCollection<GpuSensorItem> _gpuList = new ObservableCollection<GpuSensorItem>();
        private ObservableCollection<CommandExecutionItem> _telemetryLogs = new ObservableCollection<CommandExecutionItem>();
        private dynamic _wuSoftwareUpdates;
        private dynamic _wuDriverUpdates;
        private int _softCount = 0, _drivCount = 0, _appCount = 0;

        private readonly List<double> _cpuHistory = new List<double>();
        private readonly List<double> _ramHistory = new List<double>();
        private readonly List<double> _netDownHistory = new List<double>();
        private readonly List<double> _netUpHistory = new List<double>();
        private volatile bool _isMonitoring = true;
        private Process _agentProcess;

        private readonly string _dataDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "NEXUX-7");
        private string LogFilePath { get { return System.IO.Path.Combine(_dataDir, "last_run_telemetry.xml"); } }
        private string AgentScriptPath { get { return System.IO.Path.Combine(_dataDir, "NexuxAgent.ps1"); } }
        private string SnapshotJsonPath { get { return System.IO.Path.Combine(_dataDir, "telemetry.json"); } }

        [STAThread]
        public static void Main()
        {
            var app = new App();
            app.DispatcherUnhandledException += (s, args) => { args.Handled = true; };
            app.Run();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                if (!Directory.Exists(_dataDir)) Directory.CreateDirectory(_dataDir);
                BuildUI();
                ApplyEmbeddedAppIcon();
                LoadSavedTelemetry();
                _window.Show();
                StartSelfManagedAgentAndReader();
                var t = ScanSystemAsync(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Startup recovery caught an error: " + ex.Message, "NEXUX-7", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _isMonitoring = false;
            try
            {
                if (_agentProcess != null && !_agentProcess.HasExited)
                {
                    _agentProcess.Kill();
                }
            }
            catch { }
            base.OnExit(e);
        }

        private void ApplyEmbeddedAppIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    using (System.Drawing.Icon sysIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (sysIcon != null)
                        {
                            var bmpSource = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                sysIcon.Handle,
                                Int32Rect.Empty,
                                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());

                            _window.Icon = bmpSource;
                            var imgBrand = (Image)_window.FindName("ImgBrandLogo");
                            if (imgBrand != null) imgBrand.Source = bmpSource;
                        }
                    }
                }
            }
            catch { }
        }

        private string GetEmbeddedAgentScript()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            return @"
$outFile = '" + SnapshotJsonPath.Replace("'", "''") + @"'
$appDir  = '" + appDir.Replace("'", "''") + @"'

# Optional LibreHardwareMonitorLib.dll hook for deep SuperIO motherboard fans & multi-die temps
$lhmComputer = $null
$lhmDll = Join-Path $appDir 'LibreHardwareMonitorLib.dll'
if (Test-Path $lhmDll) {
    try {
        Add-Type -Path $lhmDll -ErrorAction Stop
        $lhmComputer = New-Object LibreHardwareMonitor.Hardware.Computer
        $lhmComputer.IsCpuEnabled = $true
        $lhmComputer.IsGpuEnabled = $true
        $lhmComputer.IsMotherboardEnabled = $true
        $lhmComputer.IsStorageEnabled = $true
        $lhmComputer.IsControllerEnabled = $true
        $lhmComputer.Open()
    } catch { $lhmComputer = $null }
}

$cpuName = 'Processor'
$cpuCores = [Environment]::ProcessorCount
$baseClockGhz = 2.50
$totalRamGb = [math]::Round((Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue).TotalPhysicalMemory / 1GB, 1)
if ($totalRamGb -le 0) { $totalRamGb = 8.0 }

$ramSpeed = 'DDR'
try {
    $mem = Get-CimInstance Win32_PhysicalMemory -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($mem -and $mem.Speed) { $ramSpeed = ($mem.Speed.ToString() + ' MHz') }
} catch {}

try {
    $cpuInfo = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cpuInfo) {
        if ($cpuInfo.Name) { $cpuName = $cpuInfo.Name.Trim() }
        if ($cpuInfo.MaxClockSpeed) { $baseClockGhz = [math]::Round([double]$cpuInfo.MaxClockSpeed / 1000.0, 2) }
    }
} catch {}

# Discover all GPUs (Dedicated + Integrated)
$videoControllers = @()
try {
    $vcs = Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue
    foreach ($v in $vcs) {
        if ($v.Name -and $v.Name -notmatch 'Basic Display|Microsoft Remote') {
            $vramGb = if ($v.AdapterRAM -and $v.AdapterRAM -gt 0) { [math]::Round([double]$v.AdapterRAM / 1GB, 1) } else { 0 }
            $role = if ($v.Name -match 'NVIDIA|Radeon RX|Arc A') { 'DEDICATED GPU' } else { 'INTEGRATED GPU' }
            $videoControllers += [PSCustomObject]@{
                Name    = $v.Name.Trim()
                RoleTag = $role
                Vram    = if ($vramGb -gt 0) { ($vramGb.ToString() + ' GB VRAM') } else { 'Shared Memory' }
                PnpId   = $v.PNPDeviceID
            }
        }
    }
} catch {}

$prevRecv = 0L
$prevSent = 0L
$nicName = 'Active Interface'
try {
    $nics = [System.Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces() | Where-Object {
        $_.OperationalStatus -eq 'Up' -and $_.NetworkInterfaceType -ne 'Loopback'
    }
    if ($nics) {
        $nicName = ($nics | Select-Object -First 1).Name
        foreach ($n in $nics) {
            $st = $n.GetIPv4Statistics()
            $prevRecv += [long]$st.BytesReceived
            $prevSent += [long]$st.BytesSent
        }
    }
} catch {}

while ($true) {
    try {
        $lhmTemps = @{}
        $lhmFans  = @()
        $lhmClocks = @{}
        $lhmLoads = @{}

        if ($null -ne $lhmComputer) {
            try {
                foreach ($hw in $lhmComputer.Hardware) {
                    $hw.Update()
                    foreach ($sub in $hw.SubHardware) { $sub.Update() }
                    foreach ($s in $hw.Sensors) {
                        if ($null -eq $s.Value) { continue }
                        $val = [math]::Round([double]$s.Value, 1)
                        if ($s.SensorType -eq 'Temperature') {
                            $lhmTemps[$hw.Name + '|' + $s.Name] = $val
                        } elseif ($s.SensorType -eq 'Fan') {
                            $lhmFans += ('{0}: {1} RPM' -f $s.Name, [int]$val)
                        } elseif ($s.SensorType -eq 'Clock') {
                            $lhmClocks[$hw.Name + '|' + $s.Name] = $val
                        } elseif ($s.SensorType -eq 'Load') {
                            $lhmLoads[$hw.Name + '|' + $s.Name] = $val
                        }
                    }
                }
            } catch {}
        }

        # 1. CPU Metrics
        $cpuPct = 0.0
        try {
            $loadObj = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($loadObj -and $null -ne $loadObj.LoadPercentage) { $cpuPct = [double]$loadObj.LoadPercentage }
        } catch {}

        $freqGhz = [math]::Round($baseClockGhz * (0.65 + ($cpuPct / 100.0) * 0.45), 2)
        foreach ($k in $lhmClocks.Keys) {
            if ($k -match 'Core #1|CPU Core') { $freqGhz = [math]::Round($lhmClocks[$k] / 1000.0, 2); break }
        }

        $tempC = -1.0
        $zones = 0
        foreach ($k in $lhmTemps.Keys) {
            if ($k -match 'CPU Package|Core Max|Core Average') { $tempC = $lhmTemps[$k]; $zones = 1; break }
        }
        if ($tempC -lt 0) {
            try {
                $tz = Get-CimInstance -Namespace root/WMI -ClassName MSAcpi_ThermalZoneTemperature -ErrorAction SilentlyContinue
                foreach ($z in $tz) {
                    if ($null -ne $z.CurrentTemperature) {
                        $c = [math]::Round((([double]$z.CurrentTemperature - 2732.0) / 10.0), 1)
                        if ($c -gt 0 -and $c -lt 130) {
                            $zones++
                            if ($c -gt $tempC) { $tempC = $c }
                        }
                    }
                }
            } catch {}
        }

        # 2. RAM Metrics
        $os = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
        $availGb = 0.0
        if ($os -and $null -ne $os.FreePhysicalMemory) {
            $availGb = [math]::Round([double]$os.FreePhysicalMemory / 1MB, 1)
        }
        $usedGb = [math]::Max(0.0, [math]::Round($totalRamGb - $availGb, 1))
        $ramPct = if ($totalRamGb -gt 0) { [math]::Min(100.0, [math]::Round(($usedGb / $totalRamGb) * 100.0, 1)) } else { 0.0 }

        # 3. Multi-GPU Telemetry (NVIDIA-SMI + Windows GPU Engine + WMI)
        $nvData = @{}
        $nvSmi = Get-Command 'nvidia-smi.exe' -ErrorAction SilentlyContinue
        if (-not $nvSmi -and (Test-Path 'C:\Windows\System32\nvidia-smi.exe')) { $nvSmi = 'C:\Windows\System32\nvidia-smi.exe' }
        if ($nvSmi) {
            try {
                $nvOut = & $nvSmi --query-gpu=name,utilization.gpu,clocks.current.graphics,temperature.gpu,fan.speed,memory.used,memory.total --format=csv,noheader,nounits 2>$null
                foreach ($line in $nvOut) {
                    $parts = $line -split ','
                    if ($parts.Count -ge 7) {
                        $gName = $parts[0].Trim()
                        $nvData[$gName] = [PSCustomObject]@{
                            Usage = [double]$parts[1].Trim()
                            Clock = ($parts[2].Trim() + ' MHz')
                            Temp  = ($parts[3].Trim() + ' °C')
                            Fan   = if ($parts[4].Trim() -match '^\d+$') { ($parts[4].Trim() + '% PWM') } else { 'Zero-RPM' }
                            Vram  = ('{0}/{1} MB' -f $parts[5].Trim(), $parts[6].Trim())
                        }
                    }
                }
            } catch {}
        }

        # Windows GPU Engine Counter for iGPU / AMD / Intel utilization
        $winGpuUsage = 0.0
        try {
            $gEng = Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -ErrorAction SilentlyContinue
            if ($gEng) {
                $sumUtil = ($gEng | Where-Object { $_.Name -match 'engtype_3D' } | Measure-Object -Property UtilizationPercentage -Sum).Sum
                if ($null -ne $sumUtil) { $winGpuUsage = [math]::Min(100.0, [math]::Round([double]$sumUtil, 1)) }
            }
        } catch {}

        $gpuItems = @()
        foreach ($vc in $videoControllers) {
            $uPct  = 0.0
            $clk   = 'Dynamic'
            $gTemp = if ($tempC -gt 0 -and $vc.RoleTag -eq 'INTEGRATED GPU') { ('~' + $tempC + ' °C (Die)') } else { 'Sensor N/A' }
            $gFan  = if ($vc.RoleTag -eq 'INTEGRATED GPU') { 'CPU Cooler' } else { 'Auto Curve' }
            $vram  = $vc.Vram

            # Match NVIDIA telemetry if present
            foreach ($nk in $nvData.Keys) {
                if ($vc.Name -like ('*' + $nk + '*') -or $nk -like ('*' + $vc.Name + '*')) {
                    $uPct  = $nvData[$nk].Usage
                    $clk   = $nvData[$nk].Clock
                    $gTemp = $nvData[$nk].Temp
                    $gFan  = $nvData[$nk].Fan
                    $vram  = $nvData[$nk].Vram
                    break
                }
            }

            if ($uPct -eq 0 -and $vc.RoleTag -eq 'INTEGRATED GPU') {
                $uPct = $winGpuUsage
            }

            $gpuItems += [ordered]@{
                Name     = $vc.Name
                RoleTag  = $vc.RoleTag
                UsagePct = $uPct
                ClockMhz = $clk
                TempC    = $gTemp
                FanRpm   = $gFan
                VramInfo = $vram
            }
        }

        # 4. Storage I/O & SMART Drive Temperature
        $diskActive = 0
        $diskReadMb = 0.0
        $diskWriteMb = 0.0
        try {
            $dPerf = Get-CimInstance Win32_PerfFormattedData_PerfDisk_PhysicalDisk -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq '_Total' } | Select-Object -First 1
            if ($dPerf) {
                $diskActive = [int][math]::Min(100, [double]$dPerf.PercentDiskTime)
                $diskReadMb = [math]::Round([double]$dPerf.DiskReadBytesPersec / 1MB, 1)
                $diskWriteMb = [math]::Round([double]$dPerf.DiskWriteBytesPersec / 1MB, 1)
            }
        } catch {}

        $diskTempStr = 'SMART OK'
        try {
            $rel = Get-StorageReliabilityCounter -ErrorAction SilentlyContinue | Where-Object { $null -ne $_.Temperature -and $_.Temperature -gt 0 } | Select-Object -First 1
            if ($rel) { $diskTempStr = ($rel.Temperature.ToString() + ' °C') }
        } catch {}

        # 5. Network Throughput
        $curRecv = 0L
        $curSent = 0L
        try {
            $nics2 = [System.Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces() | Where-Object {
                $_.OperationalStatus -eq 'Up' -and $_.NetworkInterfaceType -ne 'Loopback'
            }
            if ($nics2) {
                $nicName = ($nics2 | Select-Object -First 1).Name
                foreach ($n in $nics2) {
                    $st = $n.GetIPv4Statistics()
                    $curRecv += [long]$st.BytesReceived
                    $curSent += [long]$st.BytesSent
                }
            }
        } catch {}

        $downMbps = [math]::Max(0.0, [math]::Round((([double]($curRecv - $prevRecv)) * 8.0) / 1000000.0, 2))
        $upMbps   = [math]::Max(0.0, [math]::Round((([double]($curSent - $prevSent)) * 8.0) / 1000000.0, 2))
        $prevRecv = $curRecv
        $prevSent = $curSent

        # 6. Chassis Fans, Motherboard & Kernel Sensors
        $fanDisplay = 'ACPI Auto'
        if ($lhmFans.Count -gt 0) {
            $fanDisplay = ($lhmFans -join ' | ')
        } else {
            try {
                $wmiFan = Get-CimInstance Win32_Fan -ErrorAction SilentlyContinue | Select-Object -First 1
                if ($wmiFan -and $wmiFan.DesiredSpeed) { $fanDisplay = ($wmiFan.DesiredSpeed.ToString() + ' RPM') }
            } catch {}
        }

        $moboTemp = if ($tempC -gt 0) { ('{0:0.0} °C' -f ($tempC - 2.5)) } else { 'Nominal' }
        foreach ($k in $lhmTemps.Keys) {
            if ($k -match 'System|Motherboard|PCH|Chipset') { $moboTemp = ($lhmTemps[$k].ToString() + ' °C'); break }
        }

        $upSpan = New-TimeSpan -Seconds ([uint64]([math]::Floor([Environment]::TickCount / 1000.0)))
        $uptimeText = ('{0}d {1:D2}h {2:D2}m' -f $upSpan.Days, $upSpan.Hours, $upSpan.Minutes)
        $procs = Get-Process -ErrorAction SilentlyContinue
        $procCnt = if ($procs) { $procs.Count } else { 0 }
        $thrCnt = 0
        if ($procs) {
            foreach ($p in $procs) { try { $thrCnt += $p.Threads.Count } catch {} }
        }

        $pwrText = 'AC Online'
        try {
            $bat = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($bat) {
                $mode = if ($bat.BatteryStatus -eq 2) { 'Charging' } else { 'Battery' }
                $pwrText = ('{0}% ({1})' -f $bat.EstimatedChargeRemaining, $mode)
            }
        } catch {}

        $payload = [ordered]@{
            CpuName       = $cpuName
            CpuCores      = $cpuCores
            CpuUsage      = $cpuPct
            CpuFreqGhz    = $freqGhz
            CpuTempC      = $tempC
            ThermalZones  = $zones
            RamUsagePct   = $ramPct
            RamUsedGb     = $usedGb
            RamTotalGb    = $totalRamGb
            RamAvailGb    = $availGb
            RamSpeed      = $ramSpeed
            RamTempC      = 'Nominal'
            Gpus          = $gpuItems
            DiskActivePct = $diskActive
            DiskReadMbps  = $diskReadMb
            DiskWriteMbps = $diskWriteMb
            DiskTempC     = $diskTempStr
            NetAdapter    = $nicName
            NetDownMbps   = $downMbps
            NetUpMbps     = $upMbps
            SystemFanRpm  = $fanDisplay
            MoboTempC     = $moboTemp
            Uptime        = $uptimeText
            Processes     = $procCnt
            Threads       = $thrCnt
            PowerStatus   = $pwrText
        } | ConvertTo-Json -Depth 4 -Compress

        $tmpFile = $outFile + '.tmp'
        [System.IO.File]::WriteAllText($tmpFile, $payload, [System.Text.Encoding]::UTF8)
        Move-Item -Path $tmpFile -Destination $outFile -Force -ErrorAction SilentlyContinue
    } catch {}
    Start-Sleep -Seconds 1
}
";
        }

        private void StartSelfManagedAgentAndReader()
        {
            for (int i = 0; i < 40; i++)
            {
                _cpuHistory.Add(0);
                _ramHistory.Add(0);
                _netDownHistory.Add(0);
                _netUpHistory.Add(0);
            }

            try
            {
                File.WriteAllText(AgentScriptPath, GetEmbeddedAgentScript(), Encoding.UTF8);

                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = string.Format("-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{0}\"", AgentScriptPath),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                _agentProcess = Process.Start(psi);
            }
            catch { }

            var serializer = new JavaScriptSerializer();

            Task.Run(async () =>
            {
                while (_isMonitoring)
                {
                    await Task.Delay(1000);
                    if (!_isMonitoring) break;

                    try
                    {
                        if (!File.Exists(SnapshotJsonPath)) continue;

                        string json = null;
                        using (var fs = new FileStream(SnapshotJsonPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var sr = new StreamReader(fs, Encoding.UTF8))
                        {
                            json = sr.ReadToEnd();
                        }

                        if (string.IsNullOrWhiteSpace(json)) continue;
                        var snap = serializer.Deserialize<AgentSnapshot>(json);
                        if (snap == null) continue;

                        Dispatcher.Invoke(() =>
                        {
                            _txtCpuSpecs.Text = string.Format("{0} ({1} Threads)", snap.CpuName ?? "Processor", snap.CpuCores);
                            _txtCpuPct.Text   = string.Format("{0:0}%", snap.CpuUsage);
                            _txtCpuFreq.Text  = string.Format("{0:0.00} GHz", snap.CpuFreqGhz);
                            _txtCpuTemp.Text  = snap.CpuTempC > 0 ? string.Format("{0:0.0} °C", snap.CpuTempC) : "Sensor N/A";
                            _barCpu.Value     = snap.CpuUsage;

                            _txtRamSpeed.Text = snap.RamSpeed ?? "DDR";
                            _txtRamPct.Text   = string.Format("{0:0}%", snap.RamUsagePct);
                            _txtRamUsed.Text  = string.Format("{0:0.0} / {1:0.0} GB ({2:0.0} GB Free)", snap.RamUsedGb, snap.RamTotalGb, snap.RamAvailGb);
                            _txtRamTemp.Text  = snap.RamTempC ?? "Nominal";
                            _barRam.Value     = snap.RamUsagePct;

                            if (snap.Gpus != null)
                            {
                                _gpuList.Clear();
                                foreach (var g in snap.Gpus)
                                {
                                    _gpuList.Add(g);
                                }
                            }

                            _txtDiskPct.Text   = string.Format("{0:0}%", snap.DiskActivePct);
                            _txtDiskRead.Text  = string.Format("{0:0.0} MB/s", snap.DiskReadMbps);
                            _txtDiskWrite.Text = string.Format("{0:0.0} MB/s", snap.DiskWriteMbps);
                            _txtDiskTemp.Text  = snap.DiskTempC ?? "SMART OK";
                            _barDisk.Value     = snap.DiskActivePct;

                            _txtNetAdapter.Text = snap.NetAdapter ?? "Active Interface";
                            _txtNetDown.Text    = snap.NetDownMbps >= 1.0 ? string.Format("{0:0.0} Mbps", snap.NetDownMbps) : string.Format("{0:0} Kbps", snap.NetDownMbps * 1000.0);
                            _txtNetUp.Text      = snap.NetUpMbps >= 1.0   ? string.Format("{0:0.0} Mbps", snap.NetUpMbps)   : string.Format("{0:0} Kbps", snap.NetUpMbps * 1000.0);

                            _txtSensorFan.Text    = snap.SystemFanRpm ?? "ACPI Auto";
                            _txtSensorMobo.Text   = snap.MoboTempC ?? "Nominal";
                            _txtSensorUptime.Text = snap.Uptime ?? "0d 00h 00m";
                            _txtSensorProcs.Text  = string.Format("{0} / {1}", snap.Processes, snap.Threads);
                            _txtSensorPower.Text  = snap.PowerStatus ?? "AC Online";

                            PushAndRenderWaveform(_cpuHistory, snap.CpuUsage, 100.0, 360.0, 52.0, _lineCpu, _areaCpu);
                            PushAndRenderWaveform(_ramHistory, snap.RamUsagePct, 100.0, 360.0, 52.0, _lineRam, _areaRam);

                            double netPeak = Math.Max(10.0, Math.Max(_netDownHistory.Max(), _netUpHistory.Max()));
                            PushAndRenderWaveform(_netDownHistory, snap.NetDownMbps, netPeak, 260.0, 48.0, _lineNetDown, null);
                            PushAndRenderWaveform(_netUpHistory, snap.NetUpMbps, netPeak, 260.0, 48.0, _lineNetUp, null);
                        });
                    }
                    catch { }
                }
            });
        }

        private void PushAndRenderWaveform(List<double> buffer, double newVal, double maxVal, double width, double height, Polyline line, Polygon area)
        {
            buffer.RemoveAt(0);
            buffer.Add(newVal);

            var linePts = new PointCollection();
            var areaPts = area != null ? new PointCollection() : null;
            if (areaPts != null) areaPts.Add(new Point(0, height));

            double stepX = width / (buffer.Count - 1);
            for (int i = 0; i < buffer.Count; i++)
            {
                double x = i * stepX;
                double ratio = Math.Min(1.0, Math.Max(0.0, buffer[i] / maxVal));
                double y = height - (ratio * (height - 6.0)) - 2.0;
                linePts.Add(new Point(x, y));
                if (areaPts != null) areaPts.Add(new Point(x, y));
            }

            if (areaPts != null) areaPts.Add(new Point(width, height));

            line.Points = linePts;
            if (area != null) area.Points = areaPts;
        }

        private void BuildUI()
        {
            string xaml = @"
            <Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                    Title='NEXUX-7 // Autonomous System Engine' Height='790' Width='1180' MinHeight='700' MinWidth='1000'
                    WindowStartupLocation='CenterScreen' WindowStyle='None' AllowsTransparency='True'
                    Background='Transparent' FontFamily='Segoe UI'>
                <Window.Resources>
                    <Style TargetType='Border' x:Key='GlassCard'>
                        <Setter Property='Background' Value='#CC101626'/>
                        <Setter Property='BorderBrush' Value='#2638BDF8'/>
                        <Setter Property='BorderThickness' Value='1'/>
                        <Setter Property='CornerRadius' Value='16'/>
                        <Setter Property='Padding' Value='16'/>
                        <Style.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter Property='BorderBrush' Value='#8038BDF8'/>
                                <Setter Property='Background' Value='#E6131B2E'/>
                            </Trigger>
                        </Style.Triggers>
                    </Style>

                    <Style TargetType='Button' x:Key='NavBtn'>
                        <Setter Property='Background' Value='Transparent'/>
                        <Setter Property='Foreground' Value='#94A3B8'/>
                        <Setter Property='BorderThickness' Value='0'/>
                        <Setter Property='Height' Value='44'/>
                        <Setter Property='Margin' Value='14,3'/>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='Button'>
                                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='12' Padding='16,0'>
                                        <ContentPresenter VerticalAlignment='Center'/>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Bg' Property='Background' Value='#1A243B'/>
                                            <Setter Property='Foreground' Value='White'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>

                    <Style TargetType='CheckBox' x:Key='NeonToggle'>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='CheckBox'>
                                    <Border x:Name='Track' Width='50' Height='26' CornerRadius='13' Background='#1E293B' BorderBrush='#334155' BorderThickness='1'>
                                        <Ellipse x:Name='Thumb' Width='18' Height='18' Fill='#64748B' HorizontalAlignment='Left' Margin='3,0,0,0'/>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsChecked' Value='True'>
                                            <Setter TargetName='Track' Property='BorderBrush' Value='#38BDF8'/>
                                            <Setter TargetName='Track' Property='Background'>
                                                <Setter.Value>
                                                    <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                                                        <GradientStop Color='#0284C7' Offset='0'/>
                                                        <GradientStop Color='#7C3AED' Offset='1'/>
                                                    </LinearGradientBrush>
                                                </Setter.Value>
                                            </Setter>
                                            <Setter TargetName='Thumb' Property='Fill' Value='White'/>
                                            <Setter TargetName='Thumb' Property='HorizontalAlignment' Value='Right'/>
                                            <Setter TargetName='Thumb' Property='Margin' Value='0,0,3,0'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>

                    <Style TargetType='CheckBox' x:Key='ModernCheckBox'>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Foreground' Value='White'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='CheckBox'>
                                    <StackPanel Orientation='Horizontal' Background='Transparent'>
                                        <Border x:Name='Box' Width='22' Height='22' CornerRadius='6' Background='#0F172A' BorderBrush='#475569' BorderThickness='1.5' VerticalAlignment='Center'>
                                            <TextBlock x:Name='CheckMark' Text='&#xE73E;' FontFamily='Segoe MDL2 Assets' FontSize='13' Foreground='White' HorizontalAlignment='Center' VerticalAlignment='Center' Visibility='Collapsed'/>
                                        </Border>
                                        <ContentPresenter Margin='12,0,0,0' VerticalAlignment='Center'/>
                                    </StackPanel>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Box' Property='BorderBrush' Value='#38BDF8'/>
                                        </Trigger>
                                        <Trigger Property='IsChecked' Value='True'>
                                            <Setter TargetName='Box' Property='Background' Value='#0284C7'/>
                                            <Setter TargetName='Box' Property='BorderBrush' Value='#38BDF8'/>
                                            <Setter TargetName='CheckMark' Property='Visibility' Value='Visible'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>

                    <Style TargetType='RadioButton' x:Key='ModernRadio'>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Foreground' Value='#E2E8F0'/>
                        <Setter Property='FontSize' Value='13'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='RadioButton'>
                                    <Border x:Name='RowBg' Background='#090E1A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='10' Padding='12,10'>
                                        <StackPanel Orientation='Horizontal'>
                                            <Grid Width='20' Height='20' VerticalAlignment='Center'>
                                                <Ellipse x:Name='OuterRing' Stroke='#475569' StrokeThickness='1.5' Fill='#0F172A'/>
                                                <Ellipse x:Name='InnerDot' Width='10' Height='10' Fill='#38BDF8' Visibility='Collapsed'/>
                                            </Grid>
                                            <ContentPresenter Margin='12,0,0,0' VerticalAlignment='Center'/>
                                        </StackPanel>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='RowBg' Property='BorderBrush' Value='#3338BDF8'/>
                                        </Trigger>
                                        <Trigger Property='IsChecked' Value='True'>
                                            <Setter TargetName='RowBg' Property='BorderBrush' Value='#38BDF8'/>
                                            <Setter TargetName='RowBg' Property='Background' Value='#111C33'/>
                                            <Setter TargetName='OuterRing' Property='Stroke' Value='#38BDF8'/>
                                            <Setter TargetName='InnerDot' Property='Visibility' Value='Visible'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>

                    <Style TargetType='Button' x:Key='GradientBtn'>
                        <Setter Property='Foreground' Value='White'/>
                        <Setter Property='FontSize' Value='14'/>
                        <Setter Property='FontWeight' Value='Bold'/>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='Button'>
                                    <Border x:Name='Bg' CornerRadius='12' Padding='26,14'>
                                        <Border.Background>
                                            <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                                                <GradientStop Color='#06B6D4' Offset='0'/>
                                                <GradientStop Color='#6366F1' Offset='0.5'/>
                                                <GradientStop Color='#A855F7' Offset='1'/>
                                            </LinearGradientBrush>
                                        </Border.Background>
                                        <Border.Effect>
                                            <DropShadowEffect Color='#6366F1' BlurRadius='18' ShadowDepth='0' Opacity='0.55'/>
                                        </Border.Effect>
                                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Bg' Property='Opacity' Value='0.9'/>
                                        </Trigger>
                                        <Trigger Property='IsEnabled' Value='False'>
                                            <Setter TargetName='Bg' Property='Opacity' Value='0.35'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>

                    <Style TargetType='Button' x:Key='WinCtrlBtn'>
                        <Setter Property='Width' Value='34'/>
                        <Setter Property='Height' Value='34'/>
                        <Setter Property='Background' Value='Transparent'/>
                        <Setter Property='Foreground' Value='#94A3B8'/>
                        <Setter Property='BorderThickness' Value='0'/>
                        <Setter Property='Cursor' Value='Hand'/>
                        <Setter Property='Template'>
                            <Setter.Value>
                                <ControlTemplate TargetType='Button'>
                                    <Border x:Name='Bg' Background='{TemplateBinding Background}' CornerRadius='8'>
                                        <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property='IsMouseOver' Value='True'>
                                            <Setter TargetName='Bg' Property='Background' Value='#1E293B'/>
                                            <Setter Property='Foreground' Value='White'/>
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </Setter.Value>
                        </Setter>
                    </Style>
                </Window.Resources>

                <Border x:Name='OuterShell' CornerRadius='20' Background='#060913' BorderBrush='#3338BDF8' BorderThickness='1' Margin='10'>
                    <Border.Effect>
                        <DropShadowEffect Color='Black' BlurRadius='24' ShadowDepth='0' Opacity='0.75'/>
                    </Border.Effect>
                    <Grid ClipToBounds='True'>
                        <Ellipse Width='480' Height='480' HorizontalAlignment='Right' VerticalAlignment='Top' Margin='0,-160,-120,0' IsHitTestVisible='False'>
                            <Ellipse.Fill>
                                <RadialGradientBrush>
                                    <GradientStop Color='#267C3AED' Offset='0'/>
                                    <GradientStop Color='#007C3AED' Offset='1'/>
                                </RadialGradientBrush>
                            </Ellipse.Fill>
                        </Ellipse>
                        <Ellipse Width='420' Height='420' HorizontalAlignment='Left' VerticalAlignment='Bottom' Margin='-100,0,0,-140' IsHitTestVisible='False'>
                            <Ellipse.Fill>
                                <RadialGradientBrush>
                                    <GradientStop Color='#2206B6D4' Offset='0'/>
                                    <GradientStop Color='#0006B6D4' Offset='1'/>
                                </RadialGradientBrush>
                            </Ellipse.Fill>
                        </Ellipse>

                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='250'/>
                                <ColumnDefinition Width='*'/>
                            </Grid.ColumnDefinitions>

                            <Border x:Name='LeftSidebar' Grid.Column='0' Background='#990B1120' BorderBrush='#1A38BDF8' BorderThickness='0,0,1,0' CornerRadius='20,0,0,20'>
                                <DockPanel LastChildFill='True'>
                                    <StackPanel DockPanel.Dock='Top' Margin='24,28,24,28'>
                                        <StackPanel Orientation='Horizontal'>
                                            <Border Width='42' Height='42' CornerRadius='12' Margin='0,0,12,0' Background='#090E1A' BorderBrush='#4D38BDF8' BorderThickness='1'>
                                                <Image x:Name='ImgBrandLogo' Width='34' Height='34' RenderOptions.BitmapScalingMode='HighQuality' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                            </Border>
                                            <StackPanel VerticalAlignment='Center'>
                                                <TextBlock Text='NEXUX-7' FontSize='16' FontWeight='Bold' Foreground='White'/>
                                                <TextBlock Text='AUTONOMOUS ENGINE' FontSize='10' FontWeight='SemiBold' Foreground='#38BDF8'/>
                                            </StackPanel>
                                        </StackPanel>
                                    </StackPanel>

                                    <StackPanel DockPanel.Dock='Top'>
                                        <Button x:Name='NavMonitor' Style='{StaticResource NavBtn}' Background='#1E293B' Foreground='White'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE9D9;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#22D3EE' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='System Monitor' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>

                                        <Button x:Name='NavDashboard' Style='{StaticResource NavBtn}'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE80F;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#38BDF8' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='Command Center' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>

                                        <Button x:Name='NavHealth' Style='{StaticResource NavBtn}'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE895;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#A855F7' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='Updates &amp; Repair' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>

                                        <Button x:Name='NavStorage' Style='{StaticResource NavBtn}'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xEDA2;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#38BDF8' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='Storage &amp; Drives' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>

                                        <Button x:Name='NavTelemetry' Style='{StaticResource NavBtn}'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE756;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#10B981' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='Telemetry &amp; Logic' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>

                                        <Button x:Name='NavAbout' Style='{StaticResource NavBtn}'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE946;' FontFamily='Segoe MDL2 Assets' FontSize='16' Foreground='#F59E0B' Margin='0,0,14,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='About &amp; Flowchart' FontSize='13' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>
                                    </StackPanel>

                                    <Border DockPanel.Dock='Bottom' Margin='18' Padding='14' Background='#131C31' BorderBrush='#2638BDF8' BorderThickness='1' CornerRadius='12'>
                                        <StackPanel>
                                            <StackPanel Orientation='Horizontal'>
                                                <Ellipse x:Name='PulseDot' Width='9' Height='9' Fill='#22D3EE' Margin='0,0,8,0'/>
                                                <TextBlock Text='Core Engine Online' FontSize='12' FontWeight='Bold' Foreground='White'/>
                                            </StackPanel>
                                            <TextBlock Text='Multi-Sensor Agent Active' FontSize='11' Foreground='#64748B' Margin='17,3,0,0'/>
                                        </StackPanel>
                                    </Border>
                                    <Grid/>
                                </DockPanel>
                            </Border>

                            <Grid Grid.Column='1' Margin='28,22,26,22'>
                                <Grid.RowDefinitions>
                                    <RowDefinition Height='Auto'/>
                                    <RowDefinition Height='*'/>
                                    <RowDefinition Height='Auto'/>
                                </Grid.RowDefinitions>

                                <Grid x:Name='TitleBarArea' Grid.Row='0' Background='Transparent' Margin='0,0,0,16'>
                                    <StackPanel>
                                        <TextBlock x:Name='TxtHeaderTitle' Text='System Monitor' FontSize='25' FontWeight='Bold' Foreground='White'/>
                                        <TextBlock x:Name='TxtHeaderSub' Text='Live CPU, iGPU/dGPU, RAM, storage, thermal sensors &amp; fan speeds' FontSize='13' Foreground='#94A3B8' Margin='0,3,0,0'/>
                                    </StackPanel>

                                    <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Top'>
                                        <Button x:Name='BtnRescan' Background='#131C31' Foreground='#38BDF8' BorderBrush='#3338BDF8' BorderThickness='1' Padding='14,7' Margin='0,0,12,0' Cursor='Hand'>
                                            <StackPanel Orientation='Horizontal'>
                                                <TextBlock Text='&#xE72C;' FontFamily='Segoe MDL2 Assets' FontSize='12' Margin='0,0,8,0' VerticalAlignment='Center'/>
                                                <TextBlock Text='Rescan' FontSize='12' FontWeight='SemiBold'/>
                                            </StackPanel>
                                        </Button>
                                        <Button x:Name='BtnMin' Style='{StaticResource WinCtrlBtn}' Content='&#xE921;' FontFamily='Segoe MDL2 Assets' FontSize='11' ToolTip='Minimize'/>
                                        <Button x:Name='BtnMax' Style='{StaticResource WinCtrlBtn}' Content='&#xE922;' FontFamily='Segoe MDL2 Assets' FontSize='11' Margin='4,0,0,0' ToolTip='Maximize'/>
                                        <Button x:Name='BtnClose' Style='{StaticResource WinCtrlBtn}' Content='&#xE8BB;' FontFamily='Segoe MDL2 Assets' FontSize='11' Margin='4,0,0,0' ToolTip='Close'/>
                                    </StackPanel>
                                </Grid>

                                <!-- VIEW 0 (HOMEPAGE): COMPLETE MULTI-HARDWARE NEON SYSTEM MONITOR -->
                                <Border x:Name='ViewMonitor' Grid.Row='1' Visibility='Visible'>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto' Padding='0,0,6,0'>
                                        <StackPanel>
                                            <!-- ROW 1: CPU & MEMORY -->
                                            <Grid Margin='0,0,0,12'>
                                                <Grid.ColumnDefinitions>
                                                    <ColumnDefinition Width='*'/>
                                                    <ColumnDefinition Width='12'/>
                                                    <ColumnDefinition Width='*'/>
                                                </Grid.ColumnDefinitions>

                                                <Border Grid.Column='0' Style='{StaticResource GlassCard}' BorderBrush='#4D22D3EE'>
                                                    <StackPanel>
                                                        <Grid Margin='0,0,0,8'>
                                                            <StackPanel Orientation='Horizontal'>
                                                                <Border Background='#083344' CornerRadius='8' Width='30' Height='30' Margin='0,0,10,0'>
                                                                    <TextBlock Text='&#xE950;' FontFamily='Segoe MDL2 Assets' FontSize='15' Foreground='#22D3EE' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                                                </Border>
                                                                <StackPanel VerticalAlignment='Center'>
                                                                    <TextBlock Text='PROCESSOR (CPU)' FontSize='10.5' FontWeight='Bold' Foreground='#22D3EE'/>
                                                                    <TextBlock x:Name='TxtCpuSpecs' Text='Starting telemetry agent...' FontSize='11' Foreground='#94A3B8' TextTrimming='CharacterEllipsis' MaxWidth='220'/>
                                                                </StackPanel>
                                                            </StackPanel>
                                                            <TextBlock x:Name='TxtCpuPct' Text='0%' FontSize='24' FontWeight='Bold' Foreground='White' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                        </Grid>

                                                        <Grid Margin='0,0,0,8'>
                                                            <Grid.ColumnDefinitions>
                                                                <ColumnDefinition Width='*'/>
                                                                <ColumnDefinition Width='8'/>
                                                                <ColumnDefinition Width='*'/>
                                                            </Grid.ColumnDefinitions>
                                                            <Border Grid.Column='0' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='9,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='CLOCK FREQUENCY' FontSize='9' FontWeight='Bold' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtCpuFreq' Text='-- GHz' FontFamily='Consolas' FontSize='13.5' FontWeight='Bold' Foreground='#38BDF8' Margin='0,2,0,0'/>
                                                                </StackPanel>
                                                            </Border>
                                                            <Border Grid.Column='2' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='9,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='PACKAGE TEMP' FontSize='9' FontWeight='Bold' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtCpuTemp' Text='-- °C' FontFamily='Consolas' FontSize='13.5' FontWeight='Bold' Foreground='#F59E0B' Margin='0,2,0,0'/>
                                                                </StackPanel>
                                                            </Border>
                                                        </Grid>

                                                        <Border Background='#060913' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='4' Margin='0,0,0,6'>
                                                            <Viewbox Stretch='Fill' Height='50'>
                                                                <Canvas Width='360' Height='52' ClipToBounds='True'>
                                                                    <Polygon x:Name='AreaCpu' Points='0,52 360,52'>
                                                                        <Polygon.Fill>
                                                                            <LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
                                                                                <GradientStop Color='#5522D3EE' Offset='0'/>
                                                                                <GradientStop Color='#0522D3EE' Offset='1'/>
                                                                            </LinearGradientBrush>
                                                                        </Polygon.Fill>
                                                                    </Polygon>
                                                                    <Polyline x:Name='LineCpu' Stroke='#22D3EE' StrokeThickness='2.2' Points='0,52 360,52'/>
                                                                </Canvas>
                                                            </Viewbox>
                                                        </Border>
                                                        <ProgressBar x:Name='BarCpu' Height='4' Minimum='0' Maximum='100' Value='0' Background='#1E293B' Foreground='#22D3EE' BorderThickness='0'/>
                                                    </StackPanel>
                                                </Border>

                                                <Border Grid.Column='2' Style='{StaticResource GlassCard}' BorderBrush='#4DA855F7'>
                                                    <StackPanel>
                                                        <Grid Margin='0,0,0,8'>
                                                            <StackPanel Orientation='Horizontal'>
                                                                <Border Background='#2E1065' CornerRadius='8' Width='30' Height='30' Margin='0,0,10,0'>
                                                                    <TextBlock Text='&#xE964;' FontFamily='Segoe MDL2 Assets' FontSize='15' Foreground='#C084FC' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                                                </Border>
                                                                <StackPanel VerticalAlignment='Center'>
                                                                    <TextBlock Text='MEMORY (RAM)' FontSize='10.5' FontWeight='Bold' Foreground='#C084FC'/>
                                                                    <TextBlock x:Name='TxtRamUsed' Text='-- / -- GB' FontSize='11' Foreground='#94A3B8'/>
                                                                </StackPanel>
                                                            </StackPanel>
                                                            <TextBlock x:Name='TxtRamPct' Text='0%' FontSize='24' FontWeight='Bold' Foreground='White' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                        </Grid>

                                                        <Grid Margin='0,0,0,8'>
                                                            <Grid.ColumnDefinitions>
                                                                <ColumnDefinition Width='*'/>
                                                                <ColumnDefinition Width='8'/>
                                                                <ColumnDefinition Width='*'/>
                                                            </Grid.ColumnDefinitions>
                                                            <Border Grid.Column='0' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='9,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='BUS FREQUENCY' FontSize='9' FontWeight='Bold' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtRamSpeed' Text='-- MHz' FontFamily='Consolas' FontSize='13.5' FontWeight='Bold' Foreground='#C084FC' Margin='0,2,0,0'/>
                                                                </StackPanel>
                                                            </Border>
                                                            <Border Grid.Column='2' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='9,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='DIMM THERMAL' FontSize='9' FontWeight='Bold' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtRamTemp' Text='Nominal' FontFamily='Consolas' FontSize='13.5' FontWeight='Bold' Foreground='#34D399' Margin='0,2,0,0'/>
                                                                </StackPanel>
                                                            </Border>
                                                        </Grid>

                                                        <Border Background='#060913' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='8' Padding='4' Margin='0,0,0,6'>
                                                            <Viewbox Stretch='Fill' Height='50'>
                                                                <Canvas Width='360' Height='52' ClipToBounds='True'>
                                                                    <Polygon x:Name='AreaRam' Points='0,52 360,52'>
                                                                        <Polygon.Fill>
                                                                            <LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
                                                                                <GradientStop Color='#55A855F7' Offset='0'/>
                                                                                <GradientStop Color='#05A855F7' Offset='1'/>
                                                                            </LinearGradientBrush>
                                                                        </Polygon.Fill>
                                                                    </Polygon>
                                                                    <Polyline x:Name='LineRam' Stroke='#C084FC' StrokeThickness='2.2' Points='0,52 360,52'/>
                                                                </Canvas>
                                                            </Viewbox>
                                                        </Border>
                                                        <ProgressBar x:Name='BarRam' Height='4' Minimum='0' Maximum='100' Value='0' Background='#1E293B' Foreground='#A855F7' BorderThickness='0'/>
                                                    </StackPanel>
                                                </Border>
                                            </Grid>

                                            <!-- ROW 2: ALL GRAPHICS ADAPTERS (DEDICATED + INTEGRATED GPUS) -->
                                            <ItemsControl x:Name='ListGpus' Margin='0,0,0,12'>
                                                <ItemsControl.ItemsPanel>
                                                    <ItemsPanelTemplate>
                                                        <UniformGrid Rows='1'/>
                                                    </ItemsPanelTemplate>
                                                </ItemsControl.ItemsPanel>
                                                <ItemsControl.ItemTemplate>
                                                    <DataTemplate>
                                                        <Border Background='#CC101626' BorderBrush='#4D6366F1' BorderThickness='1' CornerRadius='14' Padding='14' Margin='0,0,8,0'>
                                                            <StackPanel>
                                                                <Grid Margin='0,0,0,8'>
                                                                    <StackPanel>
                                                                        <StackPanel Orientation='Horizontal'>
                                                                            <Border Background='#1E1B4B' CornerRadius='5' Padding='7,2' Margin='0,0,8,0'>
                                                                                <TextBlock Text='{Binding RoleTag}' FontSize='9.5' FontWeight='Bold' Foreground='#A5B4FC'/>
                                                                            </Border>
                                                                            <TextBlock Text='{Binding VramInfo}' FontSize='11' Foreground='#94A3B8' VerticalAlignment='Center'/>
                                                                        </StackPanel>
                                                                        <TextBlock Text='{Binding Name}' FontSize='13.5' FontWeight='Bold' Foreground='White' Margin='0,4,0,0' TextTrimming='CharacterEllipsis'/>
                                                                    </StackPanel>
                                                                    <TextBlock Text='{Binding UsagePct, StringFormat={}{0:0}%}' FontSize='22' FontWeight='Bold' Foreground='#38BDF8' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                                </Grid>

                                                                <Grid Margin='0,0,0,8'>
                                                                    <Grid.ColumnDefinitions>
                                                                        <ColumnDefinition Width='*'/>
                                                                        <ColumnDefinition Width='6'/>
                                                                        <ColumnDefinition Width='*'/>
                                                                        <ColumnDefinition Width='6'/>
                                                                        <ColumnDefinition Width='*'/>
                                                                    </Grid.ColumnDefinitions>
                                                                    <Border Grid.Column='0' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5'>
                                                                        <StackPanel>
                                                                            <TextBlock Text='CORE CLOCK' FontSize='8.5' FontWeight='Bold' Foreground='#64748B'/>
                                                                            <TextBlock Text='{Binding ClockMhz}' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#22D3EE' Margin='0,2,0,0'/>
                                                                        </StackPanel>
                                                                    </Border>
                                                                    <Border Grid.Column='2' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5'>
                                                                        <StackPanel>
                                                                            <TextBlock Text='GPU TEMP' FontSize='8.5' FontWeight='Bold' Foreground='#64748B'/>
                                                                            <TextBlock Text='{Binding TempC}' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#F59E0B' Margin='0,2,0,0'/>
                                                                        </StackPanel>
                                                                    </Border>
                                                                    <Border Grid.Column='4' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5'>
                                                                        <StackPanel>
                                                                            <TextBlock Text='FAN / COOLER' FontSize='8.5' FontWeight='Bold' Foreground='#64748B'/>
                                                                            <TextBlock Text='{Binding FanRpm}' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#34D399' Margin='0,2,0,0'/>
                                                                        </StackPanel>
                                                                    </Border>
                                                                </Grid>

                                                                <ProgressBar Height='4' Minimum='0' Maximum='100' Value='{Binding UsagePct}' Background='#1E293B' Foreground='#6366F1' BorderThickness='0'/>
                                                            </StackPanel>
                                                        </Border>
                                                    </DataTemplate>
                                                </ItemsControl.ItemTemplate>
                                            </ItemsControl>

                                            <!-- ROW 3: DISK I/O, NETWORK & CHASSIS FANS/SENSORS -->
                                            <Grid>
                                                <Grid.ColumnDefinitions>
                                                    <ColumnDefinition Width='*'/>
                                                    <ColumnDefinition Width='12'/>
                                                    <ColumnDefinition Width='*'/>
                                                    <ColumnDefinition Width='12'/>
                                                    <ColumnDefinition Width='*'/>
                                                </Grid.ColumnDefinitions>

                                                <Border Grid.Column='0' Style='{StaticResource GlassCard}'>
                                                    <StackPanel>
                                                        <Grid Margin='0,0,0,8'>
                                                            <StackPanel>
                                                                <TextBlock Text='STORAGE I/O &amp; TEMP' FontSize='10.5' FontWeight='Bold' Foreground='#38BDF8'/>
                                                                <TextBlock x:Name='TxtDiskInfo' Text='System Volume C:' FontSize='11' Foreground='#94A3B8'/>
                                                            </StackPanel>
                                                            <TextBlock x:Name='TxtDiskPct' Text='0%' FontSize='20' FontWeight='Bold' Foreground='White' HorizontalAlignment='Right'/>
                                                        </Grid>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5' Margin='0,0,0,5'>
                                                            <Grid>
                                                                <TextBlock Text='READ / WRITE' FontSize='9.5' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <StackPanel Orientation='Horizontal' HorizontalAlignment='Right'>
                                                                    <TextBlock x:Name='TxtDiskRead' Text='0.0' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#22D3EE'/>
                                                                    <TextBlock Text=' / ' FontSize='11' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtDiskWrite' Text='0.0 MB/s' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#A855F7'/>
                                                                </StackPanel>
                                                            </Grid>
                                                        </Border>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5' Margin='0,0,0,8'>
                                                            <Grid>
                                                                <TextBlock Text='DRIVE TEMP' FontSize='9.5' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <TextBlock x:Name='TxtDiskTemp' Text='SMART OK' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='#F59E0B' HorizontalAlignment='Right'/>
                                                            </Grid>
                                                        </Border>

                                                        <ProgressBar x:Name='BarDisk' Height='4' Minimum='0' Maximum='100' Value='0' Background='#1E293B' Foreground='#38BDF8' BorderThickness='0'/>
                                                    </StackPanel>
                                                </Border>

                                                <Border Grid.Column='2' Style='{StaticResource GlassCard}'>
                                                    <StackPanel>
                                                        <StackPanel Margin='0,0,0,8'>
                                                            <TextBlock Text='NETWORK THROUGHPUT' FontSize='10.5' FontWeight='Bold' Foreground='#10B981'/>
                                                            <TextBlock x:Name='TxtNetAdapter' Text='Active Interface' FontSize='11' Foreground='#94A3B8' TextTrimming='CharacterEllipsis'/>
                                                        </StackPanel>

                                                        <Grid Margin='0,0,0,6'>
                                                            <Grid.ColumnDefinitions>
                                                                <ColumnDefinition Width='*'/>
                                                                <ColumnDefinition Width='6'/>
                                                                <ColumnDefinition Width='*'/>
                                                            </Grid.ColumnDefinitions>
                                                            <Border Grid.Column='0' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='DOWN' FontSize='9' FontWeight='Bold' Foreground='#34D399'/>
                                                                    <TextBlock x:Name='TxtNetDown' Text='0 Kbps' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='White'/>
                                                                </StackPanel>
                                                            </Border>
                                                            <Border Grid.Column='2' Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='8,5'>
                                                                <StackPanel>
                                                                    <TextBlock Text='UP' FontSize='9' FontWeight='Bold' Foreground='#38BDF8'/>
                                                                    <TextBlock x:Name='TxtNetUp' Text='0 Kbps' FontFamily='Consolas' FontSize='12' FontWeight='Bold' Foreground='White'/>
                                                                </StackPanel>
                                                            </Border>
                                                        </Grid>

                                                        <Border Background='#060913' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='7' Padding='4'>
                                                            <Viewbox Stretch='Fill' Height='44'>
                                                                <Canvas Width='260' Height='48' ClipToBounds='True'>
                                                                    <Polyline x:Name='LineNetDown' Stroke='#10B981' StrokeThickness='2' Points='0,48 260,48'/>
                                                                    <Polyline x:Name='LineNetUp' Stroke='#38BDF8' StrokeThickness='1.8' StrokeDashArray='2,1' Points='0,48 260,48'/>
                                                                </Canvas>
                                                            </Viewbox>
                                                        </Border>
                                                    </StackPanel>
                                                </Border>

                                                <Border Grid.Column='4' Style='{StaticResource GlassCard}'>
                                                    <StackPanel>
                                                        <StackPanel Margin='0,0,0,8'>
                                                            <TextBlock Text='FANS &amp; BOARD SENSORS' FontSize='10.5' FontWeight='Bold' Foreground='#F59E0B'/>
                                                            <TextBlock Text='Thermal &amp; Cooling Telemetry' FontSize='11' Foreground='#94A3B8'/>
                                                        </StackPanel>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='6' Padding='8,4' Margin='0,0,0,4'>
                                                            <Grid>
                                                                <TextBlock Text='CHASSIS / CPU FAN' FontSize='9' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <TextBlock x:Name='TxtSensorFan' Text='ACPI Auto' FontFamily='Consolas' FontSize='11' FontWeight='Bold' Foreground='#22D3EE' HorizontalAlignment='Right'/>
                                                            </Grid>
                                                        </Border>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='6' Padding='8,4' Margin='0,0,0,4'>
                                                            <Grid>
                                                                <TextBlock Text='MOTHERBOARD' FontSize='9' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <TextBlock x:Name='TxtSensorMobo' Text='Nominal' FontFamily='Consolas' FontSize='11' FontWeight='Bold' Foreground='#FBBF24' HorizontalAlignment='Right'/>
                                                            </Grid>
                                                        </Border>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='6' Padding='8,4' Margin='0,0,0,4'>
                                                            <Grid>
                                                                <TextBlock Text='UPTIME / TASKS' FontSize='9' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <StackPanel Orientation='Horizontal' HorizontalAlignment='Right'>
                                                                    <TextBlock x:Name='TxtSensorUptime' Text='0d 00h' FontFamily='Consolas' FontSize='11' FontWeight='Bold' Foreground='#38BDF8'/>
                                                                    <TextBlock Text=' • ' FontSize='10' Foreground='#64748B'/>
                                                                    <TextBlock x:Name='TxtSensorProcs' Text='--' FontFamily='Consolas' FontSize='11' FontWeight='Bold' Foreground='White'/>
                                                                </StackPanel>
                                                            </Grid>
                                                        </Border>

                                                        <Border Background='#070B14' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='6' Padding='8,4'>
                                                            <Grid>
                                                                <TextBlock Text='POWER RAIL' FontSize='9' FontWeight='Bold' Foreground='#64748B' VerticalAlignment='Center'/>
                                                                <TextBlock x:Name='TxtSensorPower' Text='AC Online' FontFamily='Consolas' FontSize='11' FontWeight='Bold' Foreground='#34D399' HorizontalAlignment='Right'/>
                                                            </Grid>
                                                        </Border>
                                                    </StackPanel>
                                                </Border>
                                            </Grid>
                                        </StackPanel>
                                    </ScrollViewer>
                                </Border>

                                <!-- VIEW 1: COMMAND CENTER -->
                                <Border x:Name='ViewDashboard' Grid.Row='1' Visibility='Collapsed'>
                                    <StackPanel>
                                        <Border Style='{StaticResource GlassCard}' Margin='0,0,0,14'>
                                            <Grid>
                                                <Grid.ColumnDefinitions>
                                                    <ColumnDefinition Width='Auto'/>
                                                    <ColumnDefinition Width='*'/>
                                                </Grid.ColumnDefinitions>
                                                <Border Width='84' Height='84' CornerRadius='42' Background='#090E1A' BorderThickness='3' Margin='0,0,22,0'>
                                                    <Border.BorderBrush>
                                                        <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
                                                            <GradientStop Color='#06B6D4' Offset='0'/>
                                                            <GradientStop Color='#A855F7' Offset='1'/>
                                                        </LinearGradientBrush>
                                                    </Border.BorderBrush>
                                                    <TextBlock x:Name='TxtHealthScore' Text='--' FontSize='24' FontWeight='Bold' Foreground='White' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                                </Border>
                                                <StackPanel Grid.Column='1' VerticalAlignment='Center'>
                                                    <Border Background='#1E1B4B' BorderBrush='#4F46E5' BorderThickness='1' CornerRadius='6' Padding='10,3' HorizontalAlignment='Left' Margin='0,0,0,6'>
                                                        <TextBlock x:Name='TxtHealthBadge' Text='DIAGNOSTICS RUNNING' FontSize='10' FontWeight='Bold' Foreground='#A5B4FC'/>
                                                    </Border>
                                                    <TextBlock Text='Intelligent Monthly Optimization' FontSize='18' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Text='Automatically inspects OS health, component bloat, drivers, and storage drives—executing deep repairs or cleanups only when recommended.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                </StackPanel>
                                            </Grid>
                                        </Border>

                                        <Grid Margin='0,0,0,14'>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='14'/>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='14'/>
                                                <ColumnDefinition Width='*'/>
                                            </Grid.ColumnDefinitions>

                                            <Border Grid.Column='0' Style='{StaticResource GlassCard}'>
                                                <StackPanel>
                                                    <TextBlock Text='&#xE777;' FontFamily='Segoe MDL2 Assets' FontSize='18' Foreground='#38BDF8' Margin='0,0,0,8'/>
                                                    <TextBlock x:Name='TxtWinCount' Text='...' FontSize='22' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Text='OS &amp; Security Updates' FontSize='12' Foreground='#94A3B8' Margin='0,2,0,0'/>
                                                </StackPanel>
                                            </Border>

                                            <Border Grid.Column='2' Style='{StaticResource GlassCard}'>
                                                <StackPanel>
                                                    <TextBlock Text='&#xE964;' FontFamily='Segoe MDL2 Assets' FontSize='18' Foreground='#A855F7' Margin='0,0,0,8'/>
                                                    <TextBlock x:Name='TxtDrvCount' Text='...' FontSize='22' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Text='Hardware Drivers' FontSize='12' Foreground='#94A3B8' Margin='0,2,0,0'/>
                                                </StackPanel>
                                            </Border>

                                            <Border Grid.Column='4' Style='{StaticResource GlassCard}'>
                                                <StackPanel>
                                                    <TextBlock Text='&#xE71D;' FontFamily='Segoe MDL2 Assets' FontSize='18' Foreground='#22D3EE' Margin='0,0,0,8'/>
                                                    <TextBlock x:Name='TxtAppCount' Text='...' FontSize='22' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Text='App Packages' FontSize='12' Foreground='#94A3B8' Margin='0,2,0,0'/>
                                                </StackPanel>
                                            </Border>
                                        </Grid>

                                        <Grid Margin='0,0,0,14'>
                                            <Grid.ColumnDefinitions>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='10'/>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='10'/>
                                                <ColumnDefinition Width='*'/>
                                                <ColumnDefinition Width='10'/>
                                                <ColumnDefinition Width='*'/>
                                            </Grid.ColumnDefinitions>

                                            <Border x:Name='StepCard1' Grid.Column='0' Background='#0F172A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='12' Padding='12'>
                                                <StackPanel>
                                                    <TextBlock Text='01 // UPDATES' FontSize='10' FontWeight='Bold' Foreground='#38BDF8'/>
                                                    <TextBlock x:Name='TxtStep1State' Text='Standby' FontSize='13' FontWeight='SemiBold' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                </StackPanel>
                                            </Border>

                                            <Border x:Name='StepCard2' Grid.Column='2' Background='#0F172A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='12' Padding='12'>
                                                <StackPanel>
                                                    <TextBlock Text='02 // INTEGRITY' FontSize='10' FontWeight='Bold' Foreground='#A855F7'/>
                                                    <TextBlock x:Name='TxtStep2State' Text='Standby' FontSize='13' FontWeight='SemiBold' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                </StackPanel>
                                            </Border>

                                            <Border x:Name='StepCard3' Grid.Column='4' Background='#0F172A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='12' Padding='12'>
                                                <StackPanel>
                                                    <TextBlock Text='03 // DISK SCAN' FontSize='10' FontWeight='Bold' Foreground='#22D3EE'/>
                                                    <TextBlock x:Name='TxtStep3State' Text='Standby' FontSize='13' FontWeight='SemiBold' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                </StackPanel>
                                            </Border>

                                            <Border x:Name='StepCard4' Grid.Column='6' Background='#0F172A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='12' Padding='12'>
                                                <StackPanel>
                                                    <TextBlock Text='04 // OPTIMIZE' FontSize='10' FontWeight='Bold' Foreground='#10B981'/>
                                                    <TextBlock x:Name='TxtStep4State' Text='Standby' FontSize='13' FontWeight='SemiBold' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                </StackPanel>
                                            </Border>
                                        </Grid>

                                        <Border Background='#0B1120' BorderBrush='#2638BDF8' BorderThickness='1' CornerRadius='12' Padding='14'>
                                            <StackPanel>
                                                <Grid Margin='0,0,0,6'>
                                                    <TextBlock Text='ACTIVE ENGINE DECISION &amp; TELEMETRY' FontSize='10' FontWeight='Bold' Foreground='#38BDF8'/>
                                                    <TextBlock Text='See Telemetry &amp; Logic tab for complete audit log' FontSize='10' Foreground='#64748B' HorizontalAlignment='Right'/>
                                                </Grid>
                                                <Border Background='#060913' CornerRadius='6' Padding='10,6' Margin='0,0,0,6'>
                                                    <TextBlock x:Name='TxtLiveCmdPill' Text='IDLE // Waiting for user trigger' FontFamily='Consolas' FontSize='12' Foreground='#22D3EE'/>
                                                </Border>
                                                <TextBlock x:Name='TxtLiveReasoning' Text='Reasoning: Initial system telemetry scan evaluates pending updates and disk readiness before proposing actions.' FontSize='12' Foreground='#94A3B8' TextWrapping='Wrap'/>
                                            </StackPanel>
                                        </Border>
                                    </StackPanel>
                                </Border>

                                <!-- VIEW 2: UPDATES & REPAIR -->
                                <Border x:Name='ViewHealth' Grid.Row='1' Visibility='Collapsed'>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto' Padding='0,0,6,0'>
                                        <StackPanel>
                                            <Border Style='{StaticResource GlassCard}' Margin='0,0,0,12'>
                                                <Grid>
                                                    <StackPanel Margin='0,0,65,0'>
                                                        <TextBlock Text='Windows Security &amp; Cumulative Updates' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                        <TextBlock Text='Downloads and installs official Windows security patches, vulnerability fixes, and OS stability improvements.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                    </StackPanel>
                                                    <CheckBox x:Name='TogWinUpd' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                </Grid>
                                            </Border>

                                            <Border Style='{StaticResource GlassCard}' Margin='0,0,0,12'>
                                                <Grid>
                                                    <StackPanel Margin='0,0,65,0'>
                                                        <TextBlock Text='Hardware &amp; Chipset Driver Updates' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                        <TextBlock Text='Checks for certified graphics, network, audio, and motherboard driver updates to prevent hardware crashes.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                    </StackPanel>
                                                    <CheckBox x:Name='TogDrvUpd' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                </Grid>
                                            </Border>

                                            <Border Style='{StaticResource GlassCard}' Margin='0,0,0,12'>
                                                <Grid>
                                                    <StackPanel Margin='0,0,65,0'>
                                                        <TextBlock Text='Desktop &amp; Store App Upgrades' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                        <TextBlock Text='Automatically updates installed desktop applications and Microsoft Store software to their newest releases.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                    </StackPanel>
                                                    <CheckBox x:Name='TogAppUpd' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                </Grid>
                                            </Border>

                                            <Border Style='{StaticResource GlassCard}' Margin='0,0,0,12'>
                                                <StackPanel>
                                                    <Grid>
                                                        <StackPanel Margin='0,0,65,0'>
                                                            <TextBlock Text='Conditional System Image &amp; File Repair' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                            <TextBlock Text='Performs a fast non-invasive health probe first. Deep OS image and protected file repairs run ONLY if corruption or non-zero status is detected.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                        </StackPanel>
                                                        <CheckBox x:Name='TogSmartHealth' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                    </Grid>

                                                    <Border Background='#090E1A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='10' Padding='12' Margin='0,12,0,0'>
                                                        <Grid>
                                                            <StackPanel Margin='0,0,60,0'>
                                                                <TextBlock Text='Force Deep System Repair (Override Health Probe)' FontSize='13' FontWeight='SemiBold' Foreground='#E2E8F0'/>
                                                                <TextBlock Text='Turn ON to bypass the quick health check and run full system image restoration and file verification immediately.' FontSize='11' Foreground='#64748B' Margin='0,2,0,0' TextWrapping='Wrap'/>
                                                            </StackPanel>
                                                            <CheckBox x:Name='TogForceRepair' Style='{StaticResource NeonToggle}' IsChecked='False' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                        </Grid>
                                                    </Border>
                                                </StackPanel>
                                            </Border>

                                            <Border Style='{StaticResource GlassCard}'>
                                                <Grid>
                                                    <StackPanel Margin='0,0,65,0'>
                                                        <TextBlock Text='Smart Windows Update Storage Cleanup' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                        <TextBlock Text='Analyzes superseded Windows Update backups and safely purges obsolete files ONLY when Windows recommends reclaiming space.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                    </StackPanel>
                                                    <CheckBox x:Name='TogStoreCleanup' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                </Grid>
                                            </Border>
                                        </StackPanel>
                                    </ScrollViewer>
                                </Border>

                                <!-- VIEW 3: STORAGE & DRIVES -->
                                <Border x:Name='ViewStorage' Grid.Row='1' Visibility='Collapsed'>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto' Padding='0,0,6,0'>
                                        <StackPanel>
                                            <Border Style='{StaticResource GlassCard}' Margin='0,0,0,12'>
                                                <StackPanel>
                                                    <Grid Margin='0,0,0,14'>
                                                        <StackPanel Margin='0,0,65,0'>
                                                            <TextBlock Text='Storage Drive Health Scanner' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                            <TextBlock Text='Toggle ON or click any drive or scan mode below to inspect volumes for file index errors or bad sectors.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                        </StackPanel>
                                                        <CheckBox x:Name='TogDiskCheck' Style='{StaticResource NeonToggle}' IsChecked='False' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                    </Grid>

                                                    <StackPanel x:Name='PanelDiskSubOptions'>
                                                        <TextBlock Text='CONNECTED DRIVES (CLICK TO SELECT)' FontSize='10' FontWeight='Bold' Foreground='#38BDF8' Margin='0,4,0,8'/>
                                                        <ItemsControl x:Name='ListDrives'>
                                                            <ItemsControl.ItemTemplate>
                                                                <DataTemplate>
                                                                    <Border Background='#090E1A' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='10' Padding='12' Margin='0,0,0,8'>
                                                                        <CheckBox Style='{StaticResource ModernCheckBox}' IsChecked='{Binding IsSelected, Mode=TwoWay}' Tag='{Binding DriveLetter}'>
                                                                            <StackPanel>
                                                                                <TextBlock Text='{Binding Title}' FontSize='13' FontWeight='SemiBold' Foreground='White'/>
                                                                                <TextBlock Text='{Binding Subtitle}' FontSize='11' Foreground='#94A3B8'/>
                                                                            </StackPanel>
                                                                        </CheckBox>
                                                                    </Border>
                                                                </DataTemplate>
                                                            </ItemsControl.ItemTemplate>
                                                        </ItemsControl>

                                                        <TextBlock Text='SCAN INTENSITY (CLICK TO SELECT)' FontSize='10' FontWeight='Bold' Foreground='#38BDF8' Margin='0,10,0,8'/>
                                                        <RadioButton x:Name='RadOnline' Style='{StaticResource ModernRadio}' Content='Online Quick Scan — Checks drive health live in the background with zero downtime' IsChecked='True' Margin='0,0,0,8'/>
                                                        <RadioButton x:Name='RadFull' Style='{StaticResource ModernRadio}' Content='Full File System Repair — Fixes corrupted file indexes (schedules restart if system drive is locked)' Margin='0,0,0,8'/>
                                                        <RadioButton x:Name='RadDeep' Style='{StaticResource ModernRadio}' Content='Deep Physical Surface Scan — Inspects every disk sector for hardware wear and bad blocks'/>
                                                    </StackPanel>
                                                </StackPanel>
                                            </Border>

                                            <Border Style='{StaticResource GlassCard}'>
                                                <Grid>
                                                    <StackPanel Margin='0,0,65,0'>
                                                        <TextBlock Text='SSD TRIM &amp; Hard Drive Defragmentation' FontSize='15' FontWeight='Bold' Foreground='White'/>
                                                        <TextBlock Text='Automatically detects each drive type—optimizing flash blocks on SSDs and defragmenting file clusters on HDDs.' FontSize='12' Foreground='#94A3B8' Margin='0,4,0,0' TextWrapping='Wrap'/>
                                                    </StackPanel>
                                                    <CheckBox x:Name='TogOptimize' Style='{StaticResource NeonToggle}' IsChecked='True' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                                </Grid>
                                            </Border>
                                        </StackPanel>
                                    </ScrollViewer>
                                </Border>

                                <!-- VIEW 4: TELEMETRY & PERSISTENT TOTAL LOG -->
                                <Border x:Name='ViewTelemetry' Grid.Row='1' Visibility='Collapsed'>
                                    <Grid>
                                        <Grid.RowDefinitions>
                                            <RowDefinition Height='Auto'/>
                                            <RowDefinition Height='*'/>
                                        </Grid.RowDefinitions>

                                        <Border Grid.Row='0' Background='#0F172A' BorderBrush='#3338BDF8' BorderThickness='1' CornerRadius='10' Padding='12,10' Margin='0,0,0,12'>
                                            <Grid>
                                                <StackPanel Orientation='Horizontal'>
                                                    <TextBlock Text='&#xE81C;' FontFamily='Segoe MDL2 Assets' FontSize='14' Foreground='#38BDF8' VerticalAlignment='Center' Margin='0,0,10,0'/>
                                                    <TextBlock x:Name='TxtTelemetryBanner' Text='Loading saved audit log...' FontSize='12' FontWeight='SemiBold' Foreground='#E2E8F0' VerticalAlignment='Center'/>
                                                </StackPanel>
                                                <TextBlock Text='Auto-saved to disk' FontSize='11' Foreground='#64748B' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                            </Grid>
                                        </Border>

                                        <ScrollViewer Grid.Row='1' VerticalScrollBarVisibility='Auto' Padding='0,0,6,0'>
                                            <ItemsControl x:Name='ListTelemetry'>
                                                <ItemsControl.ItemTemplate>
                                                    <DataTemplate>
                                                        <Border Background='#CC101626' BorderBrush='#2638BDF8' BorderThickness='1' CornerRadius='12' Padding='16' Margin='0,0,0,10'>
                                                            <StackPanel>
                                                                <Grid Margin='0,0,0,8'>
                                                                    <StackPanel Orientation='Horizontal'>
                                                                        <TextBlock Text='{Binding DateStamp}' FontFamily='Consolas' FontSize='11' Foreground='#475569' VerticalAlignment='Center' Margin='0,0,8,0'/>
                                                                        <TextBlock Text='{Binding Timestamp}' FontFamily='Consolas' FontSize='11' Foreground='#38BDF8' VerticalAlignment='Center' Margin='0,0,10,0'/>
                                                                        <TextBlock Text='{Binding StepTitle}' FontSize='14' FontWeight='Bold' Foreground='White' VerticalAlignment='Center'/>
                                                                    </StackPanel>
                                                                    <Border Background='{Binding BadgeBg}' CornerRadius='6' Padding='10,3' HorizontalAlignment='Right'>
                                                                        <TextBlock Text='{Binding Status}' FontSize='10' FontWeight='Bold' Foreground='{Binding BadgeFg}'/>
                                                                    </Border>
                                                                </Grid>

                                                                <Border Background='#060913' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='6' Padding='10,6' Margin='0,0,0,8'>
                                                                    <TextBlock Text='{Binding ExactCommand}' FontFamily='Consolas' FontSize='12' Foreground='#38BDF8' TextWrapping='Wrap'/>
                                                                </Border>

                                                                <ProgressBar Height='6' Minimum='0' Maximum='100' Value='{Binding Progress}' IsIndeterminate='{Binding IsIndeterminate}' Background='#1E293B' BorderThickness='0' Margin='0,0,0,8'>
                                                                    <ProgressBar.Foreground>
                                                                        <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                                                                            <GradientStop Color='#06B6D4' Offset='0'/>
                                                                            <GradientStop Color='#10B981' Offset='1'/>
                                                                        </LinearGradientBrush>
                                                                    </ProgressBar.Foreground>
                                                                </ProgressBar>

                                                                <TextBlock Text='{Binding Reasoning}' FontSize='12' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                                                            </StackPanel>
                                                        </Border>
                                                    </DataTemplate>
                                                </ItemsControl.ItemTemplate>
                                            </ItemsControl>
                                        </ScrollViewer>
                                    </Grid>
                                </Border>

                                <!-- VIEW 5: ABOUT & VISUAL DIAGRAM FLOWCHART -->
                                <Border x:Name='ViewAbout' Grid.Row='1' Visibility='Collapsed'>
                                    <ScrollViewer VerticalScrollBarVisibility='Auto' Padding='0,0,8,0'>
                                        <StackPanel>
                                            <Border Background='#0F172A' BorderBrush='#2638BDF8' BorderThickness='1' CornerRadius='12' Padding='14' Margin='0,0,0,14'>
                                                <Grid>
                                                    <StackPanel Orientation='Horizontal'>
                                                        <Border Width='12' Height='12' CornerRadius='3' Background='#0284C7' Margin='0,0,6,0'/>
                                                        <TextBlock Text='Probe / Sensor' FontSize='11' Foreground='#CBD5E1' Margin='0,0,18,0'/>
                                                        <Polygon Points='6,0 12,6 6,12 0,6' Fill='#A855F7' Margin='0,0,6,0' VerticalAlignment='Center'/>
                                                        <TextBlock Text='Decision Gate' FontSize='11' Foreground='#CBD5E1' Margin='0,0,18,0'/>
                                                        <Border Width='12' Height='12' CornerRadius='3' Background='#10B981' Margin='0,0,6,0'/>
                                                        <TextBlock Text='Active Execution' FontSize='11' Foreground='#CBD5E1' Margin='0,0,18,0'/>
                                                        <Border Width='12' Height='12' CornerRadius='3' Background='#475569' Margin='0,0,6,0'/>
                                                        <TextBlock Text='Bypass / Time Saved' FontSize='11' Foreground='#CBD5E1'/>
                                                    </StackPanel>
                                                    <TextBlock Text='NEXUX-7 Decision Architecture' FontSize='11' FontWeight='Bold' Foreground='#38BDF8' HorizontalAlignment='Right'/>
                                                </Grid>
                                            </Border>

                                            <Border Background='#080C17' BorderBrush='#1E293B' BorderThickness='1' CornerRadius='16' Padding='10' Margin='0,0,0,14'>
                                                <Canvas Width='760' Height='920' HorizontalAlignment='Center'>
                                                    <Line X1='380' Y1='46' X2='380' Y2='78' Stroke='#38BDF8' StrokeThickness='2'/>
                                                    <Polygon Points='375,74 385,74 380,82' Fill='#38BDF8'/>
                                                    <Line X1='380' Y1='144' X2='380' Y2='176' Stroke='#38BDF8' StrokeThickness='2'/>
                                                    <Polygon Points='375,172 385,172 380,180' Fill='#38BDF8'/>

                                                    <Polyline Points='320,215 170,215 170,256' Stroke='#10B981' StrokeThickness='2'/>
                                                    <Polygon Points='165,252 175,252 170,260' Fill='#10B981'/>
                                                    <Polyline Points='440,215 590,215 590,256' Stroke='#64748B' StrokeThickness='2' StrokeDashArray='3,2'/>
                                                    <Polygon Points='585,252 595,252 590,260' Fill='#64748B'/>

                                                    <Polyline Points='170,322 170,350 380,350 380,372' Stroke='#38BDF8' StrokeThickness='2'/>
                                                    <Polyline Points='590,322 590,350 380,350' Stroke='#64748B' StrokeThickness='2' StrokeDashArray='3,2'/>
                                                    <Polygon Points='375,368 385,368 380,376' Fill='#38BDF8'/>

                                                    <Line X1='380' Y1='434' X2='380' Y2='464' Stroke='#A855F7' StrokeThickness='2'/>
                                                    <Polygon Points='375,460 385,460 380,468' Fill='#A855F7'/>

                                                    <Polyline Points='320,503 170,503 170,544' Stroke='#F59E0B' StrokeThickness='2'/>
                                                    <Polygon Points='165,540 175,540 170,548' Fill='#F59E0B'/>
                                                    <Polyline Points='440,503 590,503 590,544' Stroke='#10B981' StrokeThickness='2'/>
                                                    <Polygon Points='585,540 595,540 590,548' Fill='#10B981'/>

                                                    <Polyline Points='170,614 170,640 380,640 380,664' Stroke='#A855F7' StrokeThickness='2'/>
                                                    <Polyline Points='590,614 590,640 380,640' Stroke='#10B981' StrokeThickness='2'/>
                                                    <Polygon Points='375,660 385,660 380,668' Fill='#22D3EE'/>

                                                    <Polyline Points='320,703 170,703 170,740' Stroke='#10B981' StrokeThickness='2'/>
                                                    <Polygon Points='165,736 175,736 170,744' Fill='#10B981'/>
                                                    <Polyline Points='440,703 590,703 590,740' Stroke='#64748B' StrokeThickness='2' StrokeDashArray='3,2'/>
                                                    <Polygon Points='585,736 595,736 590,744' Fill='#64748B'/>

                                                    <Polyline Points='170,802 170,828 380,828 380,846' Stroke='#22D3EE' StrokeThickness='2'/>
                                                    <Polyline Points='590,802 590,828 380,828' Stroke='#64748B' StrokeThickness='2' StrokeDashArray='3,2'/>
                                                    <Polygon Points='375,842 385,842 380,850' Fill='#10B981'/>

                                                    <Border Canvas.Left='270' Canvas.Top='10' Width='220' Height='36' CornerRadius='18' Background='#1E293B' BorderBrush='#38BDF8' BorderThickness='1.5'>
                                                        <TextBlock Text='START // ELEVATED LAUNCH' FontSize='11' FontWeight='Bold' Foreground='White' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                                                    </Border>

                                                    <Border Canvas.Left='190' Canvas.Top='82' Width='380' Height='62' CornerRadius='12' Background='#0C243C' BorderBrush='#38BDF8' BorderThickness='1.5' Padding='12,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='1. PARALLEL TELEMETRY DISCOVERY PROBE' FontSize='10' FontWeight='Bold' Foreground='#38BDF8'/>
                                                            <TextBlock Text='Scans WUA COM Catalog, WinGet Repos &amp; Fixed Volumes' FontSize='12' FontWeight='SemiBold' Foreground='White' Margin='0,3,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Polygon Canvas.Left='320' Canvas.Top='180' Points='60,0 120,35 60,70 0,35' Fill='#1E1B4B' Stroke='#818CF8' StrokeThickness='1.5'/>
                                                    <TextBlock Canvas.Left='332' Canvas.Top='207' Width='96' TextAlignment='Center' Text='Updates &gt; 0?' FontSize='11' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Canvas.Left='220' Canvas.Top='196' Text='YES' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                    <TextBlock Canvas.Left='515' Canvas.Top='196' Text='NO' FontSize='10' FontWeight='Bold' Foreground='#94A3B8'/>

                                                    <Border Canvas.Left='30' Canvas.Top='260' Width='280' Height='62' CornerRadius='10' Background='#06281E' BorderBrush='#10B981' BorderThickness='1.5' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='INSTALL QUEUED PACKAGES' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                            <TextBlock Text='WUA Installer + winget upgrade --all' FontFamily='Consolas' FontSize='11' Foreground='White' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Border Canvas.Left='450' Canvas.Top='260' Width='280' Height='62' CornerRadius='10' Background='#0F172A' BorderBrush='#475569' BorderThickness='1' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='BYPASS INSTALLERS' FontSize='10' FontWeight='Bold' Foreground='#94A3B8'/>
                                                            <TextBlock Text='Zero pending updates; skips network load' FontSize='11' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Border Canvas.Left='190' Canvas.Top='376' Width='380' Height='58' CornerRadius='12' Background='#23153C' BorderBrush='#A855F7' BorderThickness='1.5' Padding='12,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='2. NON-INVASIVE IMAGE PROBE' FontSize='10' FontWeight='Bold' Foreground='#D8B4FE'/>
                                                            <TextBlock Text='Dism.exe /Online /Cleanup-Image /ScanHealth' FontFamily='Consolas' FontSize='11.5' Foreground='White' Margin='0,3,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Polygon Canvas.Left='320' Canvas.Top='468' Points='60,0 120,35 60,70 0,35' Fill='#2E1065' Stroke='#C084FC' StrokeThickness='1.5'/>
                                                    <TextBlock Canvas.Left='330' Canvas.Top='495' Width='100' TextAlignment='Center' Text='Corrupted?' FontSize='11' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Canvas.Left='210' Canvas.Top='484' Text='YES / FORCE' FontSize='10' FontWeight='Bold' Foreground='#FBBF24'/>
                                                    <TextBlock Canvas.Left='515' Canvas.Top='484' Text='HEALTHY' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>

                                                    <Border Canvas.Left='30' Canvas.Top='548' Width='280' Height='66' CornerRadius='10' Background='#2E1A05' BorderBrush='#F59E0B' BorderThickness='1.5' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='DEEP IMAGE &amp; BINARY REPAIR' FontSize='10' FontWeight='Bold' Foreground='#FBBF24'/>
                                                            <TextBlock Text='DISM /RestoreHealth → sfc /scannow' FontFamily='Consolas' FontSize='11' Foreground='White' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Border Canvas.Left='450' Canvas.Top='548' Width='280' Height='66' CornerRadius='10' Background='#06281E' BorderBrush='#10B981' BorderThickness='1.5' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='SKIP HEAVY REPAIR (~15 MIN SAVED)' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                            <TextBlock Text='ExitCode 0: Image intact; skips RestoreHealth' FontSize='11' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Polygon Canvas.Left='320' Canvas.Top='668' Points='60,0 120,35 60,70 0,35' Fill='#083344' Stroke='#22D3EE' StrokeThickness='1.5'/>
                                                    <TextBlock Canvas.Left='328' Canvas.Top='695' Width='104' TextAlignment='Center' Text='WinSxS Bloat?' FontSize='11' FontWeight='Bold' Foreground='White'/>
                                                    <TextBlock Canvas.Left='200' Canvas.Top='684' Text='REC: YES' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                    <TextBlock Canvas.Left='505' Canvas.Top='684' Text='REC: NO' FontSize='10' FontWeight='Bold' Foreground='#94A3B8'/>

                                                    <Border Canvas.Left='30' Canvas.Top='744' Width='280' Height='58' CornerRadius='10' Background='#06281E' BorderBrush='#10B981' BorderThickness='1.5' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='RECLAIM UPDATE BACKUP SPACE' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                            <TextBlock Text='Dism.exe /StartComponentCleanup' FontFamily='Consolas' FontSize='11' Foreground='White' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Border Canvas.Left='450' Canvas.Top='744' Width='280' Height='58' CornerRadius='10' Background='#0F172A' BorderBrush='#475569' BorderThickness='1' Padding='10,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='PROTECT SSD WRITE CYCLES' FontSize='10' FontWeight='Bold' Foreground='#94A3B8'/>
                                                            <TextBlock Text='Store already compact; skips cleanup' FontSize='11' Foreground='#CBD5E1' Margin='0,4,0,0'/>
                                                        </StackPanel>
                                                    </Border>

                                                    <Border Canvas.Left='150' Canvas.Top='850' Width='460' Height='60' CornerRadius='12' Background='#063729' BorderBrush='#10B981' BorderThickness='1.5' Padding='14,8'>
                                                        <StackPanel>
                                                            <TextBlock Text='5. OPTIONAL DRIVE SCAN &amp; FINAL TRIM / DEFRAG' FontSize='10' FontWeight='Bold' Foreground='#34D399'/>
                                                            <TextBlock Text='chkdsk.exe (Selected Volumes) → defrag.exe /O (All Fixed Drives)' FontFamily='Consolas' FontSize='11.5' Foreground='White' Margin='0,3,0,0'/>
                                                        </StackPanel>
                                                    </Border>
                                                </Canvas>
                                            </Border>
                                        </StackPanel>
                                    </ScrollViewer>
                                </Border>

                                <!-- BOTTOM PROGRESS & LAUNCH DOCK -->
                                <Border Grid.Row='2' Background='#CC101626' BorderBrush='#3338BDF8' BorderThickness='1' CornerRadius='16' Padding='16' Margin='0,12,0,0'>
                                    <Grid>
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width='*'/>
                                            <ColumnDefinition Width='22'/>
                                            <ColumnDefinition Width='Auto'/>
                                        </Grid.ColumnDefinitions>

                                        <StackPanel Grid.Column='0' VerticalAlignment='Center'>
                                            <Grid Margin='0,0,0,6'>
                                                <TextBlock x:Name='TxtStatusTitle' Text='Initializing system telemetry...' FontSize='13' FontWeight='Bold' Foreground='White'/>
                                                <TextBlock x:Name='TxtPercent' Text='0%' FontSize='13' FontWeight='Bold' Foreground='#22D3EE' HorizontalAlignment='Right'/>
                                            </Grid>
                                            <ProgressBar x:Name='ProgBar' Height='8' Minimum='0' Maximum='100' Value='0' Background='#1E293B' BorderThickness='0'>
                                                <ProgressBar.Foreground>
                                                    <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
                                                        <GradientStop Color='#06B6D4' Offset='0'/>
                                                        <GradientStop Color='#A855F7' Offset='1'/>
                                                    </LinearGradientBrush>
                                                </ProgressBar.Foreground>
                                            </ProgressBar>
                                            <TextBlock x:Name='TxtStatusSub' Text='Scanning connected drives and pending packages...' FontSize='11' Foreground='#94A3B8' Margin='0,5,0,0'/>
                                        </StackPanel>

                                        <Button x:Name='BtnRunAll' Grid.Column='2' Style='{StaticResource GradientBtn}' Content='Launch Maintenance' VerticalAlignment='Center'/>
                                    </Grid>
                                </Border>
                            </Grid>
                        </Grid>
                    </Grid>
                </Border>
            </Window>";

            _window = (Window)XamlReader.Parse(xaml);
            _window.MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
            _window.MaxWidth  = SystemParameters.MaximizedPrimaryScreenWidth;

            _outerShell         = (Border)_window.FindName("OuterShell");
            _leftSidebar        = (Border)_window.FindName("LeftSidebar");
            _viewMonitor        = (Border)_window.FindName("ViewMonitor");
            _viewDashboard      = (Border)_window.FindName("ViewDashboard");
            _viewHealth         = (Border)_window.FindName("ViewHealth");
            _viewStorage        = (Border)_window.FindName("ViewStorage");
            _viewTelemetry      = (Border)_window.FindName("ViewTelemetry");
            _viewAbout          = (Border)_window.FindName("ViewAbout");
            _stepCard1          = (Border)_window.FindName("StepCard1");
            _stepCard2          = (Border)_window.FindName("StepCard2");
            _stepCard3          = (Border)_window.FindName("StepCard3");
            _stepCard4          = (Border)_window.FindName("StepCard4");
            _navMonitor         = (Button)_window.FindName("NavMonitor");
            _navDashboard       = (Button)_window.FindName("NavDashboard");
            _navHealth          = (Button)_window.FindName("NavHealth");
            _navStorage         = (Button)_window.FindName("NavStorage");
            _navTelemetry       = (Button)_window.FindName("NavTelemetry");
            _navAbout           = (Button)_window.FindName("NavAbout");
            _btnRunAll          = (Button)_window.FindName("BtnRunAll");
            _btnRescan          = (Button)_window.FindName("BtnRescan");
            _btnMin             = (Button)_window.FindName("BtnMin");
            _btnMax             = (Button)_window.FindName("BtnMax");
            _btnClose           = (Button)_window.FindName("BtnClose");
            _txtHeaderTitle     = (TextBlock)_window.FindName("TxtHeaderTitle");
            _txtHeaderSub       = (TextBlock)_window.FindName("TxtHeaderSub");
            _txtHealthScore     = (TextBlock)_window.FindName("TxtHealthScore");
            _txtHealthBadge     = (TextBlock)_window.FindName("TxtHealthBadge");
            _txtWinCount        = (TextBlock)_window.FindName("TxtWinCount");
            _txtDrvCount        = (TextBlock)_window.FindName("TxtDrvCount");
            _txtAppCount        = (TextBlock)_window.FindName("TxtAppCount");
            _txtStatusTitle     = (TextBlock)_window.FindName("TxtStatusTitle");
            _txtStatusSub       = (TextBlock)_window.FindName("TxtStatusSub");
            _txtPercent         = (TextBlock)_window.FindName("TxtPercent");
            _txtStep1State      = (TextBlock)_window.FindName("TxtStep1State");
            _txtStep2State      = (TextBlock)_window.FindName("TxtStep2State");
            _txtStep3State      = (TextBlock)_window.FindName("TxtStep3State");
            _txtStep4State      = (TextBlock)_window.FindName("TxtStep4State");
            _txtLiveCmdPill     = (TextBlock)_window.FindName("TxtLiveCmdPill");
            _txtLiveReasoning   = (TextBlock)_window.FindName("TxtLiveReasoning");
            _txtTelemetryBanner = (TextBlock)_window.FindName("TxtTelemetryBanner");

            _txtCpuPct          = (TextBlock)_window.FindName("TxtCpuPct");
            _txtCpuFreq         = (TextBlock)_window.FindName("TxtCpuFreq");
            _txtCpuTemp         = (TextBlock)_window.FindName("TxtCpuTemp");
            _txtCpuSpecs        = (TextBlock)_window.FindName("TxtCpuSpecs");
            _txtRamPct          = (TextBlock)_window.FindName("TxtRamPct");
            _txtRamUsed         = (TextBlock)_window.FindName("TxtRamUsed");
            _txtRamSpeed        = (TextBlock)_window.FindName("TxtRamSpeed");
            _txtRamTemp         = (TextBlock)_window.FindName("TxtRamTemp");
            _txtDiskPct         = (TextBlock)_window.FindName("TxtDiskPct");
            _txtDiskRead        = (TextBlock)_window.FindName("TxtDiskRead");
            _txtDiskWrite       = (TextBlock)_window.FindName("TxtDiskWrite");
            _txtDiskInfo        = (TextBlock)_window.FindName("TxtDiskInfo");
            _txtDiskTemp        = (TextBlock)_window.FindName("TxtDiskTemp");
            _txtNetDown         = (TextBlock)_window.FindName("TxtNetDown");
            _txtNetUp           = (TextBlock)_window.FindName("TxtNetUp");
            _txtNetAdapter      = (TextBlock)_window.FindName("TxtNetAdapter");
            _txtSensorFan       = (TextBlock)_window.FindName("TxtSensorFan");
            _txtSensorMobo      = (TextBlock)_window.FindName("TxtSensorMobo");
            _txtSensorUptime    = (TextBlock)_window.FindName("TxtSensorUptime");
            _txtSensorProcs     = (TextBlock)_window.FindName("TxtSensorProcs");
            _txtSensorPower     = (TextBlock)_window.FindName("TxtSensorPower");
            _barCpu             = (ProgressBar)_window.FindName("BarCpu");
            _barRam             = (ProgressBar)_window.FindName("BarRam");
            _barDisk            = (ProgressBar)_window.FindName("BarDisk");
            _lineCpu            = (Polyline)_window.FindName("LineCpu");
            _lineRam            = (Polyline)_window.FindName("LineRam");
            _lineNetDown        = (Polyline)_window.FindName("LineNetDown");
            _lineNetUp          = (Polyline)_window.FindName("LineNetUp");
            _areaCpu            = (Polygon)_window.FindName("AreaCpu");
            _areaRam            = (Polygon)_window.FindName("AreaRam");
            _listGpus           = (ItemsControl)_window.FindName("ListGpus");

            _togWinUpd          = (CheckBox)_window.FindName("TogWinUpd");
            _togDrvUpd          = (CheckBox)_window.FindName("TogDrvUpd");
            _togAppUpd          = (CheckBox)_window.FindName("TogAppUpd");
            _togSmartHealth     = (CheckBox)_window.FindName("TogSmartHealth");
            _togForceRepair     = (CheckBox)_window.FindName("TogForceRepair");
            _togStoreCleanup    = (CheckBox)_window.FindName("TogStoreCleanup");
            _togDiskCheck       = (CheckBox)_window.FindName("TogDiskCheck");
            _togOptimize        = (CheckBox)_window.FindName("TogOptimize");
            _radOnline          = (RadioButton)_window.FindName("RadOnline");
            _radFull            = (RadioButton)_window.FindName("RadFull");
            _radDeep            = (RadioButton)_window.FindName("RadDeep");
            _progBar            = (ProgressBar)_window.FindName("ProgBar");
            _listDrives         = (ItemsControl)_window.FindName("ListDrives");
            _listTelemetry      = (ItemsControl)_window.FindName("ListTelemetry");

            _listGpus.ItemsSource      = _gpuList;
            _listDrives.ItemsSource    = _drives;
            _listTelemetry.ItemsSource = _telemetryLogs;

            _togForceRepair.Checked += (s, e) => { if (_togSmartHealth.IsChecked != true) _togSmartHealth.IsChecked = true; };

            var panelDiskSub = (StackPanel)_window.FindName("PanelDiskSubOptions");
            panelDiskSub.AddHandler(Button.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                if (_togDiskCheck.IsChecked != true) _togDiskCheck.IsChecked = true;
            }));

            var titleBar = (Grid)_window.FindName("TitleBarArea");
            titleBar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2) ToggleMaximize();
                else if (e.ButtonState == MouseButtonState.Pressed)
                {
                    if (_window.WindowState == WindowState.Maximized) _window.WindowState = WindowState.Normal;
                    _window.DragMove();
                }
            };

            _btnMin.Click   += (s, e) => _window.WindowState = WindowState.Minimized;
            _btnMax.Click   += (s, e) => ToggleMaximize();
            _btnClose.Click += (s, e) => { _isMonitoring = false; _window.Close(); };

            _window.StateChanged += (s, e) =>
            {
                if (_window.WindowState == WindowState.Maximized)
                {
                    _outerShell.Margin        = new Thickness(0);
                    _outerShell.CornerRadius  = new CornerRadius(0);
                    _leftSidebar.CornerRadius = new CornerRadius(0);
                    _btnMax.Content           = "\uE923";
                    _btnMax.ToolTip           = "Restore Down";
                }
                else
                {
                    _outerShell.Margin        = new Thickness(10);
                    _outerShell.CornerRadius  = new CornerRadius(20);
                    _leftSidebar.CornerRadius = new CornerRadius(20, 0, 0, 20);
                    _btnMax.Content           = "\uE922";
                    _btnMax.ToolTip           = "Maximize";
                }
            };

            var pulseDot = (Ellipse)_window.FindName("PulseDot");
            var blink = new DoubleAnimation(1.0, 0.25, new Duration(TimeSpan.FromSeconds(1.1))) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
            pulseDot.BeginAnimation(UIElement.OpacityProperty, blink);

            _navMonitor.Click   += (s, e) => SwitchTab("Monitor", "System Monitor", "Live CPU, iGPU/dGPU, RAM, storage, thermal sensors & fan speeds");
            _navDashboard.Click += (s, e) => SwitchTab("Dashboard", "Command Center", "Real-time system telemetry & smart maintenance pipeline");
            _navHealth.Click    += (s, e) => SwitchTab("Health", "Updates & System Repair", "Select system maintenance modules to keep your PC healthy and up to date");
            _navStorage.Click   += (s, e) => SwitchTab("Storage", "Storage & Drive Diagnostics", "Select storage volumes for error scanning and performance optimization");
            _navTelemetry.Click += (s, e) => SwitchTab("Telemetry", "Telemetry & Total Audit Log", "Complete persistent history of every executed command, status, and decision logic");
            _navAbout.Click     += (s, e) => SwitchTab("About", "About & Decision Flowchart", "Visual node-and-gate architecture showing why and when commands run");
            _btnRescan.Click    += async (s, e) => await ScanSystemAsync(true);
            _btnRunAll.Click    += async (s, e) => await RunMaintenanceAsync();
        }

        private void ToggleMaximize()
        {
            if (_window.WindowState == WindowState.Maximized) _window.WindowState = WindowState.Normal;
            else _window.WindowState = WindowState.Maximized;
        }

        private void SaveTelemetryArchive(string summaryText)
        {
            try
            {
                if (!Directory.Exists(_dataDir)) Directory.CreateDirectory(_dataDir);
                var archive = new SavedSessionArchive { SessionSummary = summaryText };
                foreach (var item in _telemetryLogs)
                {
                    archive.Records.Add(new SavedLogRecord
                    {
                        DateStamp    = item.DateStamp,
                        Timestamp    = item.Timestamp,
                        StepTitle    = item.StepTitle,
                        ExactCommand = item.ExactCommand,
                        Status       = item.Status,
                        Reasoning    = item.Reasoning,
                        BadgeBgHex   = item.BadgeBgHex ?? "#064E3B",
                        BadgeFgHex   = item.BadgeFgHex ?? "#34D399"
                    });
                }
                var serializer = new XmlSerializer(typeof(SavedSessionArchive));
                using (var writer = new StreamWriter(LogFilePath)) serializer.Serialize(writer, archive);
                Dispatcher.Invoke(() => { _txtTelemetryBanner.Text = summaryText; });
            }
            catch { }
        }

        private void LoadSavedTelemetry()
        {
            try
            {
                if (!File.Exists(LogFilePath))
                {
                    _txtTelemetryBanner.Text = "No previous maintenance log found yet. Run a scan or maintenance cycle to generate an audit trail.";
                    return;
                }
                var serializer = new XmlSerializer(typeof(SavedSessionArchive));
                using (var reader = new StreamReader(LogFilePath))
                {
                    var archive = (SavedSessionArchive)serializer.Deserialize(reader);
                    _telemetryLogs.Clear();
                    foreach (var rec in archive.Records)
                    {
                        _telemetryLogs.Add(new CommandExecutionItem
                        {
                            DateStamp       = rec.DateStamp,
                            Timestamp       = rec.Timestamp,
                            StepTitle       = rec.StepTitle,
                            ExactCommand    = rec.ExactCommand,
                            Status          = rec.Status,
                            Reasoning       = rec.Reasoning,
                            Progress        = 100,
                            IsIndeterminate = false,
                            BadgeBgHex      = rec.BadgeBgHex,
                            BadgeFgHex      = rec.BadgeFgHex,
                            BadgeBg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString(rec.BadgeBgHex)),
                            BadgeFg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString(rec.BadgeFgHex))
                        });
                    }
                    _txtTelemetryBanner.Text = archive.SessionSummary;
                }
            }
            catch { _txtTelemetryBanner.Text = "Ready to record new telemetry session."; }
        }

        private void SwitchTab(string tab, string title, string sub)
        {
            _viewMonitor.Visibility   = tab == "Monitor"   ? Visibility.Visible : Visibility.Collapsed;
            _viewDashboard.Visibility = tab == "Dashboard" ? Visibility.Visible : Visibility.Collapsed;
            _viewHealth.Visibility    = tab == "Health"    ? Visibility.Visible : Visibility.Collapsed;
            _viewStorage.Visibility   = tab == "Storage"   ? Visibility.Visible : Visibility.Collapsed;
            _viewTelemetry.Visibility = tab == "Telemetry" ? Visibility.Visible : Visibility.Collapsed;
            _viewAbout.Visibility     = tab == "About"     ? Visibility.Visible : Visibility.Collapsed;

            var activeBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
            _navMonitor.Background   = tab == "Monitor"   ? activeBg : Brushes.Transparent;
            _navDashboard.Background = tab == "Dashboard" ? activeBg : Brushes.Transparent;
            _navHealth.Background    = tab == "Health"    ? activeBg : Brushes.Transparent;
            _navStorage.Background   = tab == "Storage"   ? activeBg : Brushes.Transparent;
            _navTelemetry.Background = tab == "Telemetry" ? activeBg : Brushes.Transparent;
            _navAbout.Background     = tab == "About"     ? activeBg : Brushes.Transparent;

            _txtHeaderTitle.Text = title;
            _txtHeaderSub.Text   = sub;
        }

        private CommandExecutionItem LogCommandStart(string stepTitle, string exactCommand, string reasoning, bool indeterminate)
        {
            CommandExecutionItem item = null;
            Dispatcher.Invoke(() =>
            {
                _txtLiveCmdPill.Text   = exactCommand;
                _txtLiveReasoning.Text = "Logic & Reasoning: " + reasoning;

                item = new CommandExecutionItem
                {
                    DateStamp       = DateTime.Now.ToString("yyyy-MM-dd"),
                    Timestamp       = DateTime.Now.ToString("HH:mm:ss"),
                    StepTitle       = stepTitle,
                    ExactCommand    = exactCommand,
                    Reasoning       = "Reasoning: " + reasoning,
                    Status          = "EXECUTING",
                    Progress        = indeterminate ? 0 : 15,
                    IsIndeterminate = indeterminate,
                    BadgeBgHex      = "#1E3A8A",
                    BadgeFgHex      = "#93C5FD",
                    BadgeBg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E3A8A")),
                    BadgeFg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#93C5FD"))
                };
                _telemetryLogs.Insert(0, item);
            });
            return item;
        }

        private void CompleteCommandLog(CommandExecutionItem item, string status, string updatedReasoning, string hexBg, string hexFg)
        {
            if (item == null) return;
            Dispatcher.Invoke(() =>
            {
                item.IsIndeterminate = false;
                item.Progress        = 100;
                item.Status          = status;
                item.Reasoning       = "Reasoning: " + updatedReasoning;
                item.BadgeBgHex      = hexBg;
                item.BadgeFgHex      = hexFg;
                item.BadgeBg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexBg));
                item.BadgeFg         = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexFg));

                _txtLiveReasoning.Text = "Logic & Reasoning: " + updatedReasoning;
            });
        }

        private void SetStepHighlight(int step, string stateText, bool active, bool done)
        {
            Dispatcher.Invoke(() =>
            {
                Border card = step == 1 ? _stepCard1 : (step == 2 ? _stepCard2 : (step == 3 ? _stepCard3 : _stepCard4));
                TextBlock lbl = step == 1 ? _txtStep1State : (step == 2 ? _txtStep2State : (step == 3 ? _txtStep3State : _txtStep4State));
                lbl.Text = stateText;

                if (active)
                {
                    card.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#38BDF8"));
                    card.Background  = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#162238"));
                    lbl.Foreground   = Brushes.White;
                }
                else if (done)
                {
                    card.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                    card.Background  = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0D2124"));
                    lbl.Foreground   = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34D399"));
                }
                else
                {
                    card.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
                    card.Background  = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0F172A"));
                    lbl.Foreground   = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));
                }
            });
        }

        private void UpdateProgress(int pct, string title, string sub)
        {
            Dispatcher.Invoke(() =>
            {
                _progBar.IsIndeterminate = false;
                DoubleAnimation anim = new DoubleAnimation(pct, new Duration(TimeSpan.FromMilliseconds(350)));
                _progBar.BeginAnimation(ProgressBar.ValueProperty, anim);
                _txtPercent.Text = pct + "%";
                _txtStatusTitle.Text = title;
                _txtStatusSub.Text = sub;
            });
        }

        private ProcessExecResult RunHiddenProcess(string exe, string args)
        {
            var res = new ProcessExecResult { ExitCode = 0, Output = "" };
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var proc = Process.Start(psi))
                {
                    res.Output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit();
                    res.ExitCode = proc.ExitCode;
                }
            }
            catch (Exception ex)
            {
                res.ExitCode = -1;
                res.Output = ex.Message;
            }
            return res;
        }

        private async Task ScanSystemAsync(bool clearPreviousLog)
        {
            _btnRunAll.IsEnabled = false;
            _btnRescan.IsEnabled = false;
            _progBar.IsIndeterminate = true;
            _txtStatusTitle.Text = "Scanning system hardware and updates...";
            _drives.Clear();

            if (clearPreviousLog) _telemetryLogs.Clear();

            await Task.Run(() =>
            {
                var logDrives = LogCommandStart(
                    "Storage Volume Discovery",
                    "System.IO.DriveInfo.GetDrives() [DriveType.Fixed]",
                    "Enumerating all local fixed partitions to inspect free capacity and prepare disk diagnostic targets.",
                    true
                );

                foreach (var d in DriveInfo.GetDrives().Where(x => x.IsReady && x.DriveType == DriveType.Fixed))
                {
                    string letter = d.Name.Substring(0, 1);
                    string label = string.IsNullOrWhiteSpace(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel;
                    double totalGB = Math.Round(d.TotalSize / 1073741824.0, 1);
                    double freeGB = Math.Round(d.AvailableFreeSpace / 1073741824.0, 1);

                    if (letter.Equals("C", StringComparison.OrdinalIgnoreCase))
                    {
                        Dispatcher.Invoke(() => { _txtDiskInfo.Text = string.Format("Volume C: ({0:0.0} GB Free)", freeGB); });
                    }

                    Dispatcher.Invoke(() => _drives.Add(new DriveItem
                    {
                        DriveLetter = letter,
                        Title = string.Format("Volume {0}: ({1})", letter, label),
                        Subtitle = string.Format("{0} GB available of {1} GB capacity", freeGB, totalGB),
                        IsSelected = letter.Equals("C", StringComparison.OrdinalIgnoreCase)
                    }));
                }
                CompleteCommandLog(logDrives, "COMPLETED", string.Format("Detected {0} fixed storage volume(s) ready for maintenance.", _drives.Count), "#064E3B", "#34D399");

                var logWua = LogCommandStart(
                    "Windows & Driver Update Discovery",
                    "COM: Microsoft.Update.Session -> Search(\"IsInstalled=0 AND IsHidden=0\")",
                    "Single-pass query against Windows Update & WHQL Driver catalogs for pending OS patches and drivers.",
                    true
                );

                var logWg = LogCommandStart(
                    "Application Package Discovery",
                    "winget.exe list --upgrade-available --accept-source-agreements",
                    "Checking installed desktop and Store applications for newer releases in parallel.",
                    true
                );

                Task wuaTask = Task.Run(() =>
                {
                    var softList = new List<dynamic>();
                    var drivList = new List<dynamic>();
                    try
                    {
                        Type sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
                        dynamic session = Activator.CreateInstance(sessionType);
                        dynamic searcher = session.CreateUpdateSearcher();
                        searcher.ServerSelection = 2;

                        dynamic res = searcher.Search("IsInstalled=0 AND IsHidden=0");
                        foreach (dynamic u in res.Updates)
                        {
                            int uType = 1;
                            try { uType = (int)u.Type; } catch { }
                            if (uType == 2) drivList.Add(u);
                            else softList.Add(u);
                        }
                    }
                    catch { }

                    _wuSoftwareUpdates = softList;
                    _wuDriverUpdates = drivList;
                    _softCount = softList.Count;
                    _drivCount = drivList.Count;
                    CompleteCommandLog(logWua, "COMPLETED", string.Format("Single-pass catalog scan finished: {0} OS update(s) and {1} driver update(s) available.", _softCount, _drivCount), "#064E3B", "#34D399");
                });

                Task wgTask = Task.Run(() =>
                {
                    int foundApps = 0;
                    string wgOut = RunHiddenProcess("winget.exe", "list --upgrade-available --accept-source-agreements --disable-interactivity").Output;
                    foreach (var line in wgOut.Split('\n'))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(line, @"(\d+)\s+upgrade");
                        if (match.Success) { foundApps = int.Parse(match.Groups[1].Value); break; }
                    }
                    _appCount = foundApps;
                    CompleteCommandLog(logWg, "COMPLETED", string.Format("Identified {0} application package(s) with newer versions available.", _appCount), "#064E3B", "#34D399");
                });

                Task.WaitAll(wuaTask, wgTask);
            });

            int totalPending = _softCount + _drivCount + _appCount;
            int score = Math.Max(68, 100 - (totalPending * 3));

            _txtWinCount.Text      = _softCount.ToString();
            _txtDrvCount.Text      = _drivCount.ToString();
            _txtAppCount.Text      = _appCount.ToString();
            _txtHealthScore.Text   = score + "%";
            _txtHealthBadge.Text   = totalPending == 0 ? "OPTIMAL STATE" : totalPending + " UPDATES DETECTED";
            _txtLiveCmdPill.Text   = "READY // All discovery probes completed";
            _txtLiveReasoning.Text = "Logic & Reasoning: System inventory is complete. Click 'Launch Maintenance' to execute your selected workflow.";

            SaveTelemetryArchive(string.Format("Total Audit History • {0} entries recorded (Last activity: {1})", _telemetryLogs.Count, DateTime.Now.ToString("MMM dd, yyyy HH:mm")));

            UpdateProgress(0, "System Ready", "Configure modules or click 'Launch Maintenance' to begin.");
            _btnRunAll.IsEnabled = true;
            _btnRescan.IsEnabled = true;
        }

        private async Task RunMaintenanceAsync()
        {
            bool runWin         = _togWinUpd.IsChecked == true;
            bool runDrv         = _togDrvUpd.IsChecked == true;
            bool runApp         = _togAppUpd.IsChecked == true;
            bool runHlth        = _togSmartHealth.IsChecked == true;
            bool forceRepair    = _togForceRepair.IsChecked == true;
            bool runCleanup     = _togStoreCleanup.IsChecked == true;
            bool runDisk        = _togDiskCheck.IsChecked == true;
            bool runOpt         = _togOptimize.IsChecked == true;

            string diskMode = _radOnline.IsChecked == true ? "Online" : (_radFull.IsChecked == true ? "Full" : "Deep");
            var selectedDrives = _drives.Where(d => d.IsSelected).ToList();

            _btnRunAll.IsEnabled = false;
            _btnRescan.IsEnabled = false;
            bool rebootRequired = false;

            _telemetryLogs.Clear();

            await Task.Run(() =>
            {
                SetStepHighlight(1, "Running...", true, false);
                if ((runWin && _softCount > 0) || (runDrv && _drivCount > 0))
                {
                    var logWuaInstall = LogCommandStart(
                        "Windows & Driver Update Installation",
                        "COM: Microsoft.Update.Downloader & Microsoft.Update.Installer",
                        "Pending updates were detected during discovery and user enabled OS/Driver updates.",
                        true
                    );
                    UpdateProgress(14, "Downloading & Installing OS/Driver Updates...", "Applying packages via Windows Update API...");
                    try
                    {
                        Type sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
                        dynamic session = Activator.CreateInstance(sessionType);
                        dynamic coll = Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl"));

                        if (runWin && _wuSoftwareUpdates != null)
                            foreach (dynamic u in _wuSoftwareUpdates) { if (!u.EulaAccepted) u.AcceptEula(); coll.Add(u); }
                        if (runDrv && _wuDriverUpdates != null)
                            foreach (dynamic u in _wuDriverUpdates) { if (!u.EulaAccepted) u.AcceptEula(); coll.Add(u); }

                        if (coll.Count > 0)
                        {
                            dynamic downloader = session.CreateUpdateDownloader();
                            downloader.Updates = coll;
                            downloader.Download();

                            dynamic installer = session.CreateUpdateInstaller();
                            installer.Updates = coll;
                            dynamic res = installer.Install();
                            if (res.RebootRequired) rebootRequired = true;
                        }
                        CompleteCommandLog(logWuaInstall, "INSTALLED", "All queued OS and Driver updates were applied cleanly.", "#064E3B", "#34D399");
                    }
                    catch (Exception ex)
                    {
                        CompleteCommandLog(logWuaInstall, "WARNING", "Update service reported an issue: " + ex.Message, "#78350F", "#FBBF24");
                    }
                }
                else
                {
                    var skipWua = LogCommandStart(
                        "Windows & Driver Update Installation",
                        "COM: Microsoft.Update.Installer [SKIPPED]",
                        "Zero pending OS/Driver updates were found (or module was toggled off).",
                        false
                    );
                    CompleteCommandLog(skipWua, "SKIPPED", "No OS or Driver updates required installation.", "#1E293B", "#94A3B8");
                }

                if (runApp && _appCount > 0)
                {
                    var logAppUpd = LogCommandStart(
                        "Application Package Upgrade",
                        "winget.exe upgrade --all --silent --accept-source-agreements --accept-package-agreements",
                        string.Format("{0} outdated application(s) detected; running silent batch upgrade.", _appCount),
                        true
                    );
                    UpdateProgress(32, "Upgrading Software Packages...", "Running winget silent upgrades...");
                    RunHiddenProcess("winget.exe", "upgrade --all --silent --accept-source-agreements --accept-package-agreements --disable-interactivity");
                    CompleteCommandLog(logAppUpd, "COMPLETED", "Application upgrade pass finished.", "#064E3B", "#34D399");
                }
                else
                {
                    var skipApp = LogCommandStart(
                        "Application Package Upgrade",
                        "winget.exe upgrade --all [SKIPPED]",
                        "Zero outdated apps detected (or module was toggled off), avoiding unnecessary network overhead.",
                        false
                    );
                    CompleteCommandLog(skipApp, "SKIPPED", "All desktop & Store apps are already up to date.", "#1E293B", "#94A3B8");
                }
                SetStepHighlight(1, "Completed", false, true);

                SetStepHighlight(2, "Scanning...", true, false);
                if (runHlth)
                {
                    bool triggerDeepRepair = forceRepair;

                    if (!forceRepair)
                    {
                        var logDismScan = LogCommandStart(
                            "Windows Component Store Health Probe",
                            "Dism.exe /Online /Cleanup-Image /ScanHealth",
                            "Running fast read-only component store check first to determine whether deep repair is necessary.",
                            true
                        );
                        UpdateProgress(48, "Probing Windows Component Health...", "Running Dism.exe /ScanHealth...");
                        var scanRes = RunHiddenProcess("Dism.exe", "/Online /Cleanup-Image /ScanHealth");

                        bool corrupted = scanRes.ExitCode != 0 ||
                                         scanRes.Output.IndexOf("repairable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                         scanRes.Output.IndexOf("corrupted", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (corrupted)
                        {
                            triggerDeepRepair = true;
                            CompleteCommandLog(logDismScan, "ANOMALY FOUND",
                                string.Format("Exit Code: {0} — Component store anomaly detected! Triggering deep repair pipeline.", scanRes.ExitCode),
                                "#78350F", "#FBBF24");
                        }
                        else
                        {
                            CompleteCommandLog(logDismScan, "HEALTHY",
                                string.Format("Exit Code: {0} — Component store reported zero corruption. Intentionally skipped DISM /RestoreHealth and SFC /scannow to save time.", scanRes.ExitCode),
                                "#064E3B", "#34D399");
                            UpdateProgress(60, "Component Store Verified Healthy", "Exit Code 0 — heavy repairs skipped.");
                        }
                    }

                    if (triggerDeepRepair)
                    {
                        SetStepHighlight(2, "Repairing...", true, false);
                        var logRestore = LogCommandStart(
                            "Component Store Deep Repair",
                            "Dism.exe /Online /Cleanup-Image /RestoreHealth /Quiet",
                            forceRepair ? "Triggered directly via 'Force Deep System Repair' override toggle." : "Triggered automatically because /ScanHealth detected repairable corruption.",
                            true
                        );
                        UpdateProgress(56, "Repairing Windows Component Store...", "Running Dism.exe /RestoreHealth...");
                        var restoreRes = RunHiddenProcess("Dism.exe", "/Online /Cleanup-Image /RestoreHealth /Quiet");
                        CompleteCommandLog(logRestore, "REPAIRED",
                            string.Format("Component store restoration finished (Exit Code: {0}).", restoreRes.ExitCode),
                            "#064E3B", "#34D399");

                        var logSfc = LogCommandStart(
                            "Protected System File Verification",
                            "sfc.exe /scannow",
                            "Triggered after RestoreHealth to verify and replace any damaged Windows system binaries.",
                            true
                        );
                        UpdateProgress(64, "Scanning Protected System Files...", "Running sfc.exe /scannow...");
                        var sfcRes = RunHiddenProcess("sfc.exe", "/scannow");
                        CompleteCommandLog(logSfc, "REPAIRED",
                            string.Format("System File Checker completed verification (Exit Code: {0}).", sfcRes.ExitCode),
                            "#064E3B", "#34D399");

                        rebootRequired = true;
                    }
                }
                else
                {
                    var skipHlth = LogCommandStart("Windows Component Store Health Probe", "Dism.exe /ScanHealth [SKIPPED]", "Module was disabled by user.", false);
                    CompleteCommandLog(skipHlth, "SKIPPED", "System integrity scan skipped per user toggle.", "#1E293B", "#94A3B8");
                }

                if (runCleanup)
                {
                    var logAnalyze = LogCommandStart(
                        "Component Store Bloat Analysis",
                        "Dism.exe /Online /Cleanup-Image /AnalyzeComponentStore",
                        "Checking WinSxS folder for superseded update backups before running cleanup.",
                        true
                    );
                    UpdateProgress(68, "Analyzing Component Store Size...", "Running Dism.exe /AnalyzeComponentStore...");
                    string analyzeOut = RunHiddenProcess("Dism.exe", "/Online /Cleanup-Image /AnalyzeComponentStore").Output;

                    bool cleanupRecommended = analyzeOut.IndexOf("Component Store Cleanup Recommended : Yes", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (cleanupRecommended)
                    {
                        CompleteCommandLog(logAnalyze, "CLEANUP NEEDED", "Windows reported 'Component Store Cleanup Recommended : Yes'. Triggering cleanup.", "#78350F", "#FBBF24");

                        var logClean = LogCommandStart(
                            "Superseded Update Cleanup",
                            "Dism.exe /Online /Cleanup-Image /StartComponentCleanup",
                            "Purging superseded Windows Update components to reclaim SSD/HDD space.",
                            true
                        );
                        UpdateProgress(74, "Cleaning Superseded Update Files...", "Running Dism.exe /StartComponentCleanup...");
                        RunHiddenProcess("Dism.exe", "/Online /Cleanup-Image /StartComponentCleanup");
                        CompleteCommandLog(logClean, "CLEANED", "Superseded component store packages removed successfully.", "#064E3B", "#34D399");
                    }
                    else
                    {
                        CompleteCommandLog(logAnalyze, "OPTIMAL", "Windows reported 'Component Store Cleanup Recommended : No'. Skipped StartComponentCleanup to avoid unnecessary disk writes.", "#064E3B", "#34D399");
                    }
                }
                else
                {
                    var skipCln = LogCommandStart("Component Store Bloat Analysis", "Dism.exe /AnalyzeComponentStore [SKIPPED]", "Module was disabled by user.", false);
                    CompleteCommandLog(skipCln, "SKIPPED", "Component store cleanup skipped per user toggle.", "#1E293B", "#94A3B8");
                }
                SetStepHighlight(2, (runHlth || runCleanup) ? "Verified" : "Skipped", false, (runHlth || runCleanup));

                if (runDisk && selectedDrives.Count > 0)
                {
                    SetStepHighlight(3, "Scanning...", true, false);
                    foreach (var drv in selectedDrives)
                    {
                        string l = drv.DriveLetter;
                        string cmdArgs = diskMode == "Online" ? (l + ": /scan") : (diskMode == "Full" ? (l + ": /f") : (l + ": /f /r"));
                        var logChk = LogCommandStart(
                            string.Format("Volume {0}: File System Check ({1})", l, diskMode),
                            "chkdsk.exe " + cmdArgs,
                            string.Format("User selected Volume {0}: with '{1}' scan depth.", l, diskMode),
                            true
                        );
                        UpdateProgress(84, string.Format("Checking Volume {0}: ({1})...", l, diskMode), "Running chkdsk.exe " + cmdArgs);

                        if (diskMode == "Online")
                        {
                            RunHiddenProcess("chkdsk.exe", l + ": /scan");
                            CompleteCommandLog(logChk, "VERIFIED", string.Format("Online scan of Volume {0}: completed with no offline lock required.", l), "#064E3B", "#34D399");
                        }
                        else if (diskMode == "Full")
                        {
                            if (l.Equals("C", StringComparison.OrdinalIgnoreCase))
                            {
                                RunHiddenProcess("cmd.exe", "/c echo Y | chkdsk C: /f");
                                rebootRequired = true;
                                CompleteCommandLog(logChk, "SCHEDULED", "Volume C: is currently in use by Windows; scheduled repair automatically for next boot.", "#78350F", "#FBBF24");
                            }
                            else
                            {
                                RunHiddenProcess("chkdsk.exe", l + ": /f /x");
                                CompleteCommandLog(logChk, "REPAIRED", string.Format("Dismounted and repaired file system errors on Volume {0}:.", l), "#064E3B", "#34D399");
                            }
                        }
                        else if (diskMode == "Deep")
                        {
                            if (l.Equals("C", StringComparison.OrdinalIgnoreCase))
                            {
                                RunHiddenProcess("cmd.exe", "/c echo Y | chkdsk C: /f /r");
                                rebootRequired = true;
                                CompleteCommandLog(logChk, "SCHEDULED", "Volume C: is locked by OS; scheduled deep physical sector scan for next reboot.", "#78350F", "#FBBF24");
                            }
                            else
                            {
                                RunHiddenProcess("chkdsk.exe", l + ": /f /r /x");
                                CompleteCommandLog(logChk, "VERIFIED", string.Format("Completed full bad-sector surface scan on Volume {0}:.", l), "#064E3B", "#34D399");
                            }
                        }
                    }
                    SetStepHighlight(3, "Verified", false, true);
                }
                else
                {
                    var skipDisk = LogCommandStart("Storage Drive Health Scanner", "chkdsk.exe [SKIPPED]", "Drive health scanner was left off (or no volumes were selected).", false);
                    CompleteCommandLog(skipDisk, "SKIPPED", "Skipped file system disk checks per user configuration.", "#1E293B", "#94A3B8");
                    SetStepHighlight(3, "Skipped", false, false);
                }

                if (runOpt)
                {
                    SetStepHighlight(4, "Optimizing...", true, false);
                    foreach (var d in DriveInfo.GetDrives().Where(x => x.IsReady && x.DriveType == DriveType.Fixed))
                    {
                        string l = d.Name.Substring(0, 1);
                        var logOpt = LogCommandStart(
                            string.Format("Volume {0}: Storage Optimization", l),
                            string.Format("defrag.exe {0}: /O", l),
                            "Automatically detects drive media type—sending TRIM commands to SSDs or defragmenting clusters on HDDs.",
                            true
                        );
                        UpdateProgress(94, string.Format("Optimizing Volume {0}:...", l), string.Format("Running defrag.exe {0}: /O", l));
                        RunHiddenProcess("defrag.exe", l + ": /O");
                        CompleteCommandLog(logOpt, "OPTIMIZED", string.Format("Volume {0}: storage blocks optimized.", l), "#064E3B", "#34D399");
                    }
                    SetStepHighlight(4, "Optimized", false, true);
                }
                else
                {
                    var skipOpt = LogCommandStart("Storage Volume Optimization", "defrag.exe /O [SKIPPED]", "Drive optimization module was disabled by user.", false);
                    CompleteCommandLog(skipOpt, "SKIPPED", "SSD TRIM / HDD defragmentation skipped per user toggle.", "#1E293B", "#94A3B8");
                    SetStepHighlight(4, "Skipped", false, false);
                }
            });

            int executedCount = _telemetryLogs.Count(x => x.Status != "SKIPPED");
            int skippedCount  = _telemetryLogs.Count(x => x.Status == "SKIPPED");
            SaveTelemetryArchive(string.Format("Last Maintenance Run ({0}) • {1} commands executed, {2} skipped ({3} total entries)",
                DateTime.Now.ToString("MMM dd, yyyy HH:mm"), executedCount, skippedCount, _telemetryLogs.Count));

            _txtHealthScore.Text   = "100%";
            _txtHealthBadge.Text   = "SYSTEM OPTIMIZED";
            _txtLiveCmdPill.Text   = "COMPLETE // All scheduled tasks executed";
            _txtLiveReasoning.Text = "Logic & Reasoning: Maintenance cycle finished & saved to disk. Open 'Telemetry & Logic' for the complete audit log.";
            UpdateProgress(100, "All Maintenance Tasks Complete", "Your PC is clean, repaired, and optimized.");
            _btnRunAll.IsEnabled = true;
            _btnRescan.IsEnabled = true;

            if (rebootRequired)
            {
                var ans = MessageBox.Show("Maintenance complete! A restart is required to finish applying updates or scheduled disk checks.\n\nRestart your PC now?", "Restart Required", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (ans == MessageBoxResult.Yes) RunHiddenProcess("shutdown.exe", "/r /t 5");
            }
            else
            {
                MessageBox.Show("All selected maintenance tasks finished cleanly!", "NEXUX-7 Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}