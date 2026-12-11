using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Interaction;
using MB13.Aipocalypse.Core.LocalizationSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Localization;
using UnityEngine.Playables;

namespace MB13.Aipocalypse.Core.Debugging
{
    // A Creature Lab pedestal (Prototype_Functionalities): plays its model's clips one after another through its own PlayableGraph (the
    // vendor controller is never used; the lab gives each only its idle), shows its plate (name, role, stats, what it does; the
    // clip's name too when it has several) and turns slowly. With a card, E puts one (LabState.Count) in
    // the fight area (CreatureLab.Spawn). Advanced by ShowcaseTicker (no Update).
    public sealed class CreatureShowcase : MonoBehaviour, IFarInteractable
    {
        static readonly LocalizedString FightVerb = Loc.Interaction("verb.fight");

        [SerializeField] Animator _model;
        [SerializeField] AnimationClip[] _clips = System.Array.Empty<AnimationClip>();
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

        PlayableGraph _graph;
        AnimationPlayableOutput _output;
        AnimationClipPlayable _playing;
        AnimationLayerMixerPlayable _mixer;
        ClipCycle _cycle;
        CreatureLab _lab;
        float _elapsed;
        int _index = -1;

        public void Bind(CreatureLab lab) => _lab = lab;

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
        }

        void OnDisable()
        {
            if (_graph.IsValid())
                _graph.Destroy();
        }

        public void Advance(float deltaTime)
        {
            if (!_graph.IsValid() || deltaTime <= 0f)
                return;
            _elapsed += deltaTime;
            (int index, float time) = _cycle.At(_elapsed);
            if (index != _index && _clips[index] != null)
            {
                if (_playing.IsValid())
                    _playing.Destroy();
                _playing = AnimationClipPlayable.Create(_graph, _clips[index]);
                _playing.SetApplyFootIK(false);
                if (_mixer.IsValid())
                {
                    _graph.Connect(_playing, 0, _mixer, 0);
                    _mixer.SetInputWeight(0, 1f);
                }
                else
                    _output.SetSourcePlayable(_playing);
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
