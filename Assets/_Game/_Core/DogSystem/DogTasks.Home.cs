using MB13.Aipocalypse.Core.World;
using Opsive.BehaviorDesigner.Runtime.Tasks;
using Opsive.BehaviorDesigner.Runtime.Tasks.Actions;
using Opsive.Shared.Utility;
using UnityEngine;

namespace MB13.Aipocalypse.Core.DogSystem
{
    // The dog's tree (DogTasks.cs): herding, staying, nights and days at home.

    // ---- The farm: herding ----

    [Category("Aipocalypse/Dogs")]
    public sealed class DogIsHerding : DogCondition
    {
        protected override bool Check() => _dog.State.Order == DogOrder.Herding;
    }

    // Gets behind the animal farthest from home (from home's side), barks it on and hurries it; on to the next. All home,
    // or HerdGiveUp: it stays at home.
    [Category("Aipocalypse/Dogs")]
    public sealed class DogHerd : ActionNode
    {
        Dog _dog;
        float _nextGo;
        float _nextBark;
        readonly System.Collections.Generic.List<HerdView> _views = new();
        readonly System.Collections.Generic.Dictionary<int, float> _bestDistance = new();
        readonly System.Collections.Generic.Dictionary<int, float> _progressAt = new();

        public override void OnAwake() => _dog = GetComponent<Dog>();

        public override void OnStart()
        {
            _bestDistance.Clear();
            _progressAt.Clear();
            _dog.SetSniffing(false);
        }

        public override TaskStatus OnUpdate()
        {
            float now = Time.time;
            DogManager manager = _dog.Manager;
            var herd = manager.Herd;
            if (herd == null || !herd.TryGetHome(out Vector3 home))
                return Finish();
            if (DogState.HerdDone(herd.CountHome(), herd.Count, _dog.State.HerdStartedAt, now))
                return Finish();
            if (now < _nextGo)
                return TaskStatus.Running;
            _nextGo = now + 0.5f;
            _views.Clear();
            for (int i = 0; i < herd.Count; i++)
            {
                IHerdAnimal animal = herd.Animal(i);
                float distance = FlatMath.Length(animal.Transform.position - home);
                if (!_bestDistance.TryGetValue(i, out float best) || distance < best - 0.5f)
                {
                    _bestDistance[i] = distance;
                    _progressAt[i] = now;
                }
                _views.Add(new HerdView(i, animal.Transform.position, animal.Speed, animal.IsHome || animal.Sleeping, now - _progressAt[i]));
            }
            int target = DogState.PickHerdTarget(_views, home);
            if (target < 0)
                return Finish();
            IHerdAnimal chosen = herd.Animal(target);
            Vector3 away = chosen.Transform.position - home;
            away.y = 0f;
            Vector3 behind = chosen.Transform.position + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * _dog.Settings.HerdBehind;
            if (!DogWalk.Near(_dog, behind, 1.5f))
            {
                DogWalk.Go(_dog, behind, DogGait.Canter);
                return TaskStatus.Running;
            }
            _dog.Legs.Face(chosen.Transform.position);
            if (now >= _nextBark)
            {
                _nextBark = now + Random.Range(3f, 6f);
                if (manager.TryPlay(_dog, DogSound.Bark) && _dog.Standing)
                    _dog.Act(DogAct.Bark);
            }
            chosen.Hurry();
            return TaskStatus.Running;
        }

        TaskStatus Finish()
        {
            DogRoster roster = _dog.Roster;
            _dog.State.SetOrder(DogOrder.Stay, roster.Home(_dog));
            _dog.Act(DogAct.Happy);
            return TaskStatus.Success;
        }
    }

    // ---- Staying ----

    [Category("Aipocalypse/Dogs")]
    public sealed class DogIsStayingOut : DogCondition
    {
        protected override bool Check() => _dog.State.Order == DogOrder.Stay && !_dog.Roster.InYard(_dog.State.StayPoint);
    }

    // Waits where it was told: back to the spot when it wandered off, then sits, lies, naps, sniffs nearby, watches the
    // player when they're around.
    [Category("Aipocalypse/Dogs")]
    public sealed class DogStayHere : ActionNode
    {
        Dog _dog;
        bool _started;
        float _until;
        bool _walking;

