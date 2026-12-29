using UnityEngine;

// What a piece of the level is made of
public class Surface : MonoBehaviour
{
    [SerializeField] private SurfaceID id = SurfaceID.Metal;

    public SurfaceID GetID() { return id; }
}
