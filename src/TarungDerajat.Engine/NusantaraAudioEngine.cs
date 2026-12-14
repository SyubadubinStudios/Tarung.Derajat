using Blitz.Net.Audio;
using Blitz.Net.Audio.OpenAL;
using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;

namespace TarungDerajat.Engine;

/// <summary>
/// Procedural Nusantara Adaptive Audio Engine powered by Blitz.Net.Audio + OpenAL.
/// Synthesizes Slendro/Pelog Gamelan + Synthwave/Hip-Hop BGM loops and crisp combat SFX
/// with zero runtime GC allocation and dynamic Boss Phase 2 music transitions.
/// </summary>
public sealed class NusantaraAudioEngine : IDisposable
{
    private const int SampleRate = 44100;

    private AudioMixer? _mixer;
    private IAudioOutput? _output;
    private readonly Dictionary<CombatSfxEvent, AudioClip> _sfxClips = new();
    private readonly Dictionary<string, AudioClip> _musicTracks = new();
    private string _currentTrackKey = "";
    private bool _initialized;

    public bool IsAudioActive => _initialized && _output != null;

    public void Initialize(bool headless = false)
    {
        if (_initialized) return;
        _initialized = true;

        _mixer = new AudioMixer(SampleRate, maxVoices: 32, masterLimiter: true);

        // Pre-synthesize punchy combat SFX once on startup
        _sfxClips[CombatSfxEvent.LightHit] = SfxSynth.Generate(SfxPreset.Hit, 101, SampleRate);
        _sfxClips[CombatSfxEvent.HeavyHit] = SfxSynth.Generate(SfxPreset.Explosion, 202, SampleRate);
        _sfxClips[CombatSfxEvent.SpecialBurst] = SfxSynth.Generate(SfxPreset.Laser, 303, SampleRate);
        _sfxClips[CombatSfxEvent.UltimateBoom] = SfxSynth.Generate(SfxPreset.Explosion, 777, SampleRate);
        _sfxClips[CombatSfxEvent.ParryWayang] = SfxSynth.Generate(SfxPreset.Coin, 404, SampleRate);
        _sfxClips[CombatSfxEvent.DodgeWhoosh] = SfxSynth.Generate(SfxPreset.Blip, 505, SampleRate);
        _sfxClips[CombatSfxEvent.Jump] = SfxSynth.Generate(SfxPreset.Jump, 606, SampleRate);
        _sfxClips[CombatSfxEvent.KoSlam] = SfxSynth.Generate(SfxPreset.Explosion, 808, SampleRate);
        _sfxClips[CombatSfxEvent.PacifyChime] = SfxSynth.Generate(SfxPreset.Powerup, 909, SampleRate);
        _sfxClips[CombatSfxEvent.PickupFood] = SfxSynth.Generate(SfxPreset.Coin, 1010, SampleRate);
        _sfxClips[CombatSfxEvent.BossPhaseShift] = SfxSynth.Generate(SfxPreset.Powerup, 1212, SampleRate);
        _sfxClips[CombatSfxEvent.Teleport] = SfxSynth.Generate(SfxPreset.Laser, 1313, SampleRate);
        _sfxClips[CombatSfxEvent.ModeNekatRoar] = SfxSynth.Generate(SfxPreset.Powerup, 1414, SampleRate);
        _sfxClips[CombatSfxEvent.SynergyFlash] = SfxSynth.Generate(SfxPreset.Powerup, 1515, SampleRate);

        // Synthesize 4 distinct adaptive Nusantara BGM loops (Slendro / Pelog pentatonic + Street Beat)
        _musicTracks["menu"] = BuildNusantaraTrack(104f,
            "C4 . D4 . E4 . G4 . A4 . G4 . E4 . D4 .",
            "C2 . . . G2 . . . A2 . . . G2 . . .",
            "C5 . . G4 . . A4 . C5 . . G4 . . E4 .");

        _musicTracks["street"] = BuildNusantaraTrack(124f,
            "D4 . F4 G4 A4 . G4 F4 D4 . C4 D4 F4 . G4 .",
            "D2 . D2 . A2 . G2 . D2 . D2 . C2 . G2 .",
            "A4 . . . D5 . . . C5 . A4 . G4 . F4 .");

        _musicTracks["boss_phase1"] = BuildNusantaraTrack(138f,
            "E4 G4 A4 B4 E5 . B4 A4 G4 E4 G4 A4 B4 . G4 .",
            "E2 E2 . E2 G2 . A2 . B2 B2 . A2 G2 . E2 .",
            "B4 . E5 . G5 . E5 . B4 . A4 . G4 . E4 .");

        _musicTracks["boss_phase2"] = BuildNusantaraTrack(156f,
            "E4 G4 B4 E5 G5 E5 B4 G4 E4 A4 B4 D5 E5 D5 B4 A4",
            "E2 E2 G2 E2 A2 A2 B2 A2 E2 E2 G2 B2 D3 B2 A2 G2",
            "E5 . G5 . B5 . G5 . E5 . D5 . B4 . A4 .");

        _musicTracks["credits"] = BuildNusantaraTrack(96f,
            "C4 . E4 . G4 . A4 . C5 . A4 . G4 . E4 .",
            "C2 . . . F2 . . . G2 . . . C2 . . .",
            "G4 . . . A4 . . . C5 . . . E5 . . .");

        if (!headless)
        {
            try
            {
                _output = OpenALAudioOutput.CreateOrFallback(_mixer);
                _output.Start(_mixer);
            }
            catch
            {
                _output = new NullAudioOutput();
            }
        }
        else
        {
            _output = new NullAudioOutput();
        }
    }

