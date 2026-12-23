using UnityEngine;
using Semicolon.Games.BattleArena;

public sealed class BattleArenaAudio : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] float effectsVolume = .55f;
    [SerializeField, Range(0f, .5f)] float ambienceVolume = .3f;
    [SerializeField] AudioClip backgroundMusic = null;
    readonly AudioSource[] voices = new AudioSource[12];
    AudioSource music;
    AudioClip launch, strike, miss, rush, leap, equip, win, loss;
    int cursor;
    float duckUntil;

    void Awake()
    {
        if (!GetComponent<ArenaStage>()) gameObject.AddComponent<ArenaStage>();
        AudioClip Clip(string id) => Resources.Load<AudioClip>("ApexArena/" + id);
        launch = Clip("Launch"); strike = Clip("Strike"); miss = Clip("Miss"); rush = Clip("Rush");
        leap = Clip("Leap"); equip = Clip("Equip"); win = Clip("Win"); loss = Clip("Loss");
        music = Voice("Music");
        music.clip = backgroundMusic ? backgroundMusic : Clip("Overtime");
        music.loop = true;
        music.priority = 160;
        music.volume = ambienceVolume;
        for (int i = 0; i < voices.Length; i++) voices[i] = Voice("Arena FX " + i);
    }

    AudioSource Voice(string id)
    {
        var track = new GameObject(id).AddComponent<AudioSource>();
        track.transform.SetParent(transform, false);
        track.playOnAwake = false;
        track.minDistance = 3;
        track.maxDistance = 32;
        track.dopplerLevel = 0;
        track.priority = 80;
        return track;
    }

    void Start() { if (music.clip) music.Play(); }

    void Update()
    {
        bool dip = Time.unscaledTime < duckUntil;
        music.volume = Mathf.MoveTowards(music.volume, ambienceVolume * (dip ? .32f : 1), Time.unscaledDeltaTime * (dip ? 3 : .45f));
    }

    void Play(AudioClip clip, Vector3 p, float level, float spatial = .48f)
    {
        if (!clip || !isActiveAndEnabled) return;
        var v = voices[cursor++ % voices.Length];
        v.transform.position = p;
        v.spatialBlend = spatial;
        v.pitch = spatial == 0 ? 1 : 1 + .012f * (cursor % 5 - 2);
        v.volume = effectsVolume * level;
        v.clip = clip;
        v.Play();
    }

    public void PlayShot(Vector3 p) => Play(launch, p, .84f);
    public void PlayImpact(Vector3 p)
    {
        Play(strike, p, .98f);
        GetComponent<ArenaStage>().Burst(p);
    }
    public void PlayDash(Vector3 p) => Play(rush, p, .93f);
    public void PlayJump(Vector3 p) => Play(leap, p, .83f);
    public void PlayMiss(Vector3 p) => Play(miss, p, .78f, .18f);
    public void PlayItemChoice() => Play(equip, transform.position, .69f, 0);
    public void PlayRoundResult(bool victory)
    {
        duckUntil = Time.unscaledTime + 1.65f;
        Play(victory ? win : loss, transform.position, .82f, 0);
    }
}
