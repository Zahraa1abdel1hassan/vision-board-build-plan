using VisionBoard.Api.Services;

namespace VisionBoard.Tests;

public class SearchTextTests
{
    [Theory]
    [InlineData("صندوق طوارئ", "طواري", true)]
    [InlineData("أهداف وإنجازات", "اهداف وانجازات", true)]
    [InlineData("تعلّمًا", "تعلما", true)]
    [InlineData("الصحة", "الصحه", true)]
    [InlineData("مستوى", "مستوي", true)]
    [InlineData("Well-planned Trips", "TRIPS", true)]
    [InlineData("صندوق طوارئ", "سفر", false)]
    [InlineData("Travel", "%", false)]
    public void Matches_common_spellings(string text, string search, bool expected) =>
        Assert.Equal(expected, SearchText.Matches(text, search));
}
