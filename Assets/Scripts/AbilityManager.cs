using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Selects the hero's rune-like abilities:
/// 1 = Magnet, 2 = Stasis (draw), 3 = Round Bomb, 4 = Square Bomb.
/// Attach to Player. Optional UI Text shows the selected ability.
/// </summary>
public class AbilityManager : MonoBehaviour
{
    public enum Ability { Magnet, Stasis, RoundBomb, SquareBomb }
    public Ability current = Ability.Magnet;
    public Text abilityText;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame) current = Ability.Magnet;
        if (kb.digit2Key.wasPressedThisFrame) current = Ability.Stasis;
        if (kb.digit3Key.wasPressedThisFrame) current = Ability.RoundBomb;
        if (kb.digit4Key.wasPressedThisFrame) current = Ability.SquareBomb;

        if (abilityText != null)
            abilityText.text = current switch
            {
                Ability.Magnet => "Magnet (click: grab/release metal)",
                Ability.Stasis => "Stasis (hold Left Mouse: draw, release: freeze)",
                Ability.RoundBomb => "Round Bomb (B: place, B again: detonate)",
                _ => "Square Bomb (B: place, B again: detonate)",
            };
    }
}
