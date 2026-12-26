using System;
using LegendaryPlanner.Core;
using Xunit;

namespace LegendaryPlanner.Tests {

    public class UpdateCheckTests {
        [Theory]
        [InlineData("v0.1.3", "0.1.3")]
        [InlineData("0.2", "0.2.0")]
        [InlineData("v0.1.10", "0.1.10")] // not before 0.1.2, as it would be as text
        [InlineData("v0.1.2", null)]
        [InlineData("v0.1.1", null)]
        [InlineData("latest", null)]
        [InlineData("", null)]
        public void OnlyANewerReleaseIsNews(string tag, string expected) =>
            Assert.Equal(expected, UpdateCheck.NewerThan(new Version(0, 1, 2), $"{{\"tag_name\":\"{tag}\",\"name\":\"9.9.9\"}}"));

        [Fact]
        public void AnAnswerWithoutAVersionIsNoNews() => Assert.Null(UpdateCheck.NewerThan(new Version(0, 1, 2), "{\"message\":\"Not Found\"}"));

        [Fact]
        public void TheVersionBuiltIsNotNewsToItself() => Assert.Null(UpdateCheck.NewerThan(UpdateCheck.Current, $"{{\"tag_name\":\"v{UpdateCheck.Current}\"}}"));
    }
}
