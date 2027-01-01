using System.ComponentModel;
using P5RPC.Bgm.PhantomOverRoyalDaysRedux.Configuration;

namespace P5RPC.Bgm.PhantomOverRoyalDaysRedux;

public class Config : Configurable<Config>
{
    [DisplayName("Title Screen BGM Cue")]
    [Description("BGM cue to play on the title screen. 101 is Phantom; 901 is Royal Days.")]
    [DefaultValue((short)0x65)]
    public short Cue { get; set; } = 0x65;
}
