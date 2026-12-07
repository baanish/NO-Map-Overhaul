using System.Collections.Generic;
using NoMapOverhaul.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

namespace NoMapOverhaul.Drawing;

/// <summary>
/// Glyph quads copied out of TextMeshPro, from any number of texts, as one mesh in one font material: one graphic for
/// Unity to cull and batch instead of one per text. Quads come four vertices at a time in TextMeshPro's order, in the
/// parent's space. <see cref="Apply"/> fits the rect around them, since a RectMask2D culls a graphic by its rect.
/// Each quad is kept with the text and colour it came from, so a pass that adds the same texts in the same order, at the
/// same versions and colours, writes their positions alone and leaves the colours, normals, tangents and texture
/// coordinates the mesh already holds. That takes a mesh of the batch's own, since a shared one would be holding another
/// batch's. A label is placed again on every map refresh and its text is typeset again only when its words change, so
/// most passes move text and rebuild nothing else.
/// </summary>
internal sealed class GlyphBatch : ModGraphic
{
    /// <summary>16-bit indices reach 65535 vertices; past that the canvas update would fail, where nothing catches it.</summary>
    private const int MaxVertices = 64000;

    private readonly List<(Typeset Typeset, Color32 Color, int First, int Count)> _runs = new();

    /// <summary>The texts, colours and quad counts the mesh's colours, normals, tangents and texture coordinates were built from.</summary>
    private readonly List<(Typeset Typeset, Color32 Color, int First, int Count)> _built = new();

    private Vector3[] _positions = System.Array.Empty<Vector3>();
    private int _vertexCount;
    private readonly List<Color32> _colors = new();
    private readonly List<Vector4> _uv0 = new();
    private readonly List<Vector4> _uv1 = new();
    private readonly List<Vector3> _normals = new();
    private readonly List<Vector4> _tangents = new();
    private readonly List<int> _indices = new();
    private Mesh? _mesh;
    private Vector2 _min;
    private Vector2 _max;
    private bool _wasEmpty = true;

    /// <summary>Vertices the channels above were built for, which the mesh holds in step with its vertices.</summary>
    private int _builtVertices;

    /// <summary>This pass added whole quads with their own channels (<see cref="AddRange"/>), so those are already current.</summary>
    private bool _channelsFresh;

    public override Texture mainTexture =>
        m_Material != null && m_Material.mainTexture != null ? m_Material.mainTexture : s_WhiteTexture;

    public void Clear()
    {
        _runs.Clear();
        _vertexCount = 0;
        _colors.Clear();
        _uv0.Clear();
        _uv1.Clear();
        _normals.Clear();
        _tangents.Clear();
        _channelsFresh = false;
    }

    /// <summary>
    /// A range of glyphs in one colour, clipped to the quads that still fit in the batch.
    /// </summary>
    public void Add(in Typeset glyphs, int first, int count, Color32 color, in Place place)
    {
        count = Mathf.Min(count, MaxVertices - _vertexCount);
        if (count > 0)
        {
            _runs.Add((glyphs, color, first, count));
            EnsurePositionCapacity(_vertexCount + count);
            place.Write(_positions, _vertexCount, glyphs.Positions, first, count, ref _min, ref _max);
            _vertexCount += count;
        }
    }

    /// <summary>Whole quads already made, <paramref name="count"/> vertices from <paramref name="first"/>, lying within <paramref name="min"/> and <paramref name="max"/>.</summary>
    public void AddRange(List<UIVertex> source, int first, int count, Vector2 min, Vector2 max)
    {
        if (_vertexCount == 0)
        {
            _min = min;
            _max = max;
        }
        else
        {
            _min = Vector2.Min(_min, min);
            _max = Vector2.Max(_max, max);
        }

        _channelsFresh = true;
        EnsurePositionCapacity(_vertexCount + count);
        for (var i = first; i < first + count; i++)
        {
            var vertex = source[i];
            _positions[_vertexCount++] = vertex.position;
            _colors.Add(vertex.color);
            _uv0.Add(vertex.uv0);
            _uv1.Add(vertex.uv1);
            _normals.Add(vertex.normal);
            _tangents.Add(vertex.tangent);
        }
    }

