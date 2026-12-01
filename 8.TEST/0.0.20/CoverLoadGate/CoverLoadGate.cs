using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace CoverLoadGate;

/// <summary>测试用：等待模组 PCK 加载后，读取 Mod 信息页封面纹理并打印尺寸。</summary>
[ModInitializer(nameof(Initialize))]
public static class CoverLoadGate
{
    public static void Initialize()
    {
        Log.Info("[cover-load-gate] initialized");
        TaskHelper.RunSafely(CheckAsync());
    }

    private static async Task CheckAsync()
    {
        await Task.Delay(5000);
        const string path = "res://PrismaticGemFilter/mod_image.png";
        var exists = ResourceLoader.Exists(path);
        var texture = ResourceLoader.Load<Texture2D>(path);
        if (texture is null)
        {
            Log.Error($"[cover-load-gate] exists={exists} loaded=false");
            return;
        }

        Log.Info($"[cover-load-gate] exists={exists} loaded=true size={texture.GetSize()} class={texture.GetClass()}");
    }
}