        public override void OnAwake() => _dog = GetComponent<Dog>();

        public override void OnStart()
        {
            _started = true;
            _until = 0f;
            _walking = false;
        }

        public override TaskStatus OnUpdate()
        {
            float now = Time.time;
            DogSettings settings = _dog.Settings;
            Vector3 spot = _dog.State.StayPoint;
            if (_walking && !_dog.Legs.Settled)
                return TaskStatus.Running;
            if (_walking)
            {
                _walking = false;
                _dog.SetSniffing(false);
            }
            if (!DogWalk.Near(_dog, spot, settings.StayRadius))
            {
                _walking = DogWalk.Go(_dog, spot, DogGait.Trot);
                return TaskStatus.Running;
            }
            if (now < _until)
                return TaskStatus.Running;
            DogRoster roster = _dog.Roster;
            Vector3 look = roster.HasPlayer && FlatMath.Length(roster.PlayerPosition - spot) < 30f
                ? roster.PlayerPosition
                : _dog.transform.position + Quaternion.Euler(0f, Random.Range(-90f, 90f), 0f) * _dog.transform.forward * 3f;
            float roll = Random.value;
            if (roll < 0.3f && _dog.Legs.TryFindDestination(spot, settings.StayRadius, 1f, 3, out Vector3 sniff))
            {
                _dog.SetSniffing(true);
                _walking = DogWalk.Go(_dog, sniff, DogGait.Walk);
                return TaskStatus.Running;
            }
            DogPose pose = roll < 0.6f ? DogPose.Sit : roll < 0.9f ? DogPose.Lie : DogPose.Sleep;
            DogWalk.Settle(_dog, pose, look, spot);
            _until = now + Random.Range(8f, 20f);
            return TaskStatus.Running;
        }

        public override void OnEnd()
        {
            if (!_started || _dog == null)
                return;
            _started = false;
            _dog.SetSniffing(false);
        }
    }

    // ---- At home ----

    [Category("Aipocalypse/Dogs")]
    public sealed class DogIsNight : DogCondition
    {
        protected override bool Check() => _dog.Roster.Night;
    }

    // Night at home: a yawn, back to its spot (where it started in the yard), asleep until morning. Once a night
    // (22:00–02:00, a HowlChance roll) it gets up, howls, and lies down again.
    [Category("Aipocalypse/Dogs")]
    public sealed class DogSleepAtHome : ActionNode
    {
        enum Howl { None, Up, Howling }

        Dog _dog;
        bool _asleep;
        Howl _howl;
        float _howlAt;

        public override void OnAwake() => _dog = GetComponent<Dog>();

        public override void OnStart()
        {
            _asleep = false;
            _howl = Howl.None;
            if (_dog.Standing)
                _dog.Act(DogAct.Yawn);
        }

        public override TaskStatus OnUpdate()
        {
            if (_howl != Howl.None)
                return Howling();
            if (!_asleep)
            {
                Vector3 home = _dog.Roster.Home(_dog);
                if (!DogWalk.Near(_dog, home, 1.5f))
                {
                    DogWalk.Go(_dog, home, DogGait.Trot);
                    return TaskStatus.Running;
                }
                DogWalk.Settle(_dog, DogPose.Sleep, _dog.transform.position + _dog.transform.forward, home);
                _asleep = true;
                return TaskStatus.Running;
            }
            var clock = _dog.Manager.Clock;
            if (_dog.Pose == DogPose.Sleep && clock != null && _dog.State.TryHowl(clock.Now.Day, clock.Now.Hour, true, _dog.Roster.Raid, Random.value))
            {
                _dog.SetPose(DogPose.Stand);
                _howl = Howl.Up;
            }
            return TaskStatus.Running;
        }

        // Acts only play on its feet: up first, howl, then back to sleep.
        TaskStatus Howling()
        {
            float now = Time.time;
            if (_howl == Howl.Up)
            {
                if (!_dog.Standing)
                    return TaskStatus.Running;
                _dog.Act(DogAct.Howl);
                _dog.Manager.TryPlay(_dog, DogSound.Howl);
                _howl = Howl.Howling;
                _howlAt = now;
                return TaskStatus.Running;
            }
            if (now - _howlAt < 0.5f || !_dog.Standing)
                return TaskStatus.Running;
            _howl = Howl.None;
            _asleep = false;
            return TaskStatus.Running;
        }
    }

