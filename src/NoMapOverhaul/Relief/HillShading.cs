using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using NoMapOverhaul.Drawing;
using NoMapOverhaul.Wind;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Clock = System.Diagnostics.Stopwatch;
using Object = UnityEngine.Object;

namespace NoMapOverhaul.Relief;

internal sealed class HillShading
{
    private readonly Plugin _plugin;
    private readonly ModSettings _settings;
    private readonly WindIndicator _wind;
    private readonly ManualLogSource _log;
    private AssetBundle? _bundle;
    private ShaderVariantCollection? _variants;
    private Coroutine? _loading;
    private Image? _image;
    private Material? _original;
    private Material? _display;
    private Material? _bake;
    private RenderTexture? _heights;
    private RenderTexture? _shade;
    private Texture2D? _roads;
    private Texture2D? _upload;
    private int _bearing = -1;

    public HillShading(Plugin plugin, DynamicMap map, ModSettings settings, WindIndicator wind, ManualLogSource log)
    {
        _plugin = plugin;
        _settings = settings;
        _wind = wind;
        _log = log;
        settings.LightBearing.SettingChanged += Rotate;
        _loading = plugin.StartCoroutine(Prepare(map));
    }

    private IEnumerator Prepare(DynamicMap map)
    {
        yield return null;
        var work = Load(map);
        while (true)
        {
            try
            {
                if (!work.MoveNext()) break;
            }
            catch (Exception exception)
            {
                _loading = null;
                Fail(exception);
                yield break;
            }
            yield return work.Current;
        }
        _loading = null;
    }