    private void EnsurePositionCapacity(int count)
    {
        if (count > _positions.Length)
        {
            System.Array.Resize(ref _positions, Mathf.Max(count, _positions.Length * 2));
        }
    }

    /// <summary>Fits the rect, puts the positions in its frame, and queues the mesh rebuild. Skips the rebuild when the batch was empty and still is.</summary>
    public void Apply()
    {
        var empty = _vertexCount == 0;
        if (empty && _wasEmpty)
        {
            return;
        }

        _wasEmpty = empty;
        if (!empty)
        {
            FitRect((_min + _max) * 0.5f, _max - _min);
            var origin = (Vector3)rectTransform.localPosition;
            var positions = _positions;
            for (var i = 0; i < _vertexCount; i++)
            {
                var position = positions[i];
                positions[i] = new Vector3(position.x - origin.x, position.y - origin.y, position.z - origin.z);
            }
        }

        SetVerticesDirty();
    }

    /// <summary>
    /// The mesh handed to the canvas, filled straight from these lists with the channels TextMeshPro fills for its own
    /// text: <see cref="VertexHelper"/> would also write and upload two texture coordinates the SDF shader never reads.
    /// Channels the pass didn't change stay on the mesh, so it isn't cleared for a pass that only moved text.
    /// </summary>
    protected override void UpdateGeometry()
    {
        var start = ModTimings.Start();
        if (!_channelsFresh && Changed())
        {
            BuildChannels();
            _channelsFresh = true;
        }

        if (_mesh == null)
        {
            _mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
        }

        if (_channelsFresh)
        {
            _mesh.Clear();
        }

        _mesh.SetVertices(_positions, 0, _vertexCount);
        if (_channelsFresh)
        {
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0, _uv0);
            _mesh.SetUVs(1, _uv1);
            _mesh.SetNormals(_normals);
            _mesh.SetTangents(_tangents);
            _indices.Clear();
            for (var first = 0; first + 3 < _vertexCount; first += 4)
            {
                _indices.Add(first); _indices.Add(first + 1); _indices.Add(first + 2);
                _indices.Add(first + 2); _indices.Add(first + 3); _indices.Add(first);
            }

            _mesh.SetTriangles(_indices, 0, false);
        }

