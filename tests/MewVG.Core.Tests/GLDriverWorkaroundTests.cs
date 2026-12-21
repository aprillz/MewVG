using Xunit;

namespace Aprillz.MewVG.Tests;

// Pins which renderers draw with the uber shader alone because they draw the shader variants wrong.
public class GLDriverWorkaroundTests
{
    [Theory]
    [InlineData("llvmpipe (LLVM 20.1.2, 256 bits)", true)]
    [InlineData("llvmpipe (LLVM 21.1.8, 256 bits)", true)]
    [InlineData("softpipe", false)]
    [InlineData("Mesa Intel(R) Graphics (ADL-N)", false)]
    [InlineData("V3D 7.1", false)]
    [InlineData("", false)]
    public void OnlyLlvmpipeDrawsVariantsWrong(string renderer, bool expected)
        => Assert.Equal(expected, GLNVGContext.DrawsVariantsWrong(renderer));
}
