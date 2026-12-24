using NUnit.Framework;
using UnityEngine.Rendering;

namespace HearthAndDominion.Tests
{
    /// <summary>Vulkan on Linux: which system the game takes, and when it steps in.</summary>
    public sealed class SafetyTests
    {
        const long MB = 1L << 20;

        [Test]
        public void OnlyRunawayMemoryEndsTheGame()
        {
            Assert.IsTrue(Safety.Runaway(550 * MB, 3200 * MB), "what the engine does when its desktop is gone"); Assert.IsTrue(Safety.Runaway(3000 * MB, 6000 * MB));
            Assert.IsFalse(Safety.Runaway(0, 3500 * MB), "nothing to compare with yet"); Assert.IsFalse(Safety.Runaway(600 * MB, 2000 * MB), "a big match being loaded"); Assert.IsFalse(Safety.Runaway(7900 * MB, 8000 * MB), "much, but growing slowly"); Assert.IsFalse(Safety.Runaway(9000 * MB, 4000 * MB), "getting less");
        }

        [Test]
        public void OnWaylandTheGameTakesOpenGL()
        {
            var plain = new[] { "game" }; Assert.IsTrue(Safety.NeedsOpenGL(GraphicsDeviceType.Vulkan, true, plain)); Assert.IsFalse(Safety.NeedsOpenGL(GraphicsDeviceType.Vulkan, false, plain), "X11, the usual case");
            Assert.IsFalse(Safety.NeedsOpenGL(GraphicsDeviceType.OpenGLCore, true, plain), "or it would start again for ever"); Assert.IsFalse(Safety.NeedsOpenGL(GraphicsDeviceType.Vulkan, true, new[] { "game", "-force-vulkan" }), "somebody insists");
        }

        [Test]
        public void KnowsTheSocketsOfTheDesktop()
        {
            static Safety.Desktop To(string path, byte kind = 1) { var b = new byte[112]; b[0] = kind; System.Text.Encoding.ASCII.GetBytes(path).CopyTo(b, 2); return Safety.LeadsTo(b, path.Length + 2); }
            Assert.AreEqual(Safety.Desktop.X11, To("/tmp/.X11-unix/X0")); Assert.AreEqual(Safety.Desktop.X11, To("\0/tmp/.X11-unix/X1"), "the kind without a file"); Assert.AreEqual(Safety.Desktop.Wayland, To("/run/user/1000/wayland-1"));
            foreach (var other in new[] { To("/run/user/1000/pipewire-0"), To("/run/user/1000/bus"), To("/tmp/.X11-unix/X0", 2), To(""), Safety.LeadsTo(new byte[112], 0) }) Assert.AreEqual(Safety.Desktop.None, other, "sound, messages, a friend in the network, no name");
        }

#if UNITY_EDITOR
        [Test]
        public void LinuxBuildsTakeVulkanThenOpenGL()
        {
            Assert.IsFalse(UnityEditor.PlayerSettings.GetUseDefaultGraphicsAPIs(UnityEditor.BuildTarget.StandaloneLinux64)); CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLCore }, UnityEditor.PlayerSettings.GetGraphicsAPIs(UnityEditor.BuildTarget.StandaloneLinux64));
        }
#endif
    }
}
