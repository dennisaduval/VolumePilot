using PilotCapture.Application.FastCapture;
using Xunit;

namespace PilotCapture.Application.Tests;

public sealed class CaptureFileNamesTests
{
    [Theory]
    [InlineData(1, "01")]
    [InlineData(99, "99")]
    [InlineData(100, "A0")]
    [InlineData(135, "AZ")]
    [InlineData(136, "B0")]
    [InlineData(1035, "ZZ")]
    [InlineData(1036, "A00")]
    public void Serials_never_wrap(long value, string expected) => Assert.Equal(expected, CaptureFileNames.Serial(value));
    [Fact]
    public void File_parts_preserve_requested_color_names_and_remove_spaces()
    {
        Assert.Equal("10", CaptureFileNames.Station("Pilot Capture 10"));
        Assert.Equal("Wild_Cats", CaptureFileNames.Part("Wild Cats"));
        Assert.Equal("AC04", CaptureFileNames.Slot(-14));
        Assert.Equal("M01", CaptureFileNames.Slot(-21));
        Assert.Equal("T04", CaptureFileNames.Slot(-34));
        Assert.Equal("_LimeGreen", CaptureColor.Defaults.Single(c => c.Name == "Lime Green").FileSuffix);
        Assert.Equal("", CaptureColor.Defaults[0].FileSuffix);
        Assert.All(CaptureColor.Defaults, c => Assert.True(CaptureColor.IsValid(c)));
    }

    [Fact]
    public void Operator_names_order_fields_and_keep_all_selected_markers()
    {
        Assert.Equal("Wild_Cats_P01_10-01_team_secondary_banner_Blue",
            CaptureFileNames.Fast("Wild Cats", 1, "10-01", true, true, true, "Blue"));
        Assert.Equal("Wild_Cats_HC01_20-A0_team_DarkGreen",
            CaptureFileNames.Fast("Wild Cats", -1, "20-A0", true, false, false, "Dark Green"));
        Assert.Equal("John_Doe_15_Tigers_League_A_10-01_team_secondary_banner",
            CaptureFileNames.TeamVolume("John Doe", "15", "Tigers", "League A", "10-01", true, true, true));
        Assert.Equal("Unidentified_Tigers_20-01_team",
            CaptureFileNames.TeamVolume("Unidentified", null, "Tigers", "  ", "20-01", true, false, false));
        var longName = CaptureFileNames.TeamVolume(new string('x', 400), "15", "Tigers", "League A", "10-01", true, true, true);
        Assert.EndsWith("_10-01_team_secondary_banner", longName);
        Assert.True(longName.Length + 4 <= 255);
    }
}

