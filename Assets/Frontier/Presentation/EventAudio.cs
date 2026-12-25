using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public sealed class EventAudio : MonoBehaviour
    {
        public enum SoundCategory
        {
            Gun, Cannon, Melee, Impact, Notice, Bow, GriotDrum, Footstep, Hoof, Wheel,
            Woodcut, Mine, Handling, Build, Heal, Wake, Splash, Shell, Timber, Foundering,
            Collapse, Fuse, Volley, Salvo, Confirm, Attack, Commission, Denied
        }

        private const int CombatSlots = 8, ActivitySlots = 2, TotalSlots = 12;
        private const int Sectors = 4; // Left/right, with separate distant reports.
        private sealed class Channel
        {
            public AudioSource source;
            public AudioLowPassFilter filter;
            public float baseVolume, gain = 1, priority;
            public double started, until;
            public int actor;
            public Vector2 point;
        }

        private struct Perspective
        {
            public float pan, gain, cutoff;
            public int sector;
        }

        private struct Report
        {
            public SoundCategory category;
            public int count;
            public Vector2 point;
            public Perspective perspective;
        }

        private GameController game;
        private PlayerSettingsService settings;
        private PlayerSettings options = PlayerSettings.Defaults();
        private FieldSoundBank bank;
        private readonly List<Channel> channels = new List<Channel>(TotalSlots);
        private readonly UnitActivityAudio activity = new UnitActivityAudio();
        private readonly Dictionary<int,float> lastHealingEvent = new Dictionary<int,float>();
        private readonly Report[] groups = new Report[System.Enum.GetValues(typeof(SoundCategory)).Length * Sectors];
        private readonly int[] active = new int[System.Enum.GetValues(typeof(SoundCategory)).Length * Sectors];
        private readonly double[] nextReport = new double[System.Enum.GetValues(typeof(SoundCategory)).Length * Sectors];
        private readonly double[] nextNotice = new double[System.Enum.GetValues(typeof(NoticeCue)).Length];
        private int groupCount;
        private bool grouping;
        // Use the mixer clock for voice lifetimes. Render stalls and offline
        // capture can make wall time diverge significantly from played samples.
        private double nextActivity, nextOrder, pausedAt = -1, lastNearbyBattle = -10;
        public int PlayedCount { get; private set; }
        public int ActivityPlayedCount { get; private set; }
        public SoundCategory LastCategory { get; private set; }
        public NoticeCue LastNotice { get; private set; }
        public int SourceCount => channels.Count;
        public float EffectiveSfxVolume => options.muted ? 0 : options.masterVolume * options.sfxVolume;
        private bool CanPlay => game != null && game.World != null && !game.IsPaused && EffectiveSfxVolume > 0;

        public void Initialize(GameController controller)
        {
            DisposeAudio();
            game = controller;
            settings = game.Settings;
            options = settings.Current;
            settings.Changed += ApplySettings;
            bank = new FieldSoundBank();
            for (int i = 0; i < TotalSlots; i++)
            {
                var child = new GameObject("Event audio " + i);
                child.transform.SetParent(transform,false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                float volume = i < CombatSlots ? .22f : i < CombatSlots + ActivitySlots ? .1f : .3f;
                var channel = new Channel { source = source, baseVolume = volume };
                if (i < CombatSlots)
                {
                    channel.filter = child.AddComponent<AudioLowPassFilter>();
                    channel.filter.lowpassResonanceQ = 1;
                }
                channels.Add(channel);
            }
            ApplySettings();
        }

        // Batch only this render update. Isolated event consumers play immediately.
        // Visibility and freshness are decided before a shot can enlarge a volley.
        internal void BeginFrame() { grouping = true; }

        internal void EndFrame()
        {
            grouping = false;
            for (int i = 0; i < groupCount; i++)
            {
                int key = active[i];
                PlayReport(groups[key],key);
                groups[key] = default;
            }
            groupCount = 0;
        }

        public void OnEvent(SimEvent ev)
        {
            if (ev == null || !CanPlay) return;
            if (NoticeSoundClips.TryClassify(ev.kind,out var notice))
            {
                if (ev.player == game.ObserverPlayer) PlayNotice(notice);
                return;
            }
            if (!(ev.kind is "Fire" or "Impact" or "RidgeJavelinImpact" or "Death" or "Heal")) return;
            var world = game.World;
            int observer = game.ObserverPlayer;
            if (world.Time - ev.time > .4f || !CombatFeedback.CanDisplay(world,observer,ev)) return;
            if (!Project(ev.position,out var perspective)) return;
            var source = world.Get(ev.entity);
            SoundCategory category;
            switch (ev.kind)
            {
                case "Fire":
                    if (source != null && source.Alive && !world.IsVisible(observer,source)) return;
                    if (CombatFeedback.IsMeleeFire(ev)) category = SoundCategory.Melee;
                    else if (source?.def.id == World.Griot) category = SoundCategory.GriotDrum;
                    else if (ev.message == World.RidgeJavelinFire || ProceduralArt.FiresArrow(source?.def.id) ||
                             ProceduralArt.EthiopianJavelin122(source?.def.id)) category = SoundCategory.Bow;
                    else if (ThrownCharge(world,source)) category = SoundCategory.Fuse;
                    else category = Heavy(source) ? SoundCategory.Cannon : SoundCategory.Gun;
                    break;
                case "Heal":
                    if (!ev.hasHealing || ev.healing == null || ev.healing.actual <= 0 ||
                        !world.IsVisible(observer,source) || !world.IsVisible(observer,world.Get(ev.target))) return;
                    if (lastHealingEvent.TryGetValue(ev.entity,out float latest) && ev.time <= latest) return;
                    lastHealingEvent[ev.entity] = ev.time;
                    category = SoundCategory.Heal;
                    break;
                case "Death":
                    if (CombatFeedback.IsNavalCombatDeath(world,ev)) category = SoundCategory.Foundering;
                    else if (source?.def.kind == EntityKind.Building && ev.target >= 0) category = SoundCategory.Collapse;
                    else return;
                    break;
                default:
                    var target = world.Get(ev.target);
                    // A visible impact cannot identify a hidden firer or target.
                    if (!world.IsVisible(observer,target)) target = null;
                    if (!world.IsVisible(observer,source)) source = null;
                    if (world.IsWater(ev.position) && (target?.def.waterborne == true ||
                        target == null && !world.Layout.IsBridge(ev.position))) category = SoundCategory.Splash;
                    else if (Heavy(source) || ThrownCharge(world,source)) category = SoundCategory.Shell;
                    else if (target?.def.kind == EntityKind.Building) category = SoundCategory.Timber;
                    else category = SoundCategory.Impact;
                    break;
            }
            int key = (int)category * Sectors + (category == SoundCategory.Heal ? 0 : perspective.sector);
            if (AudioSettings.dspTime < nextReport[key]) return;
            ref var report = ref groups[key];
            if (report.count == 0)
            {
                if (grouping) active[groupCount++] = key;
                report.category = category;
            }
            // Use an actual visible location, never the unobserved midpoint
            // between two formations on opposite sides of a fog boundary.
            if (report.count++ == 0 || perspective.gain > report.perspective.gain)
            {
                report.point = ev.position;
                report.perspective = perspective;
            }
            if (!grouping)
            {
                PlayReport(report,key);
                report = default;
            }
        }

        private static bool ThrownCharge(World world, EntityState source) =>
            source?.def.id == "meiji_grenadier" || source?.def.id == World.Humbaraci && !world.HasGrenadeLaunchers(source);

        private static bool Heavy(EntityState unit) =>
            unit != null && (unit.def.tags & (Tags.Artillery | Tags.Naval)) != 0 && !ProceduralArt.FiresArrow(unit.def.id);

        // The orthographic camera is suspended high behind the battlefield.
        // Project onto its current axes, independent of boom length and yaw.
        private bool Project(Vector2 point, out Perspective p)
        {
            p = default;
            var camera = game.GameCamera;
            var screen = camera.WorldToViewportPoint(new Vector3(point.x, game.World.SurfaceHeight(point) + 1, point.y));
            if (screen.z <= 0) return false;
            float x = 2 * screen.x - 1, y = 2 * screen.y - 1;
            float edge = Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
            float beyond = Mathf.Max(0, Mathf.Abs(x) - 1) * camera.aspect + Mathf.Max(0, Mathf.Abs(y) - 1);
            float distance = beyond * camera.orthographicSize;
            if (distance >= 27) return false;
            float inside = Mathf.Clamp01(edge);
            p.pan = Mathf.Clamp(x * .88f,-.85f,.85f);
            p.gain = (1 - .44f * inside * inside) * Mathf.Exp(-distance * .105f) * Mathf.Clamp01((27 - distance) / 8);
            p.cutoff = Mathf.Max(1350, (17400 - 8700 * inside * inside) / (1 + .30f * distance));
            p.sector = (x < 0 ? 0 : 1) + (edge > 1 ? 2 : 0);
            return true;
        }

        private static float Priority(SoundCategory category) => category switch
        {
            SoundCategory.Salvo or SoundCategory.Cannon or SoundCategory.Collapse or SoundCategory.Foundering => 5,
            SoundCategory.Volley or SoundCategory.Shell => 4,
            SoundCategory.Impact or SoundCategory.Timber => 1,
            _ => 2
        };

        private static float Interval(SoundCategory category) => category switch
        {
            SoundCategory.Heal => .8f,
            SoundCategory.Collapse or SoundCategory.Foundering => .45f,
            SoundCategory.Cannon or SoundCategory.Salvo => .24f,
            SoundCategory.Volley => .22f,
            SoundCategory.Shell or SoundCategory.Splash => .16f,
            SoundCategory.Gun or SoundCategory.Bow => .125f,
            SoundCategory.Impact or SoundCategory.Timber => .14f,
            SoundCategory.Melee => .145f,
            _ => .085f
        };

        private void PlayReport(Report report,int key)
        {
            var sound = report.category;
            if (report.count >= 3 && sound == SoundCategory.Gun) sound = SoundCategory.Volley;
            if (report.count >= 2 && sound == SoundCategory.Cannon) sound = SoundCategory.Salvo;
            float weight = Priority(sound) * report.perspective.gain;
            var channel = FindChannel(0,CombatSlots,weight);
            if (channel == null) return;
            var clip = bank.Next(sound,out float pitch);
            float gain = sound switch
            {
                SoundCategory.Impact or SoundCategory.Timber => .53f,
                SoundCategory.Melee => .78f,
                SoundCategory.Collapse or SoundCategory.Foundering or SoundCategory.Shell or SoundCategory.Splash => .74f,
                SoundCategory.Salvo or SoundCategory.Volley => .91f,
                SoundCategory.Gun => 1.12f,
                _ => .91f
            };
            channel.point = report.point;
            StartVoice(channel,clip,pitch,weight,gain,report.perspective);
            if (report.perspective.gain >= .45f && sound is not (SoundCategory.Heal or SoundCategory.Impact or SoundCategory.Timber))
                lastNearbyBattle = channel.started;
            nextReport[key] = channel.started + Interval(sound);
            LastCategory = report.category;
            LastNotice = NoticeCue.None;
            PlayedCount++;
        }

        // A channel always owns precisely one playing clip. A distant impact
        // can yield an old tail, but can't cut the attack off a nearby cannon.
        private Channel FindChannel(int first, int end, float priority)
        {
            double now = AudioSettings.dspTime;
            Channel chosen = null;
            float weakest = priority;
            for (int i = first; i < end; i++)
            {
                var channel = channels[i];
                if (now >= channel.until) return channel;
                double elapsed = now - channel.started;
                float remaining = channel.priority * Mathf.Clamp01(1 - (float)(elapsed / (channel.until - channel.started)));
                if (remaining < weakest && (elapsed > .09f || priority > channel.priority))
                {
                    chosen = channel;
                    weakest = remaining;
                }
            }
            return chosen;
        }

        private void StartVoice(Channel channel, AudioClip clip, float pitch, float priority, float gain,
            Perspective? location = null, int actor = 0)
        {
            var source = channel.source;
            source.Stop();
            channel.actor = actor;
            channel.gain = gain;
            channel.priority = priority;
            channel.started = AudioSettings.dspTime;
            channel.until = channel.started + clip.length / pitch;
            source.pitch = pitch;
            source.clip = clip;
            if (location.HasValue) PositionVoice(channel,location.Value);
            else
            {
                source.volume = channel.baseVolume * gain * EffectiveSfxVolume;
                source.panStereo = 0;
            }
            source.Play();
        }

        private void PositionVoice(Channel channel, Perspective location)
        {
            float gain = channel.baseVolume * channel.gain * EffectiveSfxVolume * location.gain;
            if (channel.actor != 0)
            {
                float elapsed = (float)(AudioSettings.dspTime - lastNearbyBattle);
                gain *= Mathf.SmoothStep(.48f,1,(elapsed - .18f) / .85f);
            }
            channel.source.volume = gain;
            channel.source.panStereo = location.pan;
            if (channel.filter != null) channel.filter.cutoffFrequency = location.cutoff;
        }

        internal void OnRaidAlert(Vector2 point)
        {
            if (CanPlay) PlayNotice(NoticeCue.Raid);
        }

        private void PlayNotice(NoticeCue cue)
        {
            double now = AudioSettings.dspTime;
            if (now < nextNotice[(int)cue]) return;
            float priority = cue == NoticeCue.Raid ? 10 : cue == NoticeCue.AgeAdvanced ? 7 : 3;
            var channel = FindChannel(CombatSlots + ActivitySlots,TotalSlots,priority);
            if (channel == null) return;
            StartVoice(channel,bank.Notice(cue),1,priority,cue == NoticeCue.Raid ? .88f : .82f);
            nextNotice[(int)cue] = now + (cue == NoticeCue.Raid ? 1.35f : .55f);
            LastCategory = SoundCategory.Notice;
            LastNotice = cue;
            PlayedCount++;
        }

        // A quiet response to a resolved local order. It never claims that
        // movement, work or damage occurred, and never interrupts a notice.
        internal void OnCommand(GameCommand command, bool accepted)
        {
            if (!CanPlay || game.IsWatching || game.Autoplay || command == null ||
                command.player != game.ObserverPlayer || AudioSettings.dspTime < nextOrder) return;
            var channel = FindChannel(CombatSlots + ActivitySlots,TotalSlots,0);
            if (channel == null) return;
            var kind = !accepted ? SoundCategory.Denied :
                command.kind != CommandKind.Order ? SoundCategory.Commission :
                command.order is OrderKind.Attack or OrderKind.AttackMove ? SoundCategory.Attack : SoundCategory.Confirm;
            var clip = bank.Next(kind,out float pitch);
            StartVoice(channel,clip,pitch,.3f,.45f);
            nextOrder = AudioSettings.dspTime + .13f;
        }

        internal static bool IsActivity(SoundCategory category) =>
            category is SoundCategory.Footstep or SoundCategory.Hoof or SoundCategory.Wheel or SoundCategory.Wake
                or SoundCategory.Woodcut or SoundCategory.Mine or SoundCategory.Handling or SoundCategory.Build;

        public void TickActivity()
        {
            if (!CanPlay) return;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < CombatSlots + ActivitySlots; i++)
            {
                var channel = channels[i];
                if (now >= channel.until) continue;
                var actor = game.World.Get(channel.actor);
                if (channel.actor != 0 && !UnitActivityAudio.OnScreen(game,actor,out _) ||
                    channel.actor == 0 && game.World.Fog.At(game.ObserverPlayer,channel.point) != VisibilityState.Visible)
                {
                    StopVoice(channel);
                    continue;
                }
                if (channel.actor != 0) channel.point = actor.position;
                if (Project(channel.point,out var location)) PositionVoice(channel,location);
                else StopVoice(channel);
            }
            activity.Tick(game,this);
        }

        public bool TryPlayActivity(EntityState actor, SoundCategory category)
        {
            if (!CanPlay || game.World.Winner >= 0 || !IsActivity(category) || AudioSettings.dspTime < nextActivity ||
                !UnitActivityAudio.OnScreen(game,actor,out _) || !Project(actor.position,out var location)) return false;
            var channel = FindChannel(CombatSlots,CombatSlots + ActivitySlots,0);
            if (channel == null) return false;
            var clip = bank.Next(category,out float pitch);
            channel.point = actor.position;
            float gain = category switch
            {
                SoundCategory.Footstep => .59f,
                SoundCategory.Hoof or SoundCategory.Wheel => .76f,
                SoundCategory.Build => .8f,
                _ => .94f
            };
            StartVoice(channel,clip,pitch,1,gain,location,actor.id);
            nextActivity = channel.started + (category == SoundCategory.Footstep ? .16f : .09f);
            LastCategory = category;
            LastNotice = NoticeCue.None;
            PlayedCount++;
            ActivityPlayedCount++;
            return true;
        }

        private static void StopVoice(Channel channel)
        {
            channel.source.Stop();
            channel.source.clip = null;
            channel.actor = 0;
            channel.until = 0;
            channel.gain = 1;
            channel.source.pitch = 1;
            channel.source.panStereo = 0;
        }

        private void ApplySettings()
        {
            options = settings.Current;
            if (EffectiveSfxVolume <= 0) StopAll();
            foreach (var channel in channels)
            {
                channel.source.mute = options.muted;
                if (channel.until > AudioSettings.dspTime && (channel.actor != 0 || channel.filter != null) &&
                    game.World != null && Project(channel.point,out var location)) PositionVoice(channel,location);
                else channel.source.volume = channel.baseVolume * EffectiveSfxVolume * (channel.until > AudioSettings.dspTime ? channel.gain : 1);
            }
        }

        private void StopAll()
        {
            foreach (var channel in channels) if (channel.source != null) StopVoice(channel);
            activity.Reset(game?.World);
            grouping = false;
            groupCount = 0;
            System.Array.Clear(groups,0,groups.Length);
            System.Array.Clear(nextReport,0,nextReport.Length);
            System.Array.Clear(nextNotice,0,nextNotice.Length);
            nextOrder = nextActivity = 0;
            lastNearbyBattle = -10;
        }

        public void SetMuted(bool muted)
        {
            StopAll();
            foreach (var channel in channels) channel.source.mute = muted;
            game?.Ambience?.SetMuted(muted);
        }

        public void ResetMatch()
        {
            StopAll();
            lastHealingEvent.Clear();
            bank?.Reset();
            pausedAt = -1;
            PlayedCount = ActivityPlayedCount = 0;
            LastCategory = default;
            LastNotice = NoticeCue.None;
            game?.Ambience?.ResetMatch();
        }

        public void PauseAll(bool paused)
        {
            activity.Reset(game?.World);
            double now = AudioSettings.dspTime;
            if (paused && pausedAt < 0) pausedAt = now;
            foreach (var channel in channels)
            {
                if (paused) channel.source.Pause();
                else if (EffectiveSfxVolume <= 0) StopVoice(channel);
                else
                {
                    if (pausedAt >= 0 && channel.until > pausedAt)
                    {
                        channel.started += now - pausedAt;
                        channel.until += now - pausedAt;
                    }
                    channel.source.UnPause();
                }
            }
            if (!paused) pausedAt = -1;
            game?.Ambience?.SetPaused(paused);
        }

        public void DisposeAudio()
        {
            if (settings != null) settings.Changed -= ApplySettings;
            settings = null;
            ResetMatch();
            foreach (var channel in channels) if (channel.source != null) Destroy(channel.source.gameObject);
            channels.Clear();
            bank = null;
            game = null;
        }
        private void OnDestroy() { DisposeAudio(); }
    }
}
