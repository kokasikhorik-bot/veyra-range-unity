using UnityEngine;
public sealed class VeyraSpark : MonoBehaviour
{
    public Vector3 Velocity;
    float life = .4f;
    void Update()
    {
        life -= Time.deltaTime;
        Velocity += Vector3.down * 9.8f * Time.deltaTime;
        transform.position += Velocity * Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }
}
