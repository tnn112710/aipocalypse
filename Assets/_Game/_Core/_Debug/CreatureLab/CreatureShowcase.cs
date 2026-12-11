using System;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Interaction;
using MB13.Aipocalypse.Core.LocalizationSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Playables;
using Random = UnityEngine.Random;

namespace MB13.Aipocalypse.Core.Debugging
{
    // A Creature Lab pedestal (Prototype_Functionalities): plays its model's clips one after another through its own PlayableGraph (the
    // vendor controller is never used; the lab gives each only its idle), shows its plate (name, role, stats, what it does; the
    // clip's name too when it has several) and turns slowly. With a card, E puts one (LabState.Count) in
    // the fight area (CreatureLab.Spawn). Advanced by ShowcaseTicker (no Update).
    // It also plays along (user, 2026-12-12): a bullet on its model's collider plays a hit clip and its kind's hit effect (it never
    // dies), a player within SwingReach gets one of its attacks swung at them (no damage, it stays on its stand), and the move
    // preview (a LabButton, PlayMoves) plays its attacks one by one with their names over the stand. Then back to the idle.
    public sealed class CreatureShowcase : MonoBehaviour, IFarInteractable, IHitReaction
    {
        static readonly LocalizedString FightVerb = Loc.Interaction("verb.fight");

        // One of its kind's attacks at this stand's rank: its clip and its name (dev label).
        [Serializable]
        public struct Move
        {
            public AnimationClip Clip;
            public string Name;
        }

        [SerializeField] Animator _model;
        [SerializeField] AnimationClip[] _clips = Array.Empty<AnimationClip>();
        [SerializeField, Tooltip("Empty = display only (no prompt)")] EnemySpawnCard _card;
        [SerializeField, Range(0, EnemyRankSettings.Count), Tooltip("A ranked kind's rank this pedestal spawns (and shows); 0 = the lab's variant decides")]
        int _rank;
        [SerializeField, Tooltip("Shown on the sign and in the prompt (dev label)")] string _label;
        [SerializeField, TextArea, Tooltip("Under the name on the plate: role, stats, what it does (dev label, rich text)")] string _details;
        [SerializeField] TMP_Text _sign;
        [SerializeField, Min(0f), Tooltip("Seconds each clip's last frame is held")] float _pause = 0.6f;
        [SerializeField, Tooltip("Degrees a second the model turns")] float _turnSpeed = 6f;
        [SerializeField, Tooltip("The kind's held pose over the clips through its mask (its controller's Grip layer: the Archer's bow " +
            "in a closed hand); empty = none")]
        AnimationClip _hold;
        [SerializeField] AvatarMask _holdMask;
        [SerializeField, Tooltip("Its kind's attacks at this stand's rank, in order (the move preview, the swing at a player too close)")]
        Move[] _moves = Array.Empty<Move>();
        [SerializeField, Tooltip("Hit clips: one plays when a bullet lands on the model")] AnimationClip[] _hits = Array.Empty<AnimationClip>();
        [SerializeField, Tooltip("Shown where a bullet lands on the model (its kind's hit effect); empty = none")] PooledEffect _hitEffect;
        [SerializeField, Tooltip("The label over a rank stand (its numeral): the move preview writes the move's name there")] TMP_Text _caption;
        [SerializeField, Min(0f), Tooltip("Metres from the stand within which it swings at the player (0 = never)")] float _swingReach = 2.2f;
        [SerializeField, Min(0f), Tooltip("Seconds between two swings at a player standing close")] float _swingCooldown = 2f;
        [SerializeField, Min(0f), Tooltip("Seconds between two moves of the preview")] float _movePause = 0.5f;

        PlayableGraph _graph;
        AnimationPlayableOutput _output;
        AnimationClipPlayable _playing;
        AnimationLayerMixerPlayable _mixer;
        ClipCycle _cycle;
        CreatureLab _lab;
        EffectPool _effects;
        float _elapsed;
        int _index = -1;
        // A clip played once over the idle cycle (a hit, a swing, a previewed move), for _oneShotLength (+ the preview's pause).
        AnimationClip _oneShot;
        float _oneShotTime, _oneShotLength;
        bool _oneShotIsHit;
        int _preview = -1;
        string _captionText;
        float _nextSwing;
        Vector3? _faceTowards;

        public bool Previewing => _preview >= 0;

        public void Bind(CreatureLab lab, EffectPool effects = null)
        {
            _lab = lab;
            _effects = effects;
        }

        void OnEnable()
        {
            if (_model == null || _clips.Length == 0)
                return;
            var lengths = new float[_clips.Length];
            for (int i = 0; i < _clips.Length; i++)
                lengths[i] = _clips[i] != null ? _clips[i].length : 0f;
            _cycle = new ClipCycle(lengths, _pause);
            _graph = PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _output = AnimationPlayableOutput.Create(_graph, "Showcase", _model);
            if (_hold != null)
            {
                _mixer = AnimationLayerMixerPlayable.Create(_graph, 2);
                var hold = AnimationClipPlayable.Create(_graph, _hold);
                hold.SetApplyFootIK(false);
                _graph.Connect(hold, 0, _mixer, 1);
                _mixer.SetInputWeight(1, 1f);
                if (_holdMask != null)
                    _mixer.SetLayerMaskFromAvatarMask(1, _holdMask);
                _output.SetSourcePlayable(_mixer);
            }
            _index = -1;
            _oneShot = null;
            _preview = -1;
        }

        void OnDisable()
        {
            if (_graph.IsValid())
                _graph.Destroy();
        }

