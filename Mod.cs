using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Buffers.Binary;
using P5RPC.Bgm.PhantomOverRoyalDaysRedux.Configuration;
using Reloaded.Memory.Sigscan.Definitions.Structs;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;
using Reloaded.Memory;
using Reloaded.Memory.Interfaces;
using Reloaded.Mod.Interfaces;
using Reloaded.Mod.Interfaces.Internal;

namespace P5RPC.Bgm.PhantomOverRoyalDaysRedux;

public class Mod : IMod
{
    private const string Signature104 = "B9 85 03 00 00 66 89 53 02 E8 ?? ?? ?? ??";
    private const string Signature103 = "B9 85 03 00 00 66 89 56 ??";
    private const int RoyalDaysCue = 0x385;

    private readonly object _sync = new();
    private ILogger _logger = null!;
    private Configurator _configurator = null!;
    private Config _config = null!;
    private long _baseAddress;
    private long _moduleEnd;
    private long _cueAddress;
    private int _scansCompleted;

    public void StartEx(IModLoaderV1 loaderApi, IModConfigV1 modConfig)
    {
        IModLoader modLoader = (IModLoader)loaderApi;
        _logger = (ILogger)modLoader.GetLogger();

        string configDirectory = modLoader.GetModConfigDirectory(modConfig.ModId);
        Directory.CreateDirectory(configDirectory);
        _configurator = new Configurator(configDirectory);
        _config = _configurator.GetConfiguration<Config>(0);
        _config.ConfigurationUpdated += OnConfigurationUpdated;

        try
        {
            using Process process = Process.GetCurrentProcess();
            ProcessModule module = process.MainModule!;
            _baseAddress = module.BaseAddress.ToInt64();
            _moduleEnd = _baseAddress + module.ModuleMemorySize;
            string version = module.FileVersionInfo.FileVersion ?? "unknown";
            _logger.WriteLine($"[PhantomOverRoyalDaysRedux] P5R.exe {version}, base 0x{_baseAddress:X}, title cue 0x{_config.Cue:X4}.");

            if (!module.FileName.EndsWith("P5R.exe", StringComparison.OrdinalIgnoreCase))
            {
                _logger.WriteLine("[PhantomOverRoyalDaysRedux] Unsupported process; no changes made.");
                return;
            }

            if (!modLoader.GetController<IStartupScanner>().TryGetTarget(out IStartupScanner? scanner) || scanner == null)
            {
                _logger.WriteLine("[PhantomOverRoyalDaysRedux] Signature scanner unavailable; no changes made.");
                return;
            }

            scanner.AddMainModuleScan(Signature104, result => OnScan(result, "1.0.4"));
            scanner.AddMainModuleScan(Signature103, result => OnScan(result, "1.0.3"));
        }
        catch (Exception ex)
        {
            _logger.WriteLine("[PhantomOverRoyalDaysRedux] Startup failed: " + ex.Message);
        }
    }

    private void OnScan(PatternScanResult result, string build)
    {
        if (!result.Found)
        {
            if (Interlocked.Increment(ref _scansCompleted) >= 2 && Volatile.Read(ref _cueAddress) == 0)
                _logger.WriteLine("[PhantomOverRoyalDaysRedux] No supported title-screen BGM signature found; no changes made.");
            return;
        }

        lock (_sync)
        {
            if (_cueAddress != 0)
                return;

            long start = _baseAddress + result.Offset;
            long cueAddress = start + 1;
            if (start < _baseAddress || cueAddress + 4 > _moduleEnd)
                return;

            int currentCue = Marshal.ReadInt32((IntPtr)cueAddress);
            if (currentCue != RoyalDaysCue)
            {
                _logger.WriteLine($"[PhantomOverRoyalDaysRedux] {build} signature at 0x{start:X} has cue 0x{currentCue:X}, expected 0x{RoyalDaysCue:X}; skipped.");
                return;
            }

            _cueAddress = cueAddress;
            WriteCue(_config.Cue);
            _logger.WriteLine($"[PhantomOverRoyalDaysRedux] Patched {build} title cue at 0x{start:X}: 0x{RoyalDaysCue:X} -> 0x{(int)_config.Cue:X}.");
        }
    }

    private void OnConfigurationUpdated(IUpdatableConfigurable updated)
    {
        if (updated is not Config config)
            return;

        _config = config;
        lock (_sync)
        {
            if (_cueAddress == 0)
                return;

            WriteCue(config.Cue);
            _logger.WriteLine($"[PhantomOverRoyalDaysRedux] Updated title cue to 0x{(int)config.Cue:X}.");
        }
    }

    private void WriteCue(short cue)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, cue);
        Memory.Instance.SafeWrite((nuint)_cueAddress, bytes);
        int actual = Marshal.ReadInt32((IntPtr)_cueAddress);
        if (actual != cue)
            _logger.WriteLine($"[PhantomOverRoyalDaysRedux] Readback mismatch at 0x{_cueAddress:X}: expected 0x{(int)cue:X}, got 0x{actual:X}.");
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing => () => { };
}