    private IEnumerator Load(DynamicMap map)
    {
        MapSettings? terrain;
        while ((terrain = NetworkSceneSingleton<LevelInfo>.i?.LoadedMapSettings) == null ||
            map.mapImage == null || map.mapImage.GetComponent<Image>().sprite != terrain.MapImage)
            yield return null;

        var timer = Clock.StartNew();
        var path = Path.Combine(Path.GetDirectoryName(typeof(HillShading).Assembly.Location) ?? "", RingShader.BundleFile);
        _bundle = AssetBundle.LoadFromFile(path);
        if (_bundle == null) throw new InvalidOperationException($"Couldn't load {RingShader.BundleFile}.");
        var relief = _bundle.LoadAsset<Shader>("Relief");
        var display = _bundle.LoadAsset<Shader>("ShadedMap");
        if (relief == null || !relief.isSupported || display == null || !display.isSupported ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R16) ||
            !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8))
            throw new NotSupportedException("Enhanced map background requires compatible shaders and R16 and R8 textures.");

        _variants = new ShaderVariantCollection();
        _variants.Add(new ShaderVariantCollection.ShaderVariant(display, PassType.Normal));
        _variants.Add(new ShaderVariantCollection.ShaderVariant(display, PassType.Normal, "UNITY_UI_CLIP_RECT"));
        while (!_variants.WarmUpProgressively(1)) yield return null;
        Object.Destroy(_variants);
        _variants = null;
        yield return null;

        var size = terrain.MapSize;
        float spacing = Mathf.Max(size.x, size.y) / 4096;
        int width = Mathf.RoundToInt(size.x / spacing);
        int height = Mathf.RoundToInt(size.y / spacing);
        string key = terrain.MapDetails.JsonKey.Path;
        var cache = new HeightCache(Path.Combine(Paths.CachePath, "NoMapOverhaul"), key,
            $"{Application.version}:{Application.buildGUID}:{size.x}:{size.y}", width, height);
        var read = Task.Run(cache.Read);
        while (!read.IsCompleted) yield return null;
        if (read.IsFaulted) _log.LogWarning($"Couldn't read terrain cache: {read.Exception.GetBaseException().Message}");

        _bake = new Material(relief);
        _bake.SetTexture("_Map", terrain.MapImage.texture);
        _bake.SetVector("_WorldSize", size);
        _bake.SetFloat("_Spacing", spacing);
        _heights = Target(width, height, RenderTextureFormat.R16);
        bool cached = !read.IsFaulted && read.Result != null;
        int rows = height / 8;
        if (cached)
        {
            _upload = new Texture2D(width, rows, TextureFormat.R16, false, true);
            for (int y = 0; y < height; y += rows)
            {
                _upload.SetPixelData(read.Result!, 0, y * width * 2);
                _upload.Apply(false);
                Graphics.CopyTexture(_upload, 0, 0, 0, 0, width, rows, _heights, 0, 0, 0, y);
                yield return null;
            }
            Object.Destroy(_upload);
            _upload = null;
        }
        else
        {
            yield return null;
            var surfaces = terrain.GetComponentsInChildren<MeshCollider>();
            int index = 0;
            int meshes = 0;
            while (index < surfaces.Length)
            {
                using (var commands = new CommandBuffer())
                {
                    commands.SetRenderTarget(_heights);
                    if (index == 0) commands.ClearRenderTarget(false, true, Color.clear);
                    int vertices = 0;
                    int end = Math.Min(index + 160, surfaces.Length);
                    var global = Matrix4x4.Translate(-Datum.originPosition);
                    while (index < end && vertices < 200000)
                    {
                        var surface = surfaces[index++];
                        if (surface == null || !surface.enabled || surface.isTrigger ||
                            (PhysicsLayers.StaticsMask & (1 << surface.gameObject.layer)) == 0) continue;
                        var extent = surface.bounds.size;
                        if (Mathf.Max(extent.x, extent.z) < 150f) continue;
                        var mesh = surface.sharedMesh;
                        if (mesh == null) continue;
                        var matrix = global * surface.transform.localToWorldMatrix;
                        for (int part = 0; part < mesh.subMeshCount; part++)
                            commands.DrawMesh(mesh, matrix, _bake, part, 0);
                        vertices += mesh.vertexCount;
                        meshes++;
                    }
                    Graphics.ExecuteCommandBuffer(commands);
                }
                yield return null;
            }
            if (meshes == 0) throw new InvalidOperationException("No terrain surfaces found.");
        }

        _heights.GenerateMips();
        yield return null;
        _roads = RoadMask(width / 4, height / 4, spacing * 4);
        yield return null;
        _shade = Target(width, height, RenderTextureFormat.R8);
        _display = new Material(display);
        _display.SetTexture("_Relief", _shade);
        _display.SetTexture("_Roads", _roads);
        yield return null;
        Draw();
        _image = map.mapImage.GetComponent<Image>();
        _original = _image.material;
        yield return null;
        _image.material = _display;
        _wind.ShowLight(true);
        _log.LogInfo($"Enhanced map background: {key}, {width}x{height}, {(cached ? "cached" : "captured")} in {timer.ElapsedMilliseconds} ms.");

        if (!cached && SystemInfo.supportsAsyncGPUReadback)
        {
            yield return null;
            var buffer = Task.Run(() => new byte[width * height * 2]);
            while (!buffer.IsCompleted) yield return null;
            var pixels = buffer.Result;
            for (int y = 0; y < height; y += rows)
            {
                var request = AsyncGPUReadback.Request(_heights, 0, 0, width, y, rows, 0, 1);
                while (!request.done) yield return null;
                if (request.hasError)
                {
                    _log.LogWarning("Couldn't read back terrain for the next mission.");
                    yield break;
                }
                NativeArray<byte>.Copy(request.GetData<byte>(), 0, pixels, y * width * 2, rows * width * 2);
            }
            var write = Task.Run(() => cache.Write(pixels));
            while (!write.IsCompleted) yield return null;
            if (write.IsFaulted) _log.LogWarning($"Couldn't save terrain: {write.Exception.GetBaseException().Message}");
            else _log.LogInfo($"Saved terrain for {key} in {timer.ElapsedMilliseconds} ms from load start.");
        }
    }

    private static Texture2D RoadMask(int width, int height, float spacing)
    {
        var pixels = new byte[width * height];
        var origin = new Vector2(width, height) * 0.5f;
        foreach (var road in NetworkSceneSingleton<LevelInfo>.i.roadNetwork.roads)
        {
            for (int i = 1; i < road.points.Count; i++)
            {
                var a = road.points[i - 1];
                var b = road.points[i];
                var start = origin + new Vector2(a.x, a.z) / spacing;
                var end = origin + new Vector2(b.x, b.z) / spacing;
                int steps = Mathf.CeilToInt(Vector2.Distance(start, end) * 2);
                for (int j = 0; j < steps; j++)
                {
                    var pixel = Vector2Int.FloorToInt(Vector2.Lerp(start, end, (float)j / steps));
                    if ((uint)pixel.x < width && (uint)pixel.y < height)
                        pixels[pixel.y * width + pixel.x] = 255;
                }
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.R8, false, true)
        {
            wrapMode = TextureWrapMode.Clamp
        };
        texture.LoadRawTextureData(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static RenderTexture Target(int width, int height, RenderTextureFormat format)
    {
        var target = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            useMipMap = true,
            autoGenerateMips = false
        };
        if (target.Create()) return target;
        Object.Destroy(target);
        throw new InvalidOperationException($"Couldn't create a {format} texture.");
    }

    private void Rotate(object? sender, EventArgs args)
    {
        if (_image == null) return;
        try { Draw(); }
        catch (Exception exception) { Fail(exception); }
    }

    private void Draw()
    {
        int bearing = MapLight.Bearing(_settings.LightBearing.Value);
        if (_bearing == bearing) return;
        var sun = MapLight.Sun(bearing);
        _bake!.SetVector("_SunVector", new Vector4(sun.X, sun.Y, sun.Z, 0));
        var previous = RenderTexture.active;
        try
        {
            Graphics.Blit(_heights, _shade, _bake, 1);
            _shade!.GenerateMips();
            _bearing = bearing;
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    private void Fail(Exception error)
    {
        Dispose();
        _log.LogWarning($"Couldn't shade the terrain. Keeping the original map. {error}");
    }

    public void Dispose()
    {
        _settings.LightBearing.SettingChanged -= Rotate;
        if (_loading != null) _plugin.StopCoroutine(_loading);
        _loading = null;
        _wind.ShowLight(false);
        if (_image != null && _image.material == _display) _image.material = _original;
        _image = null;
        _original = null;
        Object.Destroy(_display);
        Object.Destroy(_bake);
        Object.Destroy(_shade);
        Object.Destroy(_roads);
        _roads = null;
        Object.Destroy(_heights);
        Object.Destroy(_upload);
        Object.Destroy(_variants);
        _variants = null;
        if (_bundle != null) _bundle.Unload(true);
        _bundle = null;
        _upload = null;
        _display = _bake = null;
        _shade = _heights = null;
        _bearing = -1;
    }
}