        // `player`: where the player stands (null = none), for the swing at one too close.
        public void Advance(float deltaTime, Vector3? player = null)
        {
            if (!_graph.IsValid() || deltaTime <= 0f)
                return;
            if (_oneShot != null)
            {
                _oneShotTime += deltaTime;
                if (_oneShotTime < _oneShotLength)
                {
                    _playing.SetTime(Mathf.Min(_oneShotTime, _oneShot.length));
                    Face(deltaTime);
                    _graph.Evaluate(0f);
                    return;
                }
                _oneShot = null;
                _faceTowards = null;
                if (_preview >= 0 && !NextMove())
                    EndPreview();
                if (_oneShot != null)
                {
                    _graph.Evaluate(0f);
                    return;
                }
                _index = -1;
            }
            else if (player is { } at && _swingReach > 0f && _moves.Length > 0 && Time.time >= _nextSwing
                     && FlatMath.SqrDistance(at, transform.position) <= _swingReach * _swingReach)
            {
                Move move = _moves[Random.Range(0, _moves.Length)];
                if (move.Clip != null)
                {
                    _nextSwing = Time.time + move.Clip.length + _swingCooldown;
                    _faceTowards = at;
                    PlayOnce(move.Clip, move.Clip.length, false);
                    _graph.Evaluate(0f);
                    return;
                }
            }

            _elapsed += deltaTime;
            (int index, float time) = _cycle.At(_elapsed);
            if (index != _index && _clips[index] != null)
            {
                Play(_clips[index]);
                _index = index;
                // A rank pedestal's sign is its kind's shared plate, written once by the builder.
                if (_sign != null && _rank == 0)
                    _sign.text = $"{_label}\n<size=52%>{_details}</size>" + (_clips.Length > 1 ? $"\n<size=34%><alpha=#99>{_clips[index].name}</size>" : "");
            }
            if (_playing.IsValid())
                _playing.SetTime(time);
            _graph.Evaluate(0f);
            _model.transform.Rotate(0f, _turnSpeed * deltaTime, 0f, Space.World);
        }

        // The move preview: its attacks one by one, each named over the stand; false when it has none.
        public bool PlayMoves()
        {
            if (!_graph.IsValid() || _moves.Length == 0)
                return false;
            _preview = -1;
            if (_caption != null && _captionText == null)
                _captionText = _caption.text;
            if (!NextMove())
            {
                EndPreview();
                return false;
            }
            return true;
        }

        // A bullet (or any hit) on the model: a hit clip and its kind's hit effect; it never dies. A swing or the preview goes on.
        public void React(Collider collider, in DamageInfo info)
        {
            if (_effects != null && _hitEffect != null)
            {
                Vector3 along = info.Force.sqrMagnitude > 0.0001f ? info.Force.normalized : (info.Point - collider.bounds.center).normalized;
                _effects.Spawn(_hitEffect, info.Point, along.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(-along) : Quaternion.identity);
            }
            if (_hits.Length == 0 || !_graph.IsValid() || (_oneShot != null && !_oneShotIsHit))
                return;
            // Shotgun pellets and automatic fire restart the clip only after a moment, so it reads as a flinch, not a stutter.
            if (_oneShot != null && _oneShotTime < 0.15f)
                return;
            AnimationClip hit = _hits[Random.Range(0, _hits.Length)];
            if (hit != null)
                PlayOnce(hit, hit.length, true);
        }

        bool NextMove()
        {
            while (++_preview < _moves.Length)
            {
                Move move = _moves[_preview];
                if (move.Clip == null)
                    continue;
                PlayOnce(move.Clip, move.Clip.length + _movePause, false);
                if (_caption != null)
                    _caption.text = (_rank > 0 ? EnemyRankSettings.Numeral(_rank) + "\n" : "") + $"<size=45%>{move.Name}</size>";
                return true;
            }
            return false;
        }

        void EndPreview()
        {
            _preview = -1;
            if (_caption != null && _captionText != null)
                _caption.text = _captionText;
        }

        void PlayOnce(AnimationClip clip, float length, bool hit)
        {
            Play(clip);
            _oneShot = clip;
            _oneShotTime = 0f;
            _oneShotLength = length;
            _oneShotIsHit = hit;
            _playing.SetTime(0f);
        }

        void Play(AnimationClip clip)
        {
            if (_playing.IsValid())
                _playing.Destroy();
            _playing = AnimationClipPlayable.Create(_graph, clip);
            _playing.SetApplyFootIK(false);
            if (_mixer.IsValid())
            {
                _graph.Connect(_playing, 0, _mixer, 0);
                _mixer.SetInputWeight(0, 1f);
            }
            else
                _output.SetSourcePlayable(_playing);
        }

        // Turning to the player it swings at.
        void Face(float deltaTime)
        {
            if (_faceTowards is not { } at)
                return;
            Vector3 to = at - _model.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.0001f)
                return;
            _model.transform.rotation = Quaternion.RotateTowards(_model.transform.rotation, Quaternion.LookRotation(to), 540f * deltaTime);
        }

        public bool TryGetPrompt(GameObject actor, out InteractionPrompt prompt)
        {
            prompt = default;
            if (_card == null || _lab == null)
                return false;
            prompt = new InteractionPrompt(FightVerb.Text(), _rank > 0 ? $"{_label} {EnemyRankSettings.Numeral(_rank)}" : _label);
            return true;
        }

        public void Interact(GameObject actor)
        {
            if (_lab == null || _card == null)
                return;
            _lab.Spawn(_card, _rank);
        }
    }
}
