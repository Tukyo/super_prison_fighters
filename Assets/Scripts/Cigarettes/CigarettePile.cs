using UnityEngine;

/// <summary>
/// Your cigarettes lying in your cell: loose ones, then packs, then cartons. What doesn't fit anymore isn't shown.
/// </summary>
public class CigarettePile : MonoBehaviour
{
    [Header("References")]
    // In the order they turn up
    [SerializeField] private GameObject[] loose;
    [SerializeField] private GameObject[] packs;
    [SerializeField] private GameObject[] cartons;

    void OnEnable()
    {
        CigaretteManager.OnChanged += Refresh;
        Refresh();
    }

    void OnDisable() { CigaretteManager.OnChanged -= Refresh; }

    private void Refresh()
    {
        int owned = CigaretteManager.Instance.GetOwned();
        CigaretteConfig config = CigaretteManager.Instance.GetConfig();
        int packCount = owned / config.packSize;
        Show(loose, owned % config.packSize);
        Show(packs, packCount % config.cartonSize);
        Show(cartons, packCount / config.cartonSize);
    }

    private static void Show(GameObject[] things, int count)
    {
        for (int i = 0; i < things.Length; i++) things[i].SetActive(i < count);
    }
}