    // Day at home (told to stay in the yard): never long idle. Strolls the yard, sniffs and digs, trots over to its
    // favourite spots, sits and looks round, naps, and now and then a burst of zoomies.
    [Category("Aipocalypse/Dogs")]
    public sealed class DogHomeLife : ActionNode
    {
        enum Activity { None, Stroll, Sniff, Visit, Sit, Nap, Zoomies, Yawn, ChaseSheep, SniffRobot }

        // Relative weights of what it does next.
        static readonly (Activity Activity, float Weight)[] Choices =
        {
            (Activity.Stroll, 28f), (Activity.Sniff, 24f), (Activity.Visit, 15f), (Activity.Sit, 12f), (Activity.Nap, 10f),
            (Activity.Zoomies, 5f), (Activity.Yawn, 6f),
        };

        Dog _dog;
        bool _started;
        Activity _activity;
        float _until;
        int _laps;
        int _step;

        public override void OnAwake() => _dog = GetComponent<Dog>();

        public override void OnStart()
        {
            _started = true;
            _activity = Activity.None;
            _dog.InHomeLife = true;
        }

        public override TaskStatus OnUpdate()
        {
            float now = Time.time;
            if (_activity != Activity.None && !Done(now))
                return TaskStatus.Running;
            _dog.SetSniffing(false);
            if (_activity == Activity.ChaseSheep || _activity == Activity.SniffRobot)
                _dog.GreetedBy = null;
            // Up on its feet before the next thing (after sitting or lying), else a walk would be refused and end at once.
            if (_dog.Pose != DogPose.Stand)
                _dog.SetPose(DogPose.Stand);
            if (!_dog.Standing)
                return TaskStatus.Running;
            Begin(Special(now) ?? Pick(), now);
            return TaskStatus.Running;
        }

        bool Done(float now)
        {
            switch (_activity)
            {
                case Activity.Stroll:
                case Activity.Visit:
                    return _dog.Legs.Settled || now >= _until;
                case Activity.Sniff:
                    if (!_dog.Legs.Settled && now < _until)
                        return false;
                    if (_step == 0)
                    {
                        _step = 1;
                        _dog.SetSniffing(false);
                        if (Random.value < 0.3f)
                            _dog.Act(DogAct.Dig);
                        _until = now + Random.Range(2f, 4f);
                        return false;
                    }
                    return now >= _until;
                case Activity.ChaseSheep:
                    if (now >= _until || _sheep == null)
                    {
                        _dog.Act(DogAct.Happy);
                        return true;
                    }
                    if (now >= _nextStartle)
                    {
                        _nextStartle = now + 0.5f;
                        if (!_sheep.GoingHome)
                            _sheep.Startle(_dog.transform.position, 4f, true);
                        DogWalk.Go(_dog, _sheep.Transform.position, DogGait.Sprint);
                    }
                    return false;
                case Activity.SniffRobot:
                    if (_dog.GreetedBy != null && !DogWalk.Near(_dog, _dog.GreetedBy.position, 1.4f) && now < _until)
                        return false;
                    if (_step == 0)
                    {
                        _step = 1;
                        _dog.Legs.Halt();
                        _dog.SetSniffing(true);
                        _until = now + 2.5f;
                        return false;
                    }
                    if (now < _until)
                        return false;
                    _dog.Act(DogAct.Happy);
                    return true;
                case Activity.Zoomies:
                    if (!_dog.Legs.Settled && now < _until)
                        return false;
                    if (--_laps <= 0)
                        return true;
                    Vector3 next = DogWalk.InYard(_dog.Roster, _dog, 2f);
                    DogWalk.Go(_dog, next, DogGait.Sprint);
                    _until = now + 6f;
                    return false;
                default:
                    return now >= _until;
            }
        }

        IHerdAnimal _sheep;
        float _nextStartle;

        // A robot that just greeted it, or (every 3–6 min, by day) the sheep to chase.
        Activity? Special(float now)
        {
            if (_dog.GreetedBy != null)
                return Activity.SniffRobot;
            bool day = !_dog.Roster.Night;
            if (!_dog.State.TryStartSheepChase(now, day, true, false, Random.value))
                return null;
            _sheep = NearestSheep();
            return _sheep != null ? Activity.ChaseSheep : null;
        }

