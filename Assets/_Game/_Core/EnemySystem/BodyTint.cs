using UnityEngine;

namespace MB13.Aipocalypse.Core.EnemySystem
{
    // An enemy's hit flash and its finisher glow (EnemyReactionSettings HitFlash*, StaggerGlowColor). A property block takes
    // a renderer off the SRP Batcher, so one is only set while a colour shows. Advanced by EnemyBody.
    public sealed class BodyTint
    {
        // One block for every body: its only value is set right before each use.
        static MaterialPropertyBlock _block;

        readonly SkinnedMeshRenderer[] _renderers;
        float _flashLeft;
        float _glowLeft;

        public BodyTint(SkinnedMeshRenderer[] renderers) => _renderers = renderers;

        public bool Flashing => _flashLeft > 0f;
        // Staggered by fire and still up: a finisher can take it.
        public bool Glowing => _glowLeft > 0f;
        public bool Busy => _flashLeft > 0f || _glowLeft > 0f;

        public void Flash(EnemyReactionSettings settings)
        {
            if (settings == null || settings.HitFlashTime <= 0f || _renderers == null || _renderers.Length == 0)
                return;
            Apply(settings, settings.HitFlashColor);
            _flashLeft = settings.HitFlashTime;
        }

        // Glows for `seconds` (a hit flash shows over it meanwhile).
        public void Glow(EnemyReactionSettings settings, float seconds)
        {
            if (settings == null || settings.StaggerGlowColor.a <= 0f || _renderers == null)
                return;
            _glowLeft = seconds;
            Apply(settings, settings.StaggerGlowColor);
        }

        // A new life: no flash, no glow.
        public void Reset()
        {
            if (Busy)
                ClearBlocks();
            _flashLeft = 0f;
            _glowLeft = 0f;
        }

        // A dead body stops glowing at once.
        public void Advance(EnemyReactionSettings settings, float deltaTime, bool dead)
        {
            if (_flashLeft > 0f && _flashLeft - deltaTime <= 0f)
            {
                _flashLeft = 0f;
                ClearBlocks();
                if (_glowLeft > 0f)
                    Apply(settings, settings.StaggerGlowColor);
            }
            else if (_flashLeft > 0f)
                _flashLeft -= deltaTime;
            if (_glowLeft <= 0f)
                return;
            _glowLeft -= deltaTime;
            if (_glowLeft > 0f && !dead)
                return;
            _glowLeft = 0f;
            if (_flashLeft <= 0f)
                ClearBlocks();
        }

        void Apply(EnemyReactionSettings settings, Color color)
        {
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(settings.HitFlashProperty, color);
            foreach (SkinnedMeshRenderer r in _renderers)
                r.SetPropertyBlock(_block);
        }

        void ClearBlocks()
        {
            if (_renderers == null)
                return;
            foreach (SkinnedMeshRenderer r in _renderers)
                r.SetPropertyBlock(null);
        }
    }
}
