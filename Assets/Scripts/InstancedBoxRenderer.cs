using System.Collections.Generic;
using UnityEngine;

public class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Matrix4x4[] batch = new Matrix4x4[MaxBatchSize];

    // Dot-product culling parameters (cos(65 deg) ≈ 0.42)
    public bool EnableCulling { get; set; } = true;
    public float MinDotThreshold { get; set; } = 0.42f;
    public float MaxRange { get; set; } = 45f;

    public InstancedBoxRenderer(Mesh mesh, Material material)
    {
        this.mesh = mesh;
        this.material = material;
    }

    public void Render(List<Matrix4x4> matrices, Camera cam = null)
    {
        if (matrices == null || matrices.Count == 0) return;

        bool canCull = EnableCulling && cam != null;
        Vector3 camPos = canCull ? cam.transform.position : Vector3.zero;
        Vector3 camForward = canCull ? cam.transform.forward : Vector3.forward;

        for (int i = 0; i < matrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - i);
            for (int j = 0; j < count; j++)
            {
                Matrix4x4 mat = matrices[i + j];

                if (canCull)
                {
                    Vector3 boxPos = mat.GetPosition();
                    Vector3 scale = mat.lossyScale;

                    // Account for wide ground slabs so they don't vanish while you're still standing on them
                    float halfExtent = Mathf.Max(scale.x, scale.y) * 0.5f;
                    Vector3 toBox = boxPos - camPos;
                    float distance = toBox.magnitude;

                    if (distance > 0.001f)
                    {
                        float dot = Vector3.Dot(camForward, toBox / distance);

                        // Outside camera cone or max distance -> scale to zero!
                        if (distance - halfExtent > MaxRange || (dot < MinDotThreshold && halfExtent < 5f))
                        {
                            mat = Matrix4x4.TRS(boxPos, mat.rotation, Vector3.zero);
                        }
                    }
                }

                batch[j] = mat;
            }
            Graphics.DrawMeshInstanced(mesh, 0, material, batch, count);
        }
    }
}