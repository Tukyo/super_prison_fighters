using UnityEngine;

// What a piece of the level is made of
public class Surface : MonoBehaviour
{
    [SerializeField] private MaterialID id = MaterialID.Metal;

    public MaterialID GetID() { return id; }
}
