using UnityEngine;

/// <summary>Gira a câmera devagar em volta de um ponto (fundo dos menus).</summary>
public class SlowOrbit : MonoBehaviour
{
    public Vector3 center;
    public float radius = 22f;
    public float height = 7f;
    public float speed = 4f; // graus por segundo
    float _angle;

    void Start() => _angle = Random.Range(0f, 360f);

    void LateUpdate()
    {
        _angle += speed * Time.deltaTime;
        var off = Quaternion.Euler(0, _angle, 0) * new Vector3(0, 0, -radius);
        transform.position = center + off + Vector3.up * height;
        transform.LookAt(center + Vector3.up * 2f);
    }
}
