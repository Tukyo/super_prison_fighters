using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Copies of a body that stay where it was and crumble away. Only for show.
/// </summary>
public class PixelAfterimages
{
    private class Copy
    {
        public MeshRenderer renderer;
        public Material material;
        public MaterialPropertyBlock pose;
        public float bornAt;
    }

    private readonly PixelBody body;
    private readonly float life; // Seconds
    private readonly List<Copy> copies = new(); // Used again once they're gone

    public PixelAfterimages(PixelBody newBody, float newLife)
    {
        body = newBody;
        life = newLife;
    }

    public void Add()
    {
        Copy copy = copies.Find(other => !other.renderer.enabled) ?? Create();
        body.CopyLook(copy.material, copy.pose);
        PixelBody.SetFade(copy.material, 1f);
        copy.renderer.SetPropertyBlock(copy.pose);
        copy.renderer.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
        copy.renderer.enabled = true;
        copy.bornAt = Time.time;
    }

    private Copy Create()
    {
        MeshRenderer original = body.GetRenderer();
        GameObject holder = new("Afterimage");
        holder.transform.localScale = body.transform.lossyScale;
        holder.AddComponent<MeshFilter>().sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;

        Copy copy = new() { renderer = holder.AddComponent<MeshRenderer>(), material = new Material(original.sharedMaterial), pose = new MaterialPropertyBlock() };
        copy.renderer.sharedMaterial = copy.material;
        copy.renderer.sortingLayerID = original.sortingLayerID;
        copy.renderer.sortingOrder = original.sortingOrder - 1;
        copies.Add(copy);
        return copy;
    }

    public void Update()
    {
        foreach (Copy copy in copies)
        {
            if (!copy.renderer.enabled) continue;

            float left = 1f - (Time.time - copy.bornAt) / life;
            copy.renderer.enabled = left > 0f;
            PixelBody.SetFade(copy.material, left);
        }
    }

    public void Remove()
    {
        foreach (Copy copy in copies)
        {
            if (copy.renderer != null) Object.Destroy(copy.renderer.gameObject); // The scene may have taken it along
            Object.Destroy(copy.material);
        }

        copies.Clear();
    }
}
