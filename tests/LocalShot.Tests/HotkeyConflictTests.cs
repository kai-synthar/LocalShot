// tests/LocalShot.Tests/HotkeyConflictTests.cs
using LocalShot.Core.Settings;
using LocalShot.SystemIntegration;

namespace LocalShot.Tests;

public class HotkeyConflictTests
{
    [Theory]
    [InlineData(null, 26200, true)] // Перемикач не чіпали: у нових збірках він увімкнений.
    [InlineData(null, 19045, false)]
    [InlineData(1, 19045, true)]
    [InlineData(0, 26200, false)]
    public void PrtScn_СтанЗахопленняWindows(int? registryValue, int build, bool expected) =>
        Assert.Equal(expected, HotkeyConflict.IsTakenByWindows(HotkeyGesture.Default, registryValue, build));

    [Fact]
    public void ІншаКлавішаНеКонфліктує() => Assert.False(
        HotkeyConflict.IsTakenByWindows(new(HotkeyModifiers.Control, HotkeyGesture.VkSnapshot), null, 26200));
}
