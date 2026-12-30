using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A lamp. Its light goes down and to the sides until the level is in the way.
/// </summary>
public class ArenaLight : MonoBehaviour
{
    [SerializeField] private Color color = new(1f, 0.75f, 0.44f);
    [SerializeField] private float strength = 2f;
    [SerializeField] private int radius = 330; // Pixels
    [SerializeField] private bool isFlickering;
    [SerializeField] private bool isAllAround; // Not only down

    public static readonly List<ArenaLight> All = new();

    private float nextChange;
    private float level = 1f;
    private float share = 1f; // For fading it

    public Color GetColor() { return color * (strength * level * share); }
    public int GetRadius() { return radius; }
    public bool IsAllAround() { return isAllAround; }

    public void SetShare(float newShare) { share = newShare; }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // Mostly fine, then a few bad moments in a row
    void Update()
    {
        if (!isFlickering || Time.time < nextChange) return;

        bool isBad = level > 0.9f && Random.value < 0.75f;
        level = isBad ? Random.Range(0.15f, 0.7f) : 1f;
        nextChange = Time.time + (isBad || Random.value < 0.6f ? Random.Range(0.04f, 0.14f) : Random.Range(0.8f, 4f));
    }
}
