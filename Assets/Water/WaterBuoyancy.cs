using UnityEngine;

/// <summary>
/// Faz um Rigidbody boiar na WaterSurface. Use pontos de flutuação nos cantos do
/// objeto (barco) ou deixe vazio para usar só o centro.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class WaterBuoyancy : MonoBehaviour
{
    [Tooltip("Pontos onde a força de empuxo é aplicada. Vazio = centro do objeto.")]
    public Transform[] floatPoints;
    [Tooltip("Profundidade em que o empuxo atinge força máxima.")]
    public float depthBeforeSubmerged = 1f;
    [Tooltip("Multiplicador do empuxo (1 = equilibra a gravidade com o ponto totalmente submerso).")]
    public float buoyancy = 2f;
    public float waterDrag = 1.5f;
    public float waterAngularDrag = 1f;

    Rigidbody _rb;
    float _airDrag, _airAngularDrag;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _airDrag = _rb.drag;
        _airAngularDrag = _rb.angularDrag;
    }

    void FixedUpdate()
    {
        int count = floatPoints != null && floatPoints.Length > 0 ? floatPoints.Length : 1;
        bool inWater = false;

        for (int i = 0; i < count; i++)
        {
            Vector3 p = floatPoints != null && floatPoints.Length > 0 && floatPoints[i] ? floatPoints[i].position : transform.position;
            var water = WaterSurface.Find(p);
            if (water == null) continue;

            float depth = water.GetHeight(p) - p.y;
            if (depth <= 0) continue;
            inWater = true;

            float submerged = Mathf.Clamp01(depth / depthBeforeSubmerged);
            Vector3 force = -Physics.gravity * (_rb.mass / count) * submerged * buoyancy;
            _rb.AddForceAtPosition(force, p, ForceMode.Force);
        }

        _rb.drag = inWater ? waterDrag : _airDrag;
        _rb.angularDrag = inWater ? waterAngularDrag : _airAngularDrag;
    }
}