        IHerdAnimal NearestSheep()
        {
            IHerd herd = _dog.Manager.Herd;
            if (herd == null)
                return null;
            IHerdAnimal best = null;
            float bestDistance = _dog.Settings.ChaseRange;
            for (int i = 0; i < herd.Count; i++)
            {
                IHerdAnimal animal = herd.Animal(i);
                if (animal.GoingHome || animal.Sleeping || !animal.ChasedByDog)
                    continue;
                float d = FlatMath.Length(animal.Transform.position - _dog.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = animal;
                }
            }
            return best;
        }

        // Behaviour flavour, not a gameplay roll: UnityEngine.Random is fine here.
        static Activity Pick()
        {
            int index = RandomSystem.WeightedPick.Index(Choices, c => c.Weight, Random.value);
            return index >= 0 ? Choices[index].Activity : Activity.Stroll;
        }

        void Begin(Activity activity, float now)
        {
            _activity = activity;
            _step = 0;
            DogRoster roster = _dog.Roster;
            switch (activity)
            {
                case Activity.Stroll:
                    DogWalk.Go(_dog, DogWalk.InYard(roster, _dog, 2f), Random.value < 0.75f ? DogGait.Walk : DogGait.Trot);
                    _until = now + 12f;
                    break;
                case Activity.Sniff:
                    _dog.SetSniffing(true);
                    if (!DogWalk.TryGo(_dog, _dog.transform.position, 5f, DogGait.Walk, out _))
                        _dog.SetSniffing(false);
                    else if (Random.value < 0.3f)
                        _dog.Manager.TryPlay(_dog, DogSound.Sniff);
                    _until = now + 10f;
                    break;
                case Activity.Visit:
                    if (roster.Visits.Count == 0)
                        goto case Activity.Stroll;
                    Transform visit = roster.Visits[Random.Range(0, roster.Visits.Count)];
                    DogWalk.TryGo(_dog, visit.position, 2f, DogGait.Trot, out _);
                    _until = now + 15f;
                    break;
                case Activity.Sit:
                    DogWalk.Settle(_dog, Random.value < 0.6f ? DogPose.Sit : DogPose.Lie,
                        roster.HasPlayer && roster.InYard(roster.PlayerPosition) ? roster.PlayerPosition
                            : _dog.transform.position + Quaternion.Euler(0f, Random.Range(-150f, 150f), 0f) * _dog.transform.forward * 3f);
                    _until = now + Random.Range(6f, 14f);
                    break;
                case Activity.Nap:
                    DogWalk.Settle(_dog, Random.value < 0.5f ? DogPose.Lie : DogPose.Sleep,
                        _dog.transform.position + Quaternion.Euler(0f, Random.Range(-150f, 150f), 0f) * _dog.transform.forward * 3f);
                    _until = now + Random.Range(20f, 45f);
                    break;
                case Activity.Zoomies:
                    _laps = Random.Range(2, 4);
                    DogWalk.Go(_dog, DogWalk.InYard(roster, _dog, 2f), DogGait.Sprint);
                    _until = now + 6f;
                    if (Random.value < 0.5f)
                        _dog.Manager.TryPlay(_dog, DogSound.Bark);
                    break;
                case Activity.ChaseSheep:
                    _until = now + 5f;
                    _nextStartle = 0f;
                    _dog.Manager.TryPlay(_dog, DogSound.Bark);
                    break;
                case Activity.SniffRobot:
                    DogWalk.Go(_dog, _dog.GreetedBy.position, DogGait.Trot);
                    _until = now + 6f;
                    break;
                case Activity.Yawn:
                    _dog.Legs.Halt();
                    _dog.Act(Random.value < 0.5f ? DogAct.Yawn : DogAct.Alert);
                    _until = now + 4f;
                    break;
            }
        }

        // Once per run: a second call while another task runs would clear its flags.
        public override void OnEnd()
        {
            if (!_started || _dog == null)
                return;
            _started = false;
            _dog.InHomeLife = false;
            _dog.GreetedBy = null;
            _dog.SetSniffing(false);
        }
    }
}
