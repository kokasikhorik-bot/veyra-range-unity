using UnityEngine;

public sealed class VeyraTarget : MonoBehaviour
{
    float fall;
    Quaternion rest;
    Collider hitbox;
    void Awake()
    {
        rest = transform.rotation;
        hitbox = GetComponent<Collider>();
        var anim = GetComponentInChildren<Animation>();
        if (anim) anim.Stop();
    }
    public bool React()
    {
        if (fall > 0) return false;
        fall = .001f; hitbox.enabled = false; return true;
    }
    public void ResetTarget() { fall = 0; transform.rotation = rest; hitbox.enabled = true; }
    void Update()
    {
        if (fall <= 0) return;
        fall += Time.deltaTime;
        transform.rotation = rest * Quaternion.Euler(-Mathf.Min(fall * 170, 88), 0, 0);
        if (fall > 4) ResetTarget();
    }
}
