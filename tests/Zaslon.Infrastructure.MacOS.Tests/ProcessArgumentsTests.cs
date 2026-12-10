using System.Text;
using Zaslon.Infrastructure.MacOS.Processes;

namespace Zaslon.Infrastructure.MacOS.Tests;

public sealed class ProcessArgumentsTests
{
    [Fact]
    public void Arguments_follow_the_executable_path_and_its_padding()
    {
        var data = Build(2, "/opt/node/bin/node\0\0\0\0node\0/Users/a/@anthropic-ai/claude-code/cli.js\0HOME=/Users/a\0");

        Assert.Equal("node /Users/a/@anthropic-ai/claude-code/cli.js", ProcessArguments.Parse(data));
    }

    [Fact]
    public void Environment_after_the_arguments_is_not_read()
    {
        var data = Build(1, "/bin/sleep\0sleep\0SECRET=1\0");

        Assert.Equal("sleep", ProcessArguments.Parse(data));
    }

    [Fact]
    public void Truncated_data_gives_what_is_there()
    {
        Assert.Equal("sleep", ProcessArguments.Parse(Build(3, "/bin/sleep\0sleep")));
        Assert.Null(ProcessArguments.Parse([1, 0]));
    }

    private static byte[] Build(int count, string text) =>
        [.. BitConverter.GetBytes(count), .. Encoding.UTF8.GetBytes(text)];
}
