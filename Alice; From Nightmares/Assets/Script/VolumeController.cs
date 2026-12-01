using UnityEngine;
using UnityEngine.Rendering;

public class VolumeController : MonoBehaviour
{
    public static VolumeController Instance { get; private set; }

    [SerializeField] private Volume normalVolume;
    [SerializeField] private Volume[] effectVolumes;

    private void Awake()
    {
        Instance = this;
    }

    public void ResetAllVolumes()
    {
        foreach (Volume volume in effectVolumes)
        {
            if (volume != null && volume != normalVolume)
                volume.weight = 0f;
        }

        if (normalVolume != null)
            normalVolume.weight = 1f;
    }


}
