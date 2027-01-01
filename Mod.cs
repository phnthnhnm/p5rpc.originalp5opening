using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using P5RPC.OriginalP5Opening.Configuration;
using Reloaded.Memory;
using Reloaded.Memory.Interfaces;
using Reloaded.Memory.Sigscan.Definitions.Structs;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using Reloaded.Mod.Interfaces.Internal;

namespace P5RPC.OriginalP5Opening;

public class Mod : IMod
{
    private const string TitleSignature104 = "B9 85 03 00 00 66 89 53 02 E8 ?? ?? ?? ??";
    private const string TitleSignature103 = "B9 85 03 00 00 66 89 56 ??";
    private const string OpeningSignature = "BA 32 00 00 00 44 8D 42 D1 E8 ?? ?? ?? ?? 48 89 46 10 F6 15";
    private const int RoyalDaysCue = 0x385;

    private readonly object _sync = new();
    private ILogger _logger = null!;
    private Configurator _configurator = null!;
    private Config _config = null!;
    private long _baseAddress;
    private long _moduleEnd;
    private long _titleCueAddress;
    private long _openingAddress;
    private int _titleScansCompleted;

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
            _logger.WriteLine($"[OriginalP5Opening] P5R.exe {version}, base 0x{_baseAddress:X}, title cue 0x{_config.Cue:X4}.");

            if (!module.FileName.EndsWith("P5R.exe", StringComparison.OrdinalIgnoreCase))
            {
                _logger.WriteLine("[OriginalP5Opening] Unsupported process; no changes made.");
                return;
            }

            if (!modLoader.GetController<IStartupScanner>().TryGetTarget(out IStartupScanner? scanner) || scanner == null)
            {
                _logger.WriteLine("[OriginalP5Opening] Signature scanner unavailable; no changes made.");
                return;
            }

            scanner.AddMainModuleScan(TitleSignature104, result => OnTitleScan(result, "1.0.4"));
            scanner.AddMainModuleScan(TitleSignature103, result => OnTitleScan(result, "1.0.3"));
            scanner.AddMainModuleScan(OpeningSignature, OnOpeningScan);
        }
        catch (Exception ex)
        {
            _logger.WriteLine("[OriginalP5Opening] Startup failed: " + ex.Message);
        }
    }

    private void OnTitleScan(PatternScanResult result, string build)
    {
        if (!result.Found)
        {
            if (Interlocked.Increment(ref _titleScansCompleted) >= 2 && Volatile.Read(ref _titleCueAddress) == 0)
                _logger.WriteLine("[OriginalP5Opening] No supported title-screen BGM signature found; title cue unchanged.");
            return;
        }

        lock (_sync)
        {
            if (_titleCueAddress != 0)
                return;

            long start = _baseAddress + result.Offset;
            long cueAddress = start + 1;
            if (start < _baseAddress || cueAddress + 4 > _moduleEnd)
                return;

            int currentCue = Marshal.ReadInt32((IntPtr)cueAddress);
            if (currentCue != RoyalDaysCue)
            {
                _logger.WriteLine($"[OriginalP5Opening] {build} signature at 0x{start:X} has cue 0x{currentCue:X}, expected 0x{RoyalDaysCue:X}; skipped.");
                return;
            }

            _titleCueAddress = cueAddress;
            WriteCue(_config.Cue);
            _logger.WriteLine($"[OriginalP5Opening] Patched {build} title cue at 0x{start:X}: 0x{RoyalDaysCue:X} -> 0x{(int)_config.Cue:X}.");
        }
    }

    private void OnOpeningScan(PatternScanResult result)
    {
        if (!result.Found)
        {
            _logger.WriteLine("[OriginalP5Opening] Opening movie signature not found; opening movie unchanged.");
            return;
        }

        lock (_sync)
        {
            if (_openingAddress != 0)
                return;

            long start = _baseAddress + result.Offset;
            if (start < _baseAddress || start + 0x20 > _moduleEnd)
            {
                _logger.WriteLine($"[OriginalP5Opening] Opening signature matched outside P5R.exe (0x{start:X}); skipped.");
                return;
            }

            bool valid = Marshal.ReadByte((IntPtr)start) == 0xBA
                && Marshal.ReadInt32((IntPtr)(start + 1)) == 0x32
                && Marshal.ReadByte((IntPtr)(start + 5)) == 0x44
                && Marshal.ReadByte((IntPtr)(start + 6)) == 0x8D
                && Marshal.ReadByte((IntPtr)(start + 7)) == 0x42
                && Marshal.ReadByte((IntPtr)(start + 8)) == 0xD1
                && Marshal.ReadByte((IntPtr)(start + 9)) == 0xE8;
            if (!valid)
            {
                _logger.WriteLine($"[OriginalP5Opening] Unexpected opening-movie bytes at 0x{start:X}; skipped.");
                return;
            }

            _openingAddress = start;
            try
            {
                Span<byte> zero = stackalloc byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(zero, 0);
                Memory.Instance.SafeWrite((nuint)(start + 1), zero);
                Memory.Instance.SafeWrite((nuint)(start + 5), new byte[] { 0x6A, 0x03, 0x41, 0x58 });

                int movieId = Marshal.ReadInt32((IntPtr)(start + 1));
                bool modePatched = Marshal.ReadByte((IntPtr)(start + 5)) == 0x6A
                    && Marshal.ReadByte((IntPtr)(start + 6)) == 0x03
                    && Marshal.ReadByte((IntPtr)(start + 7)) == 0x41
                    && Marshal.ReadByte((IntPtr)(start + 8)) == 0x58;
                if (movieId == 0 && modePatched)
                    _logger.WriteLine($"[OriginalP5Opening] Patched opening movie at 0x{start:X}: 50 -> 0 (movie/mov000.usm), mode 3 preserved.");
                else
                    _logger.WriteLine($"[OriginalP5Opening] Opening-movie readback mismatch at 0x{start:X}.");
            }
            catch (Exception ex)
            {
                _logger.WriteLine("[OriginalP5Opening] Opening-movie patch failed: " + ex.Message);
            }
        }
    }

    private void OnConfigurationUpdated(IUpdatableConfigurable updated)
    {
        if (updated is not Config config)
            return;

        lock (_sync)
        {
            _config = config;
            if (_titleCueAddress == 0)
                return;

            WriteCue(config.Cue);
            _logger.WriteLine($"[OriginalP5Opening] Updated title cue to 0x{(int)config.Cue:X}.");
        }
    }

    private void WriteCue(short cue)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, cue);
        Memory.Instance.SafeWrite((nuint)_titleCueAddress, bytes);
        int actual = Marshal.ReadInt32((IntPtr)_titleCueAddress);
        if (actual != cue)
            _logger.WriteLine($"[OriginalP5Opening] Readback mismatch at 0x{_titleCueAddress:X}: expected 0x{(int)cue:X}, got 0x{actual:X}.");
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing => () => { };
}
