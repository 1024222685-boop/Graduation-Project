using UnityEngine;

namespace Silence
{
    /// <summary>全程序化音频：环境风、石腔低鸣、脚步、拾取、警报、坠落、心跳。</summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector I;

        AudioSource _ambA;
        AudioSource _ambB;
        AudioSource _drone;
        AudioSource _sfx;
        AudioSource _music;

        AudioClip _stepStone;
        AudioClip _stepMetal;
        AudioClip _pickup;
        AudioClip _alarm;
        AudioClip _death;
        AudioClip _click;
        AudioClip _heart;
        AudioClip _climb;
        AudioClip _rumble;
        AudioClip _chimeHigh;
        AudioClip _land;
        AudioClip _chisel;

        float _ambTargetA = 0.0f;
        float _ambTargetB = 0.0f;
        float _droneTarget = 0.0f;

        float _musicTargetVol;
        float _musicFadeSpeed = 1f;
        const string MusicSolveig = "Music/solveig_song";
        const string MusicHeartAndSoul = "Music/heart_and_soul";
        const string MusicBeethovenSym1 = "Music/beethoven_sym1";
        const string MusicVltava = "Music/vltava";
        const string MusicTodUndVerklaerung = "Music/tod_und_verklaerung";
        const string MusicAdagioGMinor = "Music/adagio_g_minor";

        public float Master = 1f;

        void Awake()
        {
            I = this;
            _ambA = MakeSource("AmbA", true);
            _ambB = MakeSource("AmbB", true);
            _drone = MakeSource("Drone", true);
            _sfx = MakeSource("Sfx", false);
            _sfx.spatialBlend = 0f;
            _music = MakeSource("Music", true);
            _music.volume = 0f;

            // 环境底噪（合成风声 / 石腔气流 / 低频嗡鸣）已整体移除：它们在各幕里持续作响、很吵
            // 轻微脚步：以短促、柔和的鞋底擦地噪声为主，几乎不带低频鼓点
            _stepStone = BuildStep(0.11f, 115f, 0.95f, 2400f, 0.10f);
            _stepMetal = BuildStep(0.15f, 90f, 0.90f, 1800f, 0.12f);
            _pickup = BuildBell(new float[] { 523.25f, 783.99f, 1046.5f }, 2.4f);
            _alarm = BuildSweep(0.9f, 180f, 1400f, true);
            _death = BuildDeath();
            _click = BuildClick();
            _heart = BuildHeart();
            _climb = BuildScrape();
            _rumble = BuildRumble(3.2f);
            _chimeHigh = BuildBell(new float[] { 1318.5f, 1975.5f, 2637f }, 3.2f);
            _land = BuildStep(0.3f, 90f, 0.9f, 500f);
            _chisel = BuildStep(0.1f, 620f, 0.35f, 3200f);

            _ambA.volume = 0f;
            _ambB.volume = 0f;
            _drone.volume = 0f;
        }

        AudioSource MakeSource(string n, bool loop)
        {
            GameObject go = new GameObject(n);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 1f;
            return s;
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-1.6f * Time.unscaledDeltaTime);
            _ambA.volume = Mathf.Lerp(_ambA.volume, _ambTargetA * Master, k);
            _ambB.volume = Mathf.Lerp(_ambB.volume, _ambTargetB * Master, k);
            _drone.volume = Mathf.Lerp(_drone.volume, _droneTarget * Master, k);

