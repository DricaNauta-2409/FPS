using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Coloque num GameObject vazio: cria a malha da água (grade subdividida) e
/// calcula a altura das ondas na CPU com a mesma fórmula do shader "Custom/URP Water".
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WaterSurface : MonoBehaviour
{
    public static readonly List<WaterSurface> All = new List<WaterSurface>();

    [Tooltip("Tamanho da água em metros (X, Z).")]
    public Vector2 size = new Vector2(200, 200);
    [Tooltip("Quadrados por lado. Mais = ondas mais suaves, porém mais pesado.")]
    [Range(10, 250)] public int resolution = 150;

    Material _mat;
    Vector2 _builtSize;
    int _builtRes;

    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        BuildMesh();
    }

    void OnDisable() => All.Remove(this);

    void OnValidate() => BuildMesh();

    void BuildMesh()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf.sharedMesh != null && _builtSize == size && _builtRes == resolution && mf.sharedMesh.name == "WaterGrid") return;
        _builtSize = size; _builtRes = resolution;

        int n = resolution + 1;
        var verts = new Vector3[n * n];
        var uvs = new Vector2[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / resolution, v = (float)z / resolution;
                verts[z * n + x] = new Vector3((u - 0.5f) * size.x, 0, (v - 0.5f) * size.y);
                uvs[z * n + x] = new Vector2(u, v);
            }

        var tris = new int[resolution * resolution * 6];
        int i = 0;
        for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                int a = z * n + x;
                tris[i++] = a; tris[i++] = a + n; tris[i++] = a + 1;
                tris[i++] = a + 1; tris[i++] = a + n; tris[i++] = a + n + 1;
            }

        var mesh = new Mesh { name = "WaterGrid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        // margem nos bounds para as ondas não sumirem no culling
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(size.x, 20, size.y));
        mf.sharedMesh = mesh;
    }

    public bool Contains(Vector3 worldPos)
    {
        Vector3 local = transform.InverseTransformPoint(worldPos);
        return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.y * 0.5f;
    }

    /// <summary>Altura da superfície (Y em mundo) na posição XZ dada.</summary>
    public float GetHeight(Vector3 worldPos)
    {
        if (_mat == null) _mat = GetComponent<MeshRenderer>().sharedMaterial;
        if (_mat == null || !_mat.HasProperty("_WaveA")) return transform.position.y;

        Vector4 wa = _mat.GetVector("_WaveA"), wb = _mat.GetVector("_WaveB"), wc = _mat.GetVector("_WaveC");
        float t = (Application.isPlaying ? Time.timeSinceLevelLoad : Time.realtimeSinceStartup) * _mat.GetFloat("_WaveSpeed");

        // As ondas Gerstner também movem os vértices em X/Z; algumas iterações acham o ponto certo.
        Vector3 p = new Vector3(worldPos.x, transform.position.y, worldPos.z);
        Vector3 off = Vector3.zero;
        for (int it = 0; it < 3; it++)
        {
            off = Gerstner(wa, p, t) + Gerstner(wb, p, t) + Gerstner(wc, p, t);
            p.x = worldPos.x - off.x;
            p.z = worldPos.z - off.z;
        }
        return transform.position.y + off.y;
    }

    static Vector3 Gerstner(Vector4 wave, Vector3 p, float t)
    {
        float steep = wave.z;
        float k = 2 * Mathf.PI / Mathf.Max(wave.w, 0.01f);
        float c = Mathf.Sqrt(9.8f / k);
        Vector2 d = new Vector2(wave.x + 1e-5f, wave.y + 1e-5f).normalized;
        float f = k * (d.x * p.x + d.y * p.z - c * t);
        float a = steep / k;
        return new Vector3(d.x * a * Mathf.Cos(f), a * Mathf.Sin(f), d.y * a * Mathf.Cos(f));
    }

    /// <summary>Acha a água que cobre esta posição (ou null).</summary>
    public static WaterSurface Find(Vector3 worldPos)
    {
        foreach (var w in All) if (w.Contains(worldPos)) return w;
        return null;
    }
}
