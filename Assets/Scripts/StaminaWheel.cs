using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BOTW-style stamina wheel. Create UI Image, set Image Type to Filled,
/// Fill Method to Radial 360. Attach this, drag Player + Image in.
/// Hides itself when stamina is full.
/// </summary>
public class StaminaWheel : MonoBehaviour
{
    public PlayerController3D player;
    public Image wheelImage;

    void Update()
    {
        if (player == null || wheelImage == null) return;
        float fill = player.Stamina01;
        wheelImage.fillAmount = fill;
        wheelImage.enabled = fill < 0.999f;
        wheelImage.color = fill > 0.25f ? Color.green : Color.red;
    }
}
