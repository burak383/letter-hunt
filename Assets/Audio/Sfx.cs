using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Müzik, efekt, ayak sesi ve kalp atışını çalar. Sesler Synth'te üretilir.</summary>
    public class Sfx
    {
        readonly AudioSource fx, music, steps, voice;
        bool hurry;
        readonly AudioClip good, bad, tick, whoosh, horn, win, lose, heart, step, pop, snap;
        readonly Dictionary<int, AudioClip> songs = new Dictionary<int, AudioClip>();
        float stepLeft, heartLeft;

        public Sfx(GameObject owner)
        {
            fx = Source(owner); steps = Source(owner); voice = Source(owner); music = Source(owner);
            music.loop = true;
            good = Clip("iyi", Synth.Jingle(0.08f, 523, 659, 784));
            bad = Clip("kotu", Synth.Jingle(0.12f, 330, 262, 196));
            tick = Clip("tik", Synth.Jingle(0.05f, 880));
            horn = Clip("duduk", Synth.Jingle(0.2f, 196, 196, 294));
            win = Clip("kazandin", Synth.Jingle(0.13f, 523, 659, 784, 1047, 784, 1047));
            lose = Clip("kaybettin", Synth.Jingle(0.2f, 392, 330, 262, 196));
            whoosh = Clip("vuv", Synth.Noise(0.28f, 0.3f, 500, 180, 0.15f));
            step = Clip("adim", Synth.Noise(0.09f, 0.18f, 130, 70, 0.4f));
            pop = Clip("pop", Synth.Noise(0.16f, 0.5f, 300, 900, 0.8f));
            snap = Clip("ag", Synth.Noise(0.2f, 0.7f, 900, 200, 0.5f));
            heart = Clip("kalp", Synth.Heart());
            Volumes();
        }

        static AudioSource Source(GameObject o) { var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; return s; }
        static AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, Synth.Rate, false); c.SetData(d, 0); return c; }

        public void Volumes()
        {
            fx.volume = steps.volume = voice.volume = Save.Data.sfx / 10f;
            music.volume = Save.Data.music / 10f * 0.45f;
        }

        public void Music(int mood)
        {
            AudioClip c;
            if (!songs.TryGetValue(mood, out c)) songs[mood] = c = Clip("muzik" + mood, Synth.Song(mood));
            if (music.clip != c) { music.clip = c; music.Play(); }
            hurry = false; music.pitch = 1f;
        }

        /// <summary>Son dakikada müzik hızlanır.</summary>
        public void Hurry(bool on) { hurry = on; music.pitch = on ? 1.18f : 1f; }

        /// <summary>Avcı yaklaştıkça müzik hafifçe hızlanır.</summary>
        public void Tension(float danger, float dt) { music.pitch = Mathf.MoveTowards(music.pitch, (hurry ? 1.18f : 1f) + danger * 0.1f, dt * 0.15f); }

        /// <summary>Her harfin kendi tonunda kısa sesi vardır.</summary>
        public void Voice(char letter, bool happy) { voice.pitch = 0.75f + ModelLetters.Index(letter) * 0.03f + (happy ? 0.25f : 0f); voice.PlayOneShot(happy ? good : bad, 0.6f); }

        public void Footsteps(float dt, float speed, bool grounded, bool silent)
        {
            if (speed < 1f || !grounded) { stepLeft = 0.05f; return; }
            stepLeft -= dt * speed / 5f;
            if (stepLeft > 0f) return;
            stepLeft = 0.33f;
            steps.pitch = Random.Range(0.88f, 1.12f);
            steps.PlayOneShot(step, silent ? 0.15f : speed > 6f ? 0.7f : 0.4f);
        }

        /// <param name="danger">0 güvende, 1 avcı dibinde</param>
        public void Heartbeat(float dt, float danger)
        {
            heartLeft -= dt;
            if (danger <= 0.02f || heartLeft > 0f) return;
            heartLeft = Mathf.Lerp(1.15f, 0.42f, danger);
            fx.PlayOneShot(heart, 0.35f + 0.65f * danger);
        }

        public void Good() { fx.PlayOneShot(good); }
        public void Bad() { fx.PlayOneShot(bad); }
        public void Tick() { fx.PlayOneShot(tick, 0.7f); }
        public void Whoosh() { fx.PlayOneShot(whoosh); }
        public void Horn() { fx.PlayOneShot(horn); }
        public void Pop() { fx.PlayOneShot(pop); }
        public void Snap() { fx.PlayOneShot(snap); }
        public void End(bool won) { fx.PlayOneShot(won ? win : lose); }
    }
}