        canvasRenderer.SetMesh(_mesh);
        ModTimings.Stop(ModSection.MeshRebuilds, start);
    }

    protected override void OnDestroy()
    {
        if (_mesh != null)
        {
            Destroy(_mesh);
        }

        base.OnDestroy();
    }

    /// <summary>Unused: <see cref="UpdateGeometry"/> builds the mesh without a <see cref="VertexHelper"/>.</summary>
    protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();

    /// <summary>Whether this pass's runs are the texts the mesh's colours, normals, tangents and texture coordinates hold.</summary>
    private bool Changed()
    {
        if (_vertexCount == 0 || _built.Count != _runs.Count || _builtVertices != _vertexCount)
        {
            return true; // an emptied batch clears its channels, since none belong to a mesh of no vertices
        }

        for (var i = 0; i < _runs.Count; i++)
        {
            var run = _runs[i];
            var built = _built[i];
            if (!run.Typeset.Same(built.Typeset) || !Same(run.Color, built.Color) || run.First != built.First || run.Count != built.Count)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The channels the mesh keeps between passes, from the quads this pass added.</summary>
    private void BuildChannels()
    {
        _colors.Clear();
        _uv0.Clear();
        _uv1.Clear();
        _normals.Clear();
        _tangents.Clear();
        _built.Clear();
        foreach (var run in _runs)
        {
            var glyphs = run.Typeset;
            var end = run.First + run.Count;
            for (var i = run.First; i < end; i++)
            {
                _colors.Add(run.Color);
                _uv0.Add(glyphs.Uvs0[i]);
                _uv1.Add(glyphs.Uvs1[i]);
                _normals.Add(glyphs.Normals[i]);
                _tangents.Add(glyphs.Tangents[i]);
            }
        }

        _built.AddRange(_runs);
        _builtVertices = _vertexCount;
    }

    private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

    /// <summary>
    /// One text's glyphs as typeset, in the text's own frame, corner by corner with each channel as the typesetter's
    /// mesh holds it, and the version that tells a new typeset from the one before.
    /// </summary>
    internal readonly struct Typeset
    {
        public readonly Vector3[] Positions;
        public readonly Vector3[] Normals;
        public readonly Vector4[] Tangents;
        public readonly Vector2[] Uvs0;
        public readonly Vector2[] Uvs1;
        public readonly int Corners;
        public readonly int Version;

        public Typeset(Vector3[] positions, Vector3[] normals, Vector4[] tangents, Vector2[] uvs0, Vector2[] uvs1, int corners, int version)
        {
            Positions = positions;
            Normals = normals;
            Tangents = tangents;
            Uvs0 = uvs0;
            Uvs1 = uvs1;
            Corners = corners;
            Version = version;
        }

        public bool Same(in Typeset other) =>
            ReferenceEquals(Positions, other.Positions) && Version == other.Version;
    }

    /// <summary>
    /// Where one text stands on the map: the turn from its frame into the batch's and the scale, as the matrix that
    /// applies them, and the point it is centred on. A text's quads all share it, so it is worked out once rather than
    /// for every corner of every glyph: the matrix is made of the same terms, in the same order, that Unity turns a
    /// vector with, so a corner lands bit for bit where the quaternion itself would put it.
    /// </summary>
    internal readonly struct Place
    {
        private readonly Vector3 _at;
        private readonly float _scale;
        private readonly float _m00, _m01, _m02, _m10, _m11, _m12, _m20, _m21, _m22;

        /// <param name="toMap">Turns the text's frame into the batch's.</param>
        /// <param name="at">The text's centre, in the batch's frame.</param>
        /// <param name="inverseScale">World units per text unit.</param>
        public Place(Quaternion toMap, Vector3 at, float inverseScale)
        {
            _at = at;
            _scale = inverseScale;
            var x = toMap.x * 2f;
            var y = toMap.y * 2f;
            var z = toMap.z * 2f;
            var xx = toMap.x * x;
            var yy = toMap.y * y;
            var zz = toMap.z * z;
            var xy = toMap.x * y;
            var xz = toMap.x * z;
            var yz = toMap.y * z;
            var wx = toMap.w * x;
            var wy = toMap.w * y;
            var wz = toMap.w * z;
            _m00 = 1f - (yy + zz);
            _m01 = xy - wz;
            _m02 = xz + wy;
            _m10 = xy + wz;
            _m11 = 1f - (xx + zz);
            _m12 = yz - wx;
            _m20 = xz - wy;
            _m21 = yz + wx;
            _m22 = 1f - (xx + yy);
        }

        /// <summary>
        /// Adds <paramref name="corners"/> from <paramref name="first"/> on, four to a glyph, to
        /// <paramref name="positions"/> in the batch's frame, and grows the batch's bounds <paramref name="min"/> and
        /// <paramref name="max"/> around them.
        /// </summary>
        public void Write(Vector3[] positions, int offset, Vector3[] corners, int first, int count, ref Vector2 min, ref Vector2 max)
        {
            var end = first + count;
            for (var i = first; i < end; i++)
            {
                var point = corners[i];
                var x = (_at.x + point.x) * _scale;
                var y = (_at.y + point.y) * _scale;
                var z = (_at.z + point.z) * _scale;
                var position = new Vector3(_m00 * x + _m01 * y + _m02 * z, _m10 * x + _m11 * y + _m12 * z,
                    _m20 * x + _m21 * y + _m22 * z);
                if (offset == 0)
                {
                    min = max = position;
                }
                else
                {
                    if (position.x < min.x)
                    {
                        min.x = position.x;
                    }

                    if (position.y < min.y)
                    {
                        min.y = position.y;
                    }

                    if (position.x > max.x)
                    {
                        max.x = position.x;
                    }

                    if (position.y > max.y)
                    {
                        max.y = position.y;
                    }
                }

                positions[offset++] = position;
            }
        }
    }
}