            if (_music != null)
            {
                _music.volume = Mathf.MoveTowards(_music.volume, _musicTargetVol * Master, _musicFadeSpeed * Time.unscaledDeltaTime);
                if (_musicTargetVol <= 0.0001f && _music.volume <= 0.0005f && _music.isPlaying) _music.Stop();
            }
        }

        // ---------------- 背景音乐 ----------------

        /// <summary>主菜单 / 序章背景乐《Heart and Soul》：同一首正在播时不重头开始，保证跨主菜单→序章不断。</summary>
        public void PlayHeartAndSoul(bool fadeIn = true)
        {
            PlayMusicClip(MusicHeartAndSoul, 0.50f, fadeIn ? 1.2f : 0.01f);
        }

        /// <summary>结尾过场动画背景乐：格里格《索尔维格之歌》。</summary>
        public void PlayEndingMusic()
        {
            PlayMusicClip(MusicSolveig, 0.62f, 1.4f);
        }

        /// <summary>各幕关卡背景乐（均为卡拉扬指挥的版本）：1 大地巨人→贝多芬第一交响曲；2 海之巨人→斯美塔那《沃尔塔瓦河》；3 天空巨人→理查·施特劳斯《死与净化》。</summary>
        public void PlayActMusic(int act)
        {
            if (act == 1) PlayMusicClip(MusicBeethovenSym1, 0.50f, 1.8f);
            else if (act == 2) PlayMusicClip(MusicVltava, 0.52f, 1.8f);
            else if (act == 3) PlayMusicClip(MusicTodUndVerklaerung, 0.50f, 2.0f);
        }

        /// <summary>序章进屋与卡琳对话的背景乐：斯捷潘·豪瑟（Stjepan Hauser）演奏的《G小调柔板》（阿尔比诺尼）。</summary>
        public void PlayVeraTalkMusic()
        {
            PlayMusicClip(MusicAdagioGMinor, 0.44f, 2.6f);
        }

        /// <summary>点击“新游戏”时：Heart and Soul 从头开始播，不接主页面已经播到的位置。</summary>
        public void RestartHeartAndSoul()
        {
            if (_music == null) return;
            AudioClip c = Resources.Load<AudioClip>(MusicHeartAndSoul);
            if (c == null) return;
            _music.clip = c;
            _music.loop = true;
            _music.volume = 0f;
            _musicTargetVol = 0.50f;
            _musicFadeSpeed = 0.50f / 0.5f;
            _music.time = 0f;
            _music.Play();
        }

        /// <summary>淡出当前背景音乐（例如开门进屋过场时让 Heart and Soul 停下）。</summary>
        public void FadeMusicOut(float seconds)
        {
            if (_music == null) return;
            _musicTargetVol = 0f;
            _musicFadeSpeed = Mathf.Max(0.03f, _music.volume / Mathf.Max(0.05f, seconds));
        }

        void PlayMusicClip(string res, float vol, float fade)
        {
            if (_music == null) return;
            AudioClip c = Resources.Load<AudioClip>(res);
            if (c == null) return;
            if (_music.clip == c && _music.isPlaying)
            {
                // 已经在播同一首：不重播、不截断，只把目标音量抬回来
                _musicTargetVol = vol;
                _musicFadeSpeed = Mathf.Max(0.03f, Mathf.Abs(_music.volume - vol) / Mathf.Max(0.05f, fade));
                return;
            }
            _music.clip = c;
            _music.loop = true;
            _music.volume = 0f;
            _musicTargetVol = vol;
            _musicFadeSpeed = Mathf.Max(0.03f, vol / Mathf.Max(0.05f, fade));
            _music.Play();
        }

        /// <summary>环境底噪已移除（保留空实现以兼容各处调用），不再播放风声 / 气流 / 嗡鸣。</summary>
        public void Ambience(float wind, float air, float drone)
        {
            _ambTargetA = 0f;
            _ambTargetB = 0f;
            _droneTarget = 0f;
        }

        public void FadeAll(float seconds)
        {
            _ambTargetA = 0f; _ambTargetB = 0f; _droneTarget = 0f;
        }

        public void Step(bool metal, float vol)
        {
            if (_sfx == null) return;
            _sfx.pitch = Random.Range(0.86f, 1.14f);
            _sfx.PlayOneShot(metal ? _stepMetal : _stepStone, Mathf.Clamp01(vol) * Master);
        }

        public void Land(float vol)
        {
            if (_sfx == null) return;
            _sfx.pitch = Random.Range(0.92f, 1.05f);
            _sfx.PlayOneShot(_land, Mathf.Clamp01(vol) * Master);
        }

        public void Climb()
        {
            if (_sfx == null) return;
            _sfx.pitch = Random.Range(0.85f, 1.2f);
            _sfx.PlayOneShot(_climb, 0.5f * Master);
        }

        public void Pickup()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_pickup, 0.75f * Master);
        }

        public void Chime()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_chimeHigh, 0.55f * Master);
        }

        public void Alarm()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_alarm, 0.8f * Master);
        }

        public void Death()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_death, 0.95f * Master);
        }

        public void Click()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_click, 0.5f * Master);
        }

        public void Heart()
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_heart, 0.55f * Master);
        }

        public void Rumble(float vol)
        {
            if (_sfx == null) return;
            _sfx.pitch = 1f;
            _sfx.PlayOneShot(_rumble, Mathf.Clamp01(vol) * Master);
        }

        public void Chisel()
        {
            if (_sfx == null) return;
            _sfx.pitch = Random.Range(0.9f, 1.15f);
            _sfx.PlayOneShot(_chisel, 0.45f * Master);
        }

        // ---------- 合成 ----------

        static float Noise()
        {
            return Random.Range(-1f, 1f);
        }

        AudioClip BuildWind(float amp, float seconds)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float w = Noise();
                lp += (w - lp) * 0.012f;
                lp2 += (lp - lp2) * 0.06f;
                float mod = 0.55f + 0.45f * Mathf.Sin(t * 0.62f + 1.3f) * Mathf.Sin(t * 0.21f);
                d[i] = lp2 * 5.5f * mod * amp;
            }
            // 首尾淡入淡出避免循环爆音
            int fade = sr / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                d[i] *= k;
                d[n - 1 - i] *= k;
            }
            AudioClip c = AudioClip.Create("wind", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildCaveAir(float amp, float seconds)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float w = Noise();
                lp += (w - lp) * 0.0035f;
                float mod = 0.6f + 0.4f * Mathf.Sin(t * 0.31f + 0.4f);
                d[i] = lp * 16f * mod * amp;
            }
            int fade = sr / 3;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                d[i] *= k;
                d[n - 1 - i] *= k;
            }
            AudioClip c = AudioClip.Create("caveair", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildDrone(float freq, float seconds)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float a = Mathf.Sin(2f * Mathf.PI * freq * t);
                float b = Mathf.Sin(2f * Mathf.PI * freq * 2.005f * t) * 0.4f;
                float c3 = Mathf.Sin(2f * Mathf.PI * freq * 3.01f * t) * 0.18f;
                float trem = 0.7f + 0.3f * Mathf.Sin(t * 0.9f);
                d[i] = (a + b + c3) * 0.22f * trem;
            }
            int fade = sr / 2;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                d[i] *= k;
                d[n - 1 - i] *= k;
            }
            AudioClip c = AudioClip.Create("drone", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildStep(float seconds, float thumpFreq, float noiseAmt, float cut, float thumpAmt = 0.8f)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 34f);
                float w = Noise();
                lp += (w - lp) * Mathf.Clamp01(cut / sr * 6.283f);
                float thump = Mathf.Sin(2f * Mathf.PI * thumpFreq * t * (1f - t * 1.5f)) * Mathf.Exp(-t * 34f);
                d[i] = (lp * noiseAmt + thump * thumpAmt) * env;
            }
            AudioClip c = AudioClip.Create("step", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildBell(float[] freqs, float seconds)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 1.9f);
                float s = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float f = freqs[k];
                    s += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * (1.4f + k * 0.9f)) * (0.5f - k * 0.11f);
                }
                d[i] = s * env * 0.42f;
            }
            AudioClip c = AudioClip.Create("bell", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildSweep(float seconds, float f0, float f1, bool alarm)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float k = t / seconds;
                float f = Mathf.Lerp(f0, f1, k * k);
                phase += 2f * Mathf.PI * f / sr;
                float env = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                float s = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2.01f) * 0.22f;
                if (alarm) s += Mathf.Sin(phase * 1.5f) * 0.18f;
                d[i] = s * env * 0.4f;
            }
            AudioClip c = AudioClip.Create("sweep", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildDeath()
        {
            int sr = 44100;
            float seconds = 2.6f;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float f = Mathf.Lerp(120f, 28f, Mathf.Clamp01(t / 1.6f));
                float env = Mathf.Exp(-t * 1.4f);
                float w = Noise();
                lp += (w - lp) * 0.02f;
                float s = Mathf.Sin(2f * Mathf.PI * f * t) * 0.7f + lp * 2.2f;
                d[i] = s * env * 0.55f;
            }
            AudioClip c = AudioClip.Create("death", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildClick()
        {
            int sr = 44100;
            int n = sr / 12;
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                d[i] = Mathf.Sin(2f * Mathf.PI * 2200f * t) * Mathf.Exp(-t * 180f) * 0.35f;
            }
            AudioClip c = AudioClip.Create("click", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildHeart()
        {
            int sr = 44100;
            float seconds = 1.1f;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float a = Mathf.Exp(-t * 16f) * Mathf.Sin(2f * Mathf.PI * 58f * t);
                float b = t > 0.28f ? Mathf.Exp(-(t - 0.28f) * 18f) * Mathf.Sin(2f * Mathf.PI * 48f * (t - 0.28f)) * 0.7f : 0f;
                d[i] = (a + b) * 0.6f;
            }
            AudioClip c = AudioClip.Create("heart", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildScrape()
        {
            int sr = 44100;
            int n = sr / 3;
            float[] d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t * 12f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 7f);
                float w = Noise();
                lp += (w - lp) * 0.25f;
                d[i] = lp * env * 0.5f;
            }
            AudioClip c = AudioClip.Create("scrape", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }

        AudioClip BuildRumble(float seconds)
        {
            int sr = 44100;
            int n = Mathf.RoundToInt(sr * seconds);
            float[] d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / seconds) * Mathf.PI);
                float w = Noise();
                lp += (w - lp) * 0.006f;
                float s = lp * 22f + Mathf.Sin(2f * Mathf.PI * 31f * t) * 0.45f;
                d[i] = s * env * 0.6f;
            }
            AudioClip c = AudioClip.Create("rumble", n, 1, sr, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
