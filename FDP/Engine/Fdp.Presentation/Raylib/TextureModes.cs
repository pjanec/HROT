using System.Runtime.InteropServices;
using Rl = Raylib_cs.Raylib;

namespace Fdp.Presentation.Raylib
{
    /// <summary>
    /// ⭐⭐ <c>CE-6693</c> — THE way out of a render texture. raylib's <c>EndTextureMode</c> does not restore rlgl's framebuffer size: <c>BeginTextureMode</c> writes the texture's and it STAYS,
    /// for every later frame, until something else writes it. The 3-D map's screen-size bands read it (<c>ViewFrustum.CurrentScale</c>): 📐 measured in the editor after the 2-D map's supersampled
    /// cache rendered, 3600 on a 1200-high window, so bodies stayed full three times too far. ⛔ Call this, never <c>Raylib.EndTextureMode</c>.
    /// </summary>
    public static class TextureModes
    {
        // not bound by Raylib-cs 7.0.2
        [DllImport(Rl.NativeLibName, EntryPoint = "rlSetFramebufferWidth", CallingConvention = CallingConvention.Cdecl)]
        private static extern void SetFramebufferWidth(int width);
        [DllImport(Rl.NativeLibName, EntryPoint = "rlSetFramebufferHeight", CallingConvention = CallingConvention.Cdecl)]
        private static extern void SetFramebufferHeight(int height);

        /// <summary><c>EndTextureMode</c>, and rlgl's framebuffer size the window's again (0 B).</summary>
        public static void End()
        {
            Rl.EndTextureMode();
            SetSize(Rl.GetRenderWidth(), Rl.GetRenderHeight());
        }

        /// <summary>rlgl's framebuffer size set to the target being drawn to (a pass that leaves its own chain of textures inside a larger frame).</summary>
        public static void SetSize(int width, int height)
        {
            SetFramebufferWidth(width);
            SetFramebufferHeight(height);
        }
    }
}