    public void ApplyVolumes(float master, float music, float sfx)
    {
        if (_mixer == null) return;
        _mixer.Master.Volume = Math.Clamp(master, 0f, 1f);
        _mixer.Music.Volume = Math.Clamp(music, 0f, 1f);
        _mixer.Sfx.Volume = Math.Clamp(sfx, 0f, 1f);
    }

    public void PlayTheme(string trackKey)
    {
        if (_mixer == null || _currentTrackKey == trackKey) return;
        if (_musicTracks.TryGetValue(trackKey, out var clip))
        {
            _currentTrackKey = trackKey;
            _mixer.PlayMusic(clip, crossfadeSeconds: 0.75f, volume: 0.55f, loop: true);
        }
    }

    public void PlayChapterTheme(MusicStyle style, bool isBoss, bool phase2)
    {
        string key = (isBoss, phase2) switch
        {
            (true, true) => "boss_phase2",
            (true, false) => "boss_phase1",
            _ => style == MusicStyle.MahajagoFinalSymphony ? "boss_phase1" : "street"
        };
        PlayTheme(key);
    }

    public void PlaySfx(CombatSfxEvent evt)
    {
        if (_mixer == null) return;
        if (_sfxClips.TryGetValue(evt, out var clip))
        {
            float vol = evt is CombatSfxEvent.UltimateBoom or CombatSfxEvent.SynergyFlash or CombatSfxEvent.ParryWayang ? 0.85f : 0.62f;
            float pitch = evt == CombatSfxEvent.LightHit ? 1.15f : evt == CombatSfxEvent.ParryWayang ? 1.45f : 1.0f;
            _mixer.Play(clip, volume: vol, pan: 0f, pitch: pitch, loop: false, bus: _mixer.Sfx);
        }
    }

    private static AudioClip BuildNusantaraTrack(float bpm, string saronLead, string gongBass, string bonangArp)
    {
        var seq = new StepSequencer(bpm, stepsPerBeat: 4);
        var lead = seq.AddTrack(Waveform.Triangle, volume: 0.34f, pan: -0.15f);
        lead.Decay = 0.22f;
        lead.SetPattern(saronLead);

        var bass = seq.AddTrack(Waveform.Sawtooth, volume: 0.28f, pan: 0f);
        bass.Decay = 0.30f;
        bass.SetPattern(gongBass);

        var chime = seq.AddTrack(Waveform.Sine, volume: 0.22f, pan: 0.2f);
        chime.Decay = 0.16f;
        chime.SetPattern(bonangArp);

        var kendang = seq.AddTrack(Waveform.Noise, volume: 0.16f, pan: 0f);
        kendang.Decay = 0.08f;
        kendang.SetPattern("C3 . C3 . . . C3 . C3 . . C3 . . C3 .");

        return seq.Render(SampleRate, repeats: 2);
    }

    public void Dispose()
    {
        try
        {
            _output?.Stop();
            _output?.Dispose();
        }
        catch { }
    }
}
