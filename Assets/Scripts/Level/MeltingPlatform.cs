using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Melting ice-cream platform (spec §3 'I', Docs/Art/TILESET.md). Works like a pink one-way
    /// platform (a thin trigger strip on the OneWay layer at the top of its cell, so Creampup can jump
    /// up through it and drop down with S). When Creampup stands on it, it melts through its 4 art
    /// stages and is gone after <see cref="meltTime"/>; it comes back after <see cref="returnTime"/>,
    /// but never while Creampup is inside its cell. Enemies standing on it don't melt it.
    /// The root sits at the cell's centre.
    /// </summary>
    public class MeltingPlatform : MonoBehaviour
    {
        enum Phase { Solid, Melting, Gone, Returning }

        [Tooltip("Seconds from Creampup stepping on it until it is gone.")]
        [SerializeField] float meltTime = 1.2f;
        [Tooltip("Seconds it stays gone before coming back.")]
        [SerializeField] float returnTime = 3f;
        [SerializeField] float fadeInTime = 0.25f;

        [Header("Parts (set by the setup tool)")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Collider2D strip;
        [SerializeField] Sprite[] stages;

        Phase phase;
        float phaseTime;

        float Top => transform.position.y + 0.5f;

        void Start() => SetSolid();

        void SetSolid()
        {
            phase = Phase.Solid;
            phaseTime = 0f;
            if (strip != null) strip.enabled = true;
            if (visual != null)
            {
                visual.enabled = true;
                visual.color = Color.white;
                visual.transform.localPosition = Vector3.zero;
                if (stages != null && stages.Length > 0) visual.sprite = stages[0];
            }
        }

        void Update()
        {
            phaseTime += Time.deltaTime;
            switch (phase)
            {
                case Phase.Solid:
                    if (CreampupStandsOnIt())
                    {
                        phase = Phase.Melting;
                        phaseTime = 0f;
                        AudioManager.Instance?.PlaySfx("melt_start", 1f, 0.05f);
                    }
                    break;

                case Phase.Melting:
                    float progress = Mathf.Clamp01(phaseTime / Mathf.Max(0.05f, meltTime));
                    if (visual != null)
                    {
                        if (stages != null && stages.Length > 0)
                            visual.sprite = stages[Mathf.Min(stages.Length - 1, (int)(progress * stages.Length))];
                        // A small wobble that grows as it melts.
                        float wobble = 0.015f + 0.03f * progress;
                        visual.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 45f) * wobble, 0f, 0f);
                    }
                    if (progress >= 1f)
                    {
                        phase = Phase.Gone;
                        phaseTime = 0f;
                        if (strip != null) strip.enabled = false;
                        if (visual != null) visual.enabled = false;
                        Fx.Burst((Vector2)transform.position + new Vector2(0f, 0.3f), new Color(0.65f, 0.9f, 0.8f), 6);
                    }
                    break;

                case Phase.Gone:
                    if (phaseTime >= returnTime && !CreampupInCell())
                    {
                        phase = Phase.Returning;
                        phaseTime = 0f;
                        if (visual != null)
                        {
                            visual.enabled = true;
                            visual.transform.localPosition = Vector3.zero;
                            if (stages != null && stages.Length > 0) visual.sprite = stages[0];
                        }
                    }
                    break;

                case Phase.Returning:
                    if (CreampupInCell())
                    {
                        // Wait until he is out of the way.
                        if (visual != null) visual.color = new Color(1f, 1f, 1f, 0.3f);
                        phaseTime = 0f;
                        break;
                    }
                    if (visual != null) visual.color = new Color(1f, 1f, 1f, Mathf.Clamp01(phaseTime / Mathf.Max(0.01f, fadeInTime)));
                    if (phaseTime >= fadeInTime) SetSolid();
                    break;
            }
        }

        bool CreampupStandsOnIt()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || !player.Grounded) return false;
            Vector2 feet = player.FeetPosition;
            return Mathf.Abs(feet.x - transform.position.x) <= 0.5f + 0.34f
                   && feet.y >= Top - 0.06f && feet.y <= Top + 0.08f;
        }

        bool CreampupInCell()
        {
            PlayerController player = PlayerController.Current;
            if (player == null) return false;
            Vector2 feet = player.FeetPosition;
            Vector2 c = transform.position;
            return Mathf.Abs(feet.x - c.x) <= 0.5f + 0.34f && feet.y <= c.y + 0.55f && feet.y + 0.7f >= c.y - 0.5f;
        }
    }
}
